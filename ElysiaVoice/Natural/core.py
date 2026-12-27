from pathlib import Path
import sys,os,wave,json,time
here=Path(__file__).resolve().parent
os.chdir(here)
sys.path[:0]=[str(here/'repo/GPT_SoVITS'),str(here/'repo')]
os.environ['HF_HUB_OFFLINE']='1'
os.environ['TRANSFORMERS_OFFLINE']='1'
import torch,numpy as np
import torch.nn.functional as F
import scipy.signal as signal
torch.set_num_threads(4)
device='cuda' if torch.cuda.is_available() else 'cpu'
W=Path('weights')
base=W/'gsv-v2final-pretrained'
def phone(t):
    import jieba,jieba.posseg
    sys.modules['jieba_fast']=jieba
    sys.modules['jieba_fast.posseg']=jieba.posseg
    from text.chinese import g2p,text_normalize
    from text import cleaned_text_to_sequence
    t=text_normalize(t)
    p,n=g2p(t)
    assert sum(n)==len(p) and len(t)==len(n)
    return t,cleaned_text_to_sequence(p,'v2'),n
