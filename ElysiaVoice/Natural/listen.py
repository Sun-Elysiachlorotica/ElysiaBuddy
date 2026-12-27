from nets import *
from features import getbert,embed
import AR.models.t2s_model as ar
ar.tqdm=lambda x:x
def polish(y):
    y=y.detach().float().cpu().numpy().reshape(-1)
    assert np.isfinite(y).all()
    idx=np.where(abs(y)>.012)[0]
    if not len(idx):raise ValueError('silence')
    y=y[max(0,idx[0]-3000):idx[-1]+5200].copy()
    y*=min(.091/max(.001,np.sqrt(np.mean(y*y))),.94/np.max(abs(y)))
    f=min(320,len(y)//2)
    y[:f]*=np.linspace(0,1,f);y[-f:]*=np.linspace(1,0,f)
    return y
class Speaker:
    def __init__(self,tuned=True):
        if not Path('references.pt').exists(): raise FileNotFoundError('references.pt')
        torch.cuda.empty_cache()
        self.bert=getbert()
        self.m=gpt(tuned)
        self.v=vits(tuned)
        if device=='cuda':
            self.m.half();self.v.half()
        self.refs={}
        for name,(codes,spec,t) in load('references.pt').items():
            self.refs[name]=(codes.to(device),spec.to(device,dtype=next(self.v.parameters()).dtype),embed([t],*self.bert)[0])
    @torch.inference_mode()
    def speak(self,text,ref='reference',seed=527,noise=.4,speed=1.,top=8):
        torch.manual_seed(seed)
        codes,spec,(a,b)=self.refs[ref]
        p,z=embed([text],*self.bert)[0]
        x=torch.cat([a,p])[None].to(device)
        bert=torch.cat([b,z],1)[None].to(device,dtype=next(self.m.parameters()).dtype)
        y,n=self.m.infer_panel(x,device_tensor([x.shape[1]]),codes,bert,top_k=top,top_p=.9,temperature=.91,early_stop_num=350)
        if n<4 or n>=350:raise ValueError('duration')
        y=y[:, -n:].unsqueeze(0)
        return polish(self.v.decode(y,p[None].to(device),spec,noise_scale=noise,speed=speed))
