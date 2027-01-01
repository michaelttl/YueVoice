import os,sys,time,re
from pathlib import Path
ROOT=Path(__file__).resolve().parent
os.environ.update(HF_HUB_OFFLINE="1",HF_HUB_DISABLE_TELEMETRY="1",TRANSFORMERS_OFFLINE="1")
dirs=list((Path(sys.prefix)/"Lib/site-packages/nvidia").glob("*/bin"))
dlls=[os.add_dll_directory(str(d)) for d in dirs]
os.environ["PATH"]=os.pathsep.join([str(d) for d in dirs]+[os.environ["PATH"]])
from faster_whisper import WhisperModel
from opencc import OpenCC
import numpy as np
cc=OpenCC("s2hk")
def load(device="cuda"):
    return WhisperModel(str(ROOT/"model"),device=device,compute_type="int8_float16" if device=="cuda" else "int8",local_files_only=True,cpu_threads=8)
def decode(model,audio,lang="yue"):
    words=(ROOT/"terms.txt").read_text(encoding="utf-8-sig").strip()[:350]
    segs,info=model.transcribe(audio,language=lang,beam_size=5,temperature=0.0,
        initial_prompt="我哋而家喺度講緊廣東話，啲嘢係咁樣嘅，你知唔知呀？呢個 project 係用 English 同廣東話。"+words,
        vad_filter=True,vad_parameters=dict(min_silence_duration_ms=650,speech_pad_ms=350,threshold=0.38),
        condition_on_previous_text=False,without_timestamps=False)
    result=cc.convert("".join(s.text for s in segs).strip())
    for term in re.findall(r"[A-Za-z][A-Za-z0-9]*(?: [A-Za-z]+)*",words):
        result=re.sub(r"(?<![a-zA-Z0-9])"+re.escape(term)+r"(?![a-zA-Z0-9])",term,result,flags=re.I)
    result=re.sub(r"(?<=[一-鿿A-Za-z]), *(?=[一-鿿])","，",result)
    return re.sub(r"(?<=[一-鿿])\?","？",result)
if __name__=="__main__":
    m=load(sys.argv[2] if len(sys.argv)>2 else "cuda")
    for lang in ["yue","zh","yue"]:
        t=time.time()
        print(lang,decode(m,sys.argv[1],lang),round(time.time()-t,2),flush=True)
    assert not decode(m,np.zeros(32000,dtype=np.float32))


