"""Set up the optional Windows voice engine. Run with 64-bit CPython 3.13."""
import base64, hashlib, io, json, os, shutil, subprocess, sys, tarfile, tempfile, wave, zipfile
from pathlib import Path
from urllib.parse import quote

ROOT = Path(__file__).resolve().parent
os.chdir(ROOT)
env = ROOT/'env/Scripts/python.exe'
ready = ROOT/'ready-v13.flag'
hf = 'https://huggingface.co/lj1995/GPT-SoVITS/resolve/8f8857563c040d542de108a2c18b0425abd6c9c5/'
asr_url = 'https://github.com/k2-fsa/sherpa-onnx/releases/download/asr-models/sherpa-onnx-paraformer-zh-small-2024-03-09.tar.bz2'
asr = {'model.int8.onnx':'3ef6c19369b912f7caf3cef8e545c5ccd1a33d9d7ec792a46668dc41c4b229ec',
       'tokens.txt':'4b2d964e18b9cf139b473003b6698fb2ed9a2a5ec55b93daa677b28f578897aa'}
profiles = 'https://github.com/Sun-Elysiachlorotica/ElysiaBuddy/releases/download/v1.3.0/profile13.zip'
checks = json.loads(Path('checksums.json').read_text('utf8'))

def valid(path,digest):
    if not path.is_file(): return False
    with path.open('rb') as stream:
        return hashlib.file_digest(stream,'sha256').hexdigest()==digest

def download(url,path):
    print('Downloading',path.name,flush=True)
    subprocess.run(['curl.exe','--fail','--location','--proto','=https','--retry','3',
                    '--connect-timeout','30','--output',str(path),url],check=True)

def install_file(path,digest,write):
    if valid(path,digest): return
    path.parent.mkdir(parents=True,exist_ok=True)
    tmp=path.with_suffix(path.suffix+'.part')
    write(tmp)
    if not valid(tmp,digest): raise ValueError('Invalid checksum: '+str(path))
    tmp.replace(path)

def unpack(stream,tmp):
    with tmp.open('wb') as out: shutil.copyfileobj(stream,out)

def assets():
    local={k:h for k,h in checks.items() if k.endswith('.pt')}
    if not all(valid(Path(k),h) for k,h in local.items()):
        path=Path('profile13.zip')
        install_file(path,'bf42944b963ed33eac7ac0ce8cdb40193bb68f9c8e9a31249fd9464aaeff1ed2',lambda tmp:download(profiles,tmp))
        with zipfile.ZipFile(path) as src:
            for name,h in local.items():
                install_file(Path(name),h,lambda tmp:unpack(src.open(name),tmp))
    for name,h in checks.items():
        if name.startswith('weights/'):
            url=hf+quote(name[8:])+'?download=true'
            install_file(Path(name),h,lambda tmp:download(url,tmp))
    if not all(valid(Path('asr')/k,h) for k,h in asr.items()):
        with tempfile.TemporaryDirectory(dir=ROOT) as tmp:
            path=Path(tmp)/'asr.tar.bz2'
            download(asr_url,path)
            with tarfile.open(path,'r:bz2') as archive:
                for member in archive:
                    key=Path(member.name).name
                    if member.isfile() and key in asr:
                        install_file(Path('asr')/key,asr[key],lambda f:unpack(archive.extractfile(member),f))
    if not all(valid(Path('asr')/k,h) for k,h in asr.items()):raise ValueError('Incomplete ASR files')

def test():
    for script in ['service.py','express.py']:
        print('Testing',script,flush=True)
        result=subprocess.run([str(env),'-I',script],input=base64.b64encode('今天也辛苦啦。'.encode())+b'\n',
                              stdout=subprocess.PIPE,timeout=180,check=True)
        lines=result.stdout.splitlines()
        if not lines or lines[-1]!=b'DONE':raise RuntimeError('No response from '+script)
        with wave.open(io.BytesIO(base64.b64decode(lines[0],validate=True))) as f:
            if f.getframerate()!=32000 or f.getnframes()<6000:raise RuntimeError('Invalid synthesis')
    ready.write_text('v1.3.0\n',encoding='ascii')
    print('Voice engines are ready. Restart ElysiaBuddy.')

if __name__=='__main__':
    if sys.version_info[:2]!=(3,13) or sys.maxsize<=2**32:raise SystemExit('Requires Python 3.13 x64.')
    if not (ROOT.parent/'VoiceKit/lib/sherpa_onnx').is_dir():raise SystemExit('Extract the complete ElysiaBuddy Windows package first.')
    ready.unlink(missing_ok=True)
    if '--verify' not in sys.argv:
        subprocess.run([sys.executable,'-I','-m','venv','env'],check=True)
        pip=[str(env),'-I','-m','pip','install','--disable-pip-version-check','--no-cache-dir']
        subprocess.run(pip+['torch==2.7.0','--index-url','https://download.pytorch.org/whl/cu118'],check=True)
        subprocess.run(pip+['-r','requirements.txt'],check=True)
    assets()
    test()
