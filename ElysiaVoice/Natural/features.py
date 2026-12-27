from core import *
from transformers import BertModel,BertTokenizerFast
def getbert():
    path=W/'chinese-roberta-wwm-ext-large'
    tok=BertTokenizerFast(tokenizer_file=str(path/'tokenizer.json'))
    mdl=BertModel.from_pretrained(path,add_pooling_layer=False,local_files_only=True,torch_dtype=torch.float16 if device=='cuda' else torch.float32).eval().to(device)
    return tok,mdl
@torch.no_grad()
def embed(texts,tok,mdl):
    triples=[phone(t) for t in texts]
    b=tok([t[0] for t in triples],return_tensors='pt',padding=True).to(device)
    r=mdl(**b,output_hidden_states=True).hidden_states[-3]
    results=[]
    for j,(s,ids,repeat) in enumerate(triples):
        assert b.attention_mask[j].sum().item()==len(repeat)+2,s
        idx=torch.as_tensor(np.repeat(np.arange(len(repeat)),repeat),device=device)
        results.append((torch.tensor(ids,dtype=torch.long),r[j,1:][idx].T.contiguous().cpu()))
    return results
