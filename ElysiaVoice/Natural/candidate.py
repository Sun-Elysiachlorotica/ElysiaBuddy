import os,sys
os.environ['ELYSIA_INFERENCE']='1'
from listen import *
V=Path('next')
def pro(version):
    state=load(W/'v2Pro'/('s2G'+version+'.pth'))
    cfg=json.load(open('repo/GPT_SoVITS/configs/s2'+version+'.json'))
    g=SynthesizerTrn(1025,32,n_speakers=300,version=version,**cfg['model'])
    status=g.load_state_dict(state['weight'],strict=False)
    if status.missing_keys or status.unexpected_keys:raise RuntimeError(str(status)[:250])
    return g.eval().requires_grad_(False).to(device)
class Candidate(Speaker):
    @torch.inference_mode()
    def speak(self,text,ref='reference',seed=47,noise=.38,speed=.98,top=5):
        torch.manual_seed(seed)
        codes,spec,(a,b)=self.refs[ref]
        p,z=embed([text],*self.bert)[0]
        x=torch.cat([a,p])[None].to(device)
        bert=torch.cat([b,z],1)[None].to(device,dtype=next(self.m.parameters()).dtype)
        y,n=self.m.infer_panel(x,device_tensor([x.shape[1]]),codes,bert,top_k=top,top_p=.9,temperature=.91,early_stop_num=350)
        if n<4 or n>=350:raise ValueError('duration')
        y=y[:, -n:].unsqueeze(0)
        sv=self.emb[ref] if self.v.is_v2pro else None
        return polish(self.v.decode(y,p[None].to(device),spec,noise_scale=noise,speed=speed,sv_emb=sv))
