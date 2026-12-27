"""Standalone desktop bridge. Accepts UTF-8 base64 lines, sends mono WAV chunks."""
import sys,os,base64,io,wave,time,re
from pathlib import Path
here=Path(__file__).resolve().parent
kit=here.parent/'VoiceKit'
sys.path.insert(0,str(here))
out=sys.stdout
sys.stdout=sys.stderr
os.environ['ELYSIA_INFERENCE']='1'
from listen import Speaker,device,torch,np,signal
from pypinyin import lazy_pinyin
from difflib import SequenceMatcher
sys.path.append(str(kit/'lib'))
import sherpa_onnx
sys.path.append(str(kit))
from speak import parts
os.chdir(here)
def listen():
    d=here/'asr'
    return sherpa_onnx.OfflineRecognizer.from_paraformer(paraformer=str(d/'model.int8.onnx'),tokens=str(d/'tokens.txt'),num_threads=2)
def phonemes(t):
    t=re.sub('(?i)api','诶披爱',t)
    return lazy_pinyin(re.sub('[^一-鿿]','',t).replace('啦','了').replace('呀','啊'))
def letters(s):
    names='诶 比 西 迪 伊 艾弗 吉 艾尺 艾 杰 开 艾勒 艾姆 恩 欧 批 丘 阿尔 艾丝 提 优 维 达不溜 艾克斯 歪 贼德'.split()
    return re.sub('[a-zA-Z]',lambda m:names[ord(m[0].upper())-65],s)
def segments(t):
    t=re.sub(r'(?i)(?<![a-z])github(?![a-z])','吉特哈布',t)
    t=re.sub(r'(?i)(?<![a-z])python(?![a-z])','派森',t)
    t=re.sub(r'(?i)(?<![a-z])api(?![a-z])','诶披爱',t)
    for piece in parts(t):
        piece=letters(piece)
        while len(piece)>32:
            split=max(piece.rfind(c,10,29)+1 for c in '。？！ ，、') or 23
            if phonemes(piece[:split]):yield piece[:split]
            piece=piece[split:]
        if phonemes(piece):yield piece
def quality(r,text,y):
    s=r.create_stream()
    s.accept_waveform(16000,signal.resample_poly(y,1,2))
    r.decode_stream(s)
    heard=s.result.text
    a,b=phonemes(text),phonemes(heard)
    match=SequenceMatcher(None,a,b,autojunk=False)
    lost=max((j-i for op,i,j,_,_ in match.get_opcodes() if op=='delete'),default=0)
    return match.ratio()-.05*max(0,lost-1)
def choose(speaker,recognizer,text):
    calm=bool(re.search('好梦|晚安|休息|辛苦|睡|陪着|慢慢来|没关系|别着急',text))
    pair=['gentle','reference'] if calm else ['reference','gentle']
    best=-1;chosen=None
    for ref,seed,top in [(pair[0],47,5),(pair[1],527,8),(pair[0],213,3)]:
        try:y=speaker.speak(text,ref,seed=seed,top=top,noise=.38,speed=.98)
        except ValueError:continue
        score=quality(recognizer,text,y)
        if score>best:chosen=y;best=score
        if score>=.89 or len(phonemes(text))<2:break
    if chosen is None:raise RuntimeError('No voice output')
    if best<.75 and len(phonemes(text))>=10:
        # If a long sentence still drops words, read its two halves separately.
        mid=len(text)//2
        cut=min((j+1 for j,c in enumerate(text) if c in '，。？！、,！' and 3<j<len(text)-4),key=lambda j:abs(j-mid),default=mid)
        if all(phonemes(s) for s in (text[:cut],text[cut:])):
            return np.concatenate([choose(speaker,recognizer,text[:cut]),np.zeros(3200,'f'),choose(speaker,recognizer,text[cut:])])
    return chosen
def main():
    if device!='cuda':raise RuntimeError('CUDA unavailable')
    s=Speaker();r=listen()
    for raw in sys.stdin.buffer:
        request=base64.b64decode(raw).decode()
        for text in segments(request):
            y=choose(s,r,text)
            buf=io.BytesIO()
            with wave.open(buf,'wb') as f:
                f.setparams((1,2,32000,0,'NONE','not compressed'))
                f.writeframes(np.rint(y*32767).astype('<i2').tobytes()+bytes(5120))
            print(base64.b64encode(buf.getvalue()).decode(),file=out,flush=True)
        print('DONE',file=out,flush=True)
if __name__=='__main__':main()
