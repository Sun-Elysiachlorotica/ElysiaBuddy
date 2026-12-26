"""Local ZipVoice inference. Uses the existing four-step decoder and Vocos weights."""
from pathlib import Path
import os, sys, unicodedata
import numpy as np

root = Path(__file__).resolve().parent
runtime = root / 'accelerator'
model = root / 'sherpa-onnx-zipvoice-distill-fp32-zh-en-emilia'
dirs = [runtime/'cuda11/nvidia/cudnn/bin', Path(sys.prefix)/'Lib/site-packages/torch/lib']
dirs = [d for d in dirs if d.is_dir()]
handles = [os.add_dll_directory(str(d)) for d in dirs]
os.environ['PATH'] = os.pathsep.join(map(str, dirs)) + os.pathsep + os.environ['PATH']
sys.path.insert(0, str(runtime))
import onnxruntime as ort
if hasattr(ort, 'preload_dlls'):
    ort.preload_dlls()

def session(path):
    opt = ort.SessionOptions()
    opt.intra_op_num_threads = 2
    opt.log_severity_level = 3
    opt.add_session_config_entry('session.intra_op.allow_spinning', '0')
    cuda = {'cudnn_conv_algo_search':'HEURISTIC', 'arena_extend_strategy':'kSameAsRequested'}
    s = ort.InferenceSession(str(path), opt, providers=[('CUDAExecutionProvider', cuda), 'CPUExecutionProvider'])
    if s.get_providers()[0] != 'CUDAExecutionProvider':
        raise RuntimeError('CUDA unavailable')
    s.disable_fallback()
    return s

window = np.hanning(1025)[:-1].astype('f')
def mel(ref):
    ref = ref * max(1., .1/np.sqrt(np.mean(ref**2)))
    frames = np.lib.stride_tricks.sliding_window_view(np.pad(ref,512,mode='reflect'),1024)[::256]
    spec = abs(np.fft.rfft(frames*window))
    points = 700*np.expm1(np.linspace(0,np.log1p(12000/700),102))
    ramps = (np.fft.rfftfreq(1024,1/24000)[:,None]-points[:-1])/np.diff(points)
    bank = np.maximum(0,np.minimum(ramps[:,:-1],1-ramps[:,1:])).astype('f')
    return (.1*np.log(spec@bank+1e-10)).astype('f')

def waveform(mag, x, y):
    frames = np.fft.irfft((mag*(x+1j*y))[0].T, n=1024)*window
    audio = np.zeros((len(frames)-1)*256+1024, dtype='f')
    norm = np.zeros_like(audio)
    for k in range(4):
        block = frames[k::4].ravel()
        region = slice(k*256,k*256+len(block))
        audio[region] += block
        norm[region] += np.tile(window**2,len(block)//1024)
    return audio[512:-512]/np.maximum(norm[512:-512],1e-8)

class Voice:
    def __init__(self, tuned):
        self.encoder = session(model/'encoder.onnx')
        self.decoder = session(model/('elysia.onnx' if tuned else 'decoder.onnx'))
        self.vocoder = session(root/'vocos_24khz.onnx')
        self.ids = {k:int(v) for k,v in (line.split('\t') for line in (model/'tokens.txt').read_text('utf8').splitlines())}
        self.lex = {a[0]:a[1:] for a in (line.split() for line in (model/'lexicon.txt').read_text('utf8').splitlines()) if len(a)>1}
        self.longest = max(map(len,self.lex))
        self.rng = np.random.default_rng()

    def phones(self, text):
        s = unicodedata.normalize('NFC',text).lower().translate(str.maketrans('，、；：:。？！',',,;,,.?!'))
        phones = []
        while s:
            for n in range(min(len(s),self.longest),0,-1):
                if s[:n] in self.lex:
                    phones.extend(self.lex[s[:n]])
                    break
            else:
                n = 1
                phones.append(s[0])
            s = s[n:]
        return np.array([[self.ids[t] for t in phones if t in self.ids]],np.int64)

    def synthesize(self, text, prompt, ref, speed):
        reference = mel(ref)
        l = len(reference)
        pt = self.phones(prompt)
        for sentence in text:
            tt = self.phones(sentence)
            if not tt.size: continue
            c = self.encoder.run(None,dict(tokens=tt,prompt_tokens=pt,prompt_features_len=np.array(l,np.int64),
                                           speed=np.array(speed,np.float32)))[0]
            if not l < c.shape[1] < 2600:
                raise ValueError('unsupported duration')
            speech = np.zeros_like(c)
            speech[0,:l] = reference
            x = self.rng.standard_normal(c.shape,dtype=np.float32)
            times = [0.,1/7,1/3,.6,1.]
            for a,b in zip(times,times[1:]):
                v = self.decoder.run(None,dict(t=np.array(a,np.float32),x=x,text_condition=c,
                    speech_condition=speech,guidance_scale=np.array(1.,np.float32)))[0]
                x += (b-a)*v
            yield waveform(*self.vocoder.run(None,{'mels':np.ascontiguousarray(x[:,l:].transpose(0,2,1)*10)}))
