from core import *
from module.models import SynthesizerTrn
from AR.models.t2s_model import Text2SemanticDecoder
def load(f):
    return torch.load(f,map_location='cpu',weights_only=True)
def vits(custom=False):
    state=load(base/'s2G2333k.pth')
    cfg=json.load(open('repo/GPT_SoVITS/configs/s2.json'))
    g=SynthesizerTrn(1025,32,n_speakers=300,version='v2',**cfg['model'])
    status=g.load_state_dict(state['weight'],strict=False)
    print('generator missing',len(status.missing_keys),status.missing_keys[:2],status.unexpected_keys[:2],flush=True)
    if custom:g.enc_p.proj.load_state_dict(load('voice.pt'))
    return g.eval().requires_grad_(False).to(device)
def gpt(custom=False):
    state=load(next(base.glob('*.ckpt')))
    model=Text2SemanticDecoder(state['config'])
    status=model.load_state_dict({k.removeprefix('model.'):v for k,v in state['weight'].items()},strict=False)
    print('semantic missing',status.missing_keys[:3],status.unexpected_keys[:3],flush=True)
    if status.missing_keys:raise RuntimeError(status)
    if custom:model.load_state_dict(load('prosody.pt'),strict=False)
    return model.eval().requires_grad_(False).to(device)
def device_tensor(a):return torch.as_tensor(a,device=device)
