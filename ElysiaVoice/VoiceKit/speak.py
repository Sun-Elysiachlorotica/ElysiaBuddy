from pathlib import Path
import sys, os, io, subprocess, wave, re
root=Path(__file__).resolve().parent
os.chdir(root)
sys.path.insert(0,str(root/"lib"))
import numpy as np

def load():
    import sherpa_onnx as sherpa
    d="sherpa-onnx-zipvoice-distill-fp32-zh-en-emilia/"
    tuned=os.environ.get("ELYSIA_DECODER","elysia")=="elysia" and (root/d/"elysia.onnx").is_file()
    decoder="elysia.onnx" if tuned else "decoder.onnx"
    z=sherpa.OfflineTtsZipvoiceModelConfig(tokens=d+"tokens.txt",
        encoder=d+"encoder.onnx",decoder=d+decoder,
        vocoder="vocos_24khz.onnx",lexicon=d+"lexicon.txt")
    m=sherpa.OfflineTtsModelConfig(zipvoice=z,num_threads=5,provider="cpu",debug=False)
    c=sherpa.OfflineTtsConfig(model=m)
    if not c.validate():raise ValueError("invalid model")
    return sherpa.OfflineTts(c)

sys.path.insert(1,str(root))
from smooth import soften

def reference(stem="reference"):
    d=root/"Reference"
    source=next(f for f in d.glob(stem+".*") if f.suffix.lower() in (".wav",".flac",".m4a",".mp3",".mp4",".ogg"))
    text=(d/(stem+".txt")).read_text(encoding="utf-8-sig").strip()
    if not text:raise ValueError("reference text required")
    ref=None
    if source.suffix.lower()==".wav":
        with wave.open(str(source)) as w:
            if (w.getnchannels(),w.getsampwidth(),w.getframerate())==(1,2,24000):
                ref=np.frombuffer(w.readframes(24000*16),dtype="<i2").astype("f")/32768
    if ref is None:
        raw=subprocess.check_output([str(root.parent/"ElysiaBuddy"/"ffmpeg.exe"),"-v","error","-nostdin","-protocol_whitelist","file,pipe","-i",str(source),"-t","16","-vn","-ac","1","-ar","24000","-f","s16le","pipe:1"],timeout=20,creationflags=subprocess.CREATE_NO_WINDOW)
        ref=np.frombuffer(raw,dtype="<i2").astype("f")/32768
    if not 2*24000<=len(ref)<=15*24000 or np.max(abs(ref))<.015:raise ValueError("reference duration/volume")
    return text,ref

def parts(t):
    t=re.sub(r"https?://\S+|[`*#♪♡♥]|[\U00010000-\U0010ffff]|[\u200d\ufe0f]","",t)
    t=re.sub(r"\[([^\]]+)\]\([^)]+\)",r"\1",t)
    t=re.sub(r"(?<=\d)\.(?=\d)","点",t)
    t=re.sub(r"(\d+(?:点\d+)?)%",r"百分之\1",t)
    t=t.translate(str.maketrans("0123456789","零一二三四五六七八九"))
    t=re.sub(r"[ \t]+"," ",t).strip()

    t=re.sub(r"[。！？!?]{2,}", "。",t)
    t=re.sub(r"…+", "，",t)
    t=re.sub("[“”「」]", "",t)
    piece=""
    for line in re.split(r"(?<=[。！？!?；])|\n+",t):
        line=line.strip()
        if not line:continue
        if piece and len(piece)+len(line)>29:
            yield piece
            piece=""
        while len(line)>32:
            n=max(line.rfind(mark,12,32)+1 for mark in "，、,： ")
            n=n or 29
            if re.search(r"[\w一-龥]",line[:n]):yield line[:n]
            line=line[n:]
        if re.search(r"[\w一-龥]",line):
            piece+=line
            if piece[-1] not in "，。？！…?!；":piece+="。"
        if len(piece)>=11:
            yield piece
            piece=""
    if piece:yield piece

def cpu_chunks(t, sentences, prompt, ref, speed):
    import sherpa_onnx as sherpa
    c=sherpa.GenerationConfig()
    c.reference_audio=ref
    c.reference_sample_rate=24000
    c.reference_text=prompt
    c.num_steps=4
    c.speed=speed
    for sentence in sentences:
        yield np.asarray(t.generate(sentence,c).samples)

def trim_start(y):
    # Only cut leading silence. Leave a margin for soft consonants and breaths.
    frames=y[:len(y)//240*240].reshape(-1,240)
    active=np.flatnonzero(np.mean(frames**2,axis=1)>.005**2)
    if len(active) and active[0]>14:
        y=y[(active[0]-14)*240:]
        y[:120]*=np.linspace(0,1,120)
    return y

def render(text, engine=None, gpu=False):
    gentle=bool(re.search("晚安|好梦|早点睡|睡个好觉|慢慢来|不用着急|辛苦|别着急|没关系",text))
    prompt,ref=reference("gentle" if gentle and (root/"Reference/gentle.wav").exists() else "reference")
    speed=.89 if gentle else .86
    if engine is None:engine=load()
    chunks=engine.synthesize(parts(text),prompt,ref,speed) if gpu else cpu_chunks(engine,parts(text),prompt,ref,speed)
    for samples in chunks:
        if not len(samples) or not np.all(np.isfinite(samples)):raise ValueError("empty audio")
        data=(trim_start(soften(samples))*32767).astype("<i2").tobytes()
        yield data+bytes(3840)

def write_audio(dest,chunks):
    with wave.open(dest,"wb") as out:
        out.setparams((1,2,24000,0,"NONE","not compressed"))
        for data in chunks:out.writeframes(data)

def serve(gpu):
    import base64
    if gpu:
        from gpu_voice import Voice
        engine=Voice(os.environ.get("ELYSIA_DECODER","elysia")=="elysia")
    else:
        engine=load()
    # No network listener. EOF on the parent pipe also exits the worker.
    for line in sys.stdin.buffer:
        text=base64.b64decode(line).decode("utf-8")
        for data in render(text,engine,gpu):
            buf=io.BytesIO()
            write_audio(buf,[data])
            print(base64.b64encode(buf.getvalue()).decode("ascii"),flush=True)
        print("DONE",flush=True)
        del text

if __name__=="__main__":
    if sys.argv[1]=="serve":
        serve(sys.argv[2]=="gpu")
    elif sys.argv[1]=="check":
        t=load()
        print("ready",t.sample_rate)
    else:
        text=sys.stdin.buffer.read().decode("utf-8-sig")
        if sys.argv[1]=="stream":
            import base64
            for data in render(text):
                buf=io.BytesIO()
                write_audio(buf,[data])
                print(base64.b64encode(buf.getvalue()).decode("ascii"),flush=True)
        else:
            write_audio(sys.argv[1],render(text))


