"""Local expressive speech backend. No prompts, conversations or audio sent outside this process."""
from pathlib import Path
import sys
sys.path.insert(0,str(Path(__file__).resolve().parent))
from service import *
from candidate import Candidate,pro,load,gpt,getbert,embed,V
class Voice(Candidate):
    def __init__(self):
        self.bert=getbert()
        self.m=gpt(False)
        self.m.load_state_dict(load(V/'prosody.pt'),strict=False)
        self.v=pro('v2Pro')
        self.v.enc_p.proj.load_state_dict(load(V/'voice.pt'))
        self.v.half();self.m.half()
        self.refs={};self.emb={}
        raw=load(V/'refs.pt')
        for (key,(c,spec,t,sv)),pair in zip(raw.items(),embed([entry[2] for entry in raw.values()],*self.bert)):
            self.refs[key]=(c.to(device),spec.to(device).half(),pair)
            self.emb[key]=sv.to(device).half()
# style -> reference, speed, estimated noise scale, first seed
styles={'happy':('happy',1.02,.38,47),'care':('care',.94,.34,47),
        'night':('gentle',.92,.32,47),'play':('play',1.0,.39,47),
        'sweet':('sweet',.96,.35,213),'serious':('serious',.98,.34,47),
        'daily':('reference',.98,.38,47)}
def mood(text,hint=''):
    if re.search('晚安|好梦|睡个|睡觉|入睡|睡吧|明天见',text) or hint=='night':return 'night'
    if re.search('不开心|别怕|难过|别担心|没关系|辛苦|陪着你|别着急|没关系|累了|休息|不舒服|放松',text) or hint=='care':return 'care'
    if re.search('公式|代码|文件|设置|原理|报错|齿轮|图纸|平行|参数|解题|注意事项|首先|步骤|检查|连接|温度|频率',text):return 'serious'
    if hint in styles and hint!='daily':return hint
    if re.search('恭喜|好消息|成功啦|太棒|太好啦|开心|庆祝|做到了|欢迎回来|回来啦|好高兴',text):return 'happy'
    if re.search('陪陪?我|想你|好不好嘛|夸夸|抱抱|撒娇|亲亲',text):return 'sweet'
    if re.search('猜猜|嘿嘿|秘密|惊喜|偷偷|逗你|开玩笑|骗你的',text):return 'play'
    return hint if hint in styles else 'daily'
def soften_breath(y,text):
    # Reduce isolated aperiodic inhalations bounded by silence, never gate connected speech.
    n=320
    a=y[:len(y)//n*n].reshape(-1,n)
    if len(a)<30:return y
    rms=np.sqrt((a*a).mean(1))
    active=np.convolve((rms>.008).astype(int),np.ones(7),'same')>0
    edges=np.flatnonzero(np.diff(np.r_[False,active,False].astype(int))).reshape(-1,2)
    start=0
    for index,(i,j) in enumerate(edges):
        if j>=len(a)-1 or not (12<=j-i<=44) or rms[i:j].max()>.13:continue
        clip=y[i*n:j*n]
        fr=np.lib.stride_tricks.sliding_window_view(clip,960)[::320]
        spec=np.fft.rfft(fr*np.hanning(960),2048)
        ac=np.fft.irfft(abs(spec)**2)
        strength=ac[:,64:260].max(1)/(ac[:,0]+1e-9)
        isolated=(np.quantile(strength,.9)<.52 and abs(spec[:,:50]).sum()<.055*abs(spec).sum())
        if isolated and index==0 and len(edges)>1 and i<13 and not re.match('^[嘘哈哼嘻嘿嗨]',text):
            start=max(0,int(edges[1,0])-8)*n
        elif np.quantile(strength,.9)<.38 or isolated:
            env=np.ones(len(clip),'f')*(.27 if i<4 else .51)
            env[:320]=np.linspace(1,env[0],320);env[-320:]=np.linspace(env[-1],1,320)
            clip*=env
    return y[start:]
def synth(sp,r,text,style,retry=True):
    ref,speed,noise,seed=styles[style]
    best=-1;result=None
    for key,k,top in [(ref,seed,5),(ref,527,8),('gentle' if ref!='gentle' else 'reference',213,4)]:
        try:y=sp.speak(text,key,k,noise,speed,top)
        except ValueError:continue
        score=quality(r,text,y)
        if score>best:result=y;best=score
        if score>=.89 or len(phonemes(text))<2:break
    if result is None:raise RuntimeError('no samples')
    if retry and best<.76 and len(phonemes(text))>=10:
        mid=len(text)//2
        cut=min([j+1 for j,c in enumerate(text) if c in '，。？！、,！' and 3<j<len(text)-4],key=lambda j:abs(j-mid),default=mid)
        if all(phonemes(x) for x in (text[:cut],text[cut:])):
            alt=np.concatenate([synth(sp,r,text[:cut],style,False),np.zeros(3200,'f'),synth(sp,r,text[cut:],style,False)])
            if quality(r,text,alt)>best:return alt
    return soften_breath(result,text)
def serve():
    if device!='cuda':raise RuntimeError('CUDA unavailable')
    sp=Voice();r=listen()
    for raw in sys.stdin.buffer:
        request=base64.b64decode(raw).decode()
        hint,sep,body=request.partition('\x1e')
        if not sep:body=request;hint=''
        style=mood(body,hint)
        for text in segments(body):
            y=synth(sp,r,text,style)
            buf=io.BytesIO()
            with wave.open(buf,'wb') as f:
                f.setparams((1,2,32000,0,'NONE','not compressed'))
                f.writeframes(np.rint(y*32767).astype('<i2').tobytes()+bytes(7680 if text.endswith(('。','！','？')) else 3840))
            print(base64.b64encode(buf.getvalue()).decode(),file=out,flush=True)
        print('DONE',file=out,flush=True)
if __name__=='__main__':serve()
