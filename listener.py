"""Mic stays available while a separate, disposable process owns the model."""
import json, math, sys, re, os, base64, traceback, threading, subprocess, time, gc
from pathlib import Path

lock = threading.RLock()
worker = None

def send(kind, msg=""):
    with lock:
        print(kind+" "+base64.b64encode(msg.encode()).decode(), flush=True)

def inference():
    # Watch for pipe closure during startup without blocking Python imports.
    import ctypes, msvcrt
    peek=ctypes.WinDLL("kernel32").PeekNamedPipe
    handle=ctypes.c_void_p(msvcrt.get_osfhandle(sys.stdin.fileno()))
    loaded=threading.Event()
    def watch():
        while not loaded.wait(.1):
            if not peek(handle,None,0,None,None,None):
                os._exit(0)
    threading.Thread(target=watch,daemon=True).start()
    import engine as e
    import av
    import numpy as np
    config = e.ROOT/"device.txt"
    cpu = "--cpu" in sys.argv or (config.exists() and config.read_text().strip()=="cpu")
    device = "cpu" if cpu else "cuda"
    try:
        model = e.load(device)
    except Exception:
        if cpu: raise
        device = "cpu"
        model = e.load(device)
    send("loaded",device)
    loaded.set()
    def convert(rate,data):
        samples=np.frombuffer(data,dtype=np.float32)
        if rate==16000: return samples
        r=av.AudioResampler(format="flt",layout="mono",rate=16000)
        f=av.AudioFrame.from_ndarray(samples.reshape(1,-1),format="flt",layout="mono")
        f.sample_rate=rate
        return np.concatenate([x.to_ndarray()[0] for x in r.resample(f)+r.resample(None)])
    for header in sys.stdin.buffer:
        rate,size=map(int,header.split())
        data=sys.stdin.buffer.read(size)
        if len(data)!=size: break
        try:
            audio=convert(rate,data)
            try:
                text=e.decode(model,audio)
            except (RuntimeError,MemoryError):
                if device=="cpu": raise
                model=None
                gc.collect()
                device="cpu"
                model=e.load(device)
                send("cpu")
                text=e.decode(model,audio)
            send("text",text)
        except Exception as ex:
            send("error",str(ex))
        finally:
            data=audio=text=None
    os._exit(0)

def launch():
    global worker
    with lock:
        if worker is not None: return
        started=time.perf_counter()
        args=[sys.executable,"-B","-X","utf8","-u",str(Path(__file__).resolve()),"--engine"]
        if "--cpu" in sys.argv: args.append("--cpu")
        p=worker=subprocess.Popen(args,stdin=subprocess.PIPE,stdout=subprocess.PIPE,creationflags=subprocess.CREATE_NO_WINDOW)
        p.ready=threading.Event()
        p.failure=""
        def await_model():
            try:
                kind,msg=read(p)
                if kind!="loaded": raise RuntimeError(msg)
                with lock:
                    if worker is p:
                        send("loaded",msg+" %.1f %d"%(time.perf_counter()-started,p.pid))
            except Exception as ex:
                p.failure=str(ex)
                with lock:
                    if worker is p:
                        send("loadfailed",p.failure)
            finally:
                p.ready.set()
        threading.Thread(target=await_model,daemon=True).start()

def read(p):
    line=p.stdout.readline()
    if not line: raise RuntimeError("離線引擎已停止")
    kind,_,payload=line.partition(b" ")
    return kind.decode(),base64.b64decode(payload).decode()

def release():
    global worker
    with lock:
        p,worker=worker,None
    if p is not None:
        try: p.stdin.close()
        except OSError: pass
        try: p.wait(timeout=3)
        except subprocess.TimeoutExpired: p.kill()
        p.ready.wait(1)
        p.stdout.close()

def dots(text):
    return re.sub("…+", "...", text)

ROOT=Path(__file__).resolve().parent

def substitute(text, rules):
    # One pass. Prefer the longest match and never feed replacements back.
    lookup={}
    choices=[]
    for src,dst in sorted(rules,key=lambda row:-len(row[0])):
        if not src or len(src)>128 or len(dst)>256 or src.lower() in lookup:
            raise ValueError("Invalid substitution")
        lookup[src.lower()]=dst
        left=r"(?<![a-z0-9_])" if re.match("[a-zA-Z0-9_]",src[0]) else ""
        right=r"(?![a-z0-9_])" if re.match("[a-zA-Z0-9_]",src[-1]) else ""
        choices.append(left+re.escape(src)+right)
    if not choices:return text
    return re.sub("|".join(choices),lambda m:lookup[m[0].lower()],text,flags=re.I|re.ASCII)

def current_rules():
    path=ROOT/"rules.json"
    if not path.is_file():return []
    try:
        if path.stat().st_size>1048576:return []
        data=json.loads(path.read_text(encoding="utf-8-sig"))
        if not data.get("Enabled"):return []
        rows=data["Rows"]
        if not isinstance(rows,list) or len(rows)>250:return []
        for pair in rows:
            if not isinstance(pair,list) or len(pair)!=2 or not all(isinstance(s,str) for s in pair):return []
        if any(not src.strip() or len(src)>128 or len(dst)>256 for src,dst in rows):return []
        if len({src.lower() for src,_ in rows})!=len(rows):return []
        return rows
    except (OSError,ValueError,TypeError,KeyError,AttributeError):
        return []

def inputs(sd):
    hosts=sd.query_hostapis()
    for i,d in enumerate(sd.query_devices()):
        if d["max_input_channels"]>0:
            yield d["name"]+" ["+hosts[d["hostapi"]]["name"]+"]",i

def selected_device(sd, name):
    if not name:return None
    matches=[i for label,i in inputs(sd) if label==name]
    if len(matches)!=1:raise ValueError("microphone")
    return matches[0]

def meter(sd, name):
    device=selected_device(sd,name)
    rate=int(sd.query_devices(device,kind="input")["default_samplerate"])
    with sd.RawInputStream(device=device,samplerate=rate,channels=1,dtype="float32") as stream:
        for _ in range(75):
            buf,_=stream.read(rate//12)
            peak=max(map(abs,memoryview(buf).cast("f")),default=0)
            print(min(100,int(math.sqrt(min(1,peak))*100)),flush=True)

def mic_name():
    path=ROOT/"preferences.ini"
    if path.exists():
        for line in path.read_text(encoding="utf-8-sig").splitlines():
            if line.startswith("mic="):return base64.b64decode(line[4:]).decode()
    return ""

def deliver(msg,mode,partial=False):
    simple=mode.endswith(" simplified")
    mode=mode.split(" ")[0]
    rules=current_rules()
    def output(kind,text):
        text=substitute(text,rules)
        if simple:
            from opencc import OpenCC
            text=OpenCC("hk2s").convert(text)
        send(kind,text)
    original=dots(msg)
    if partial or not original or mode not in ("formal","yue"):
        if simple or rules:send("source",original)
        output("partial" if partial else "text",original)
        return
    send("editing",original)
    try:
        import editor
        def progress(i,total):
            if total>1:send("progress",str(i)+" / "+str(total))
        result,kept=editor.edit_long(original,mode,progress)
        if result:
            output(("fallback" if result==original else "mixed") if kept else "edited",result)
            return
    except Exception:
        pass
    output("fallback",original)

def transcribe(rate,data,partial=False,mode="raw"):
    p=worker
    p.ready.wait()
    if p.failure: raise RuntimeError(p.failure)
    started=time.perf_counter()
    p.stdin.write(("%d %d\n"%(rate,len(data))).encode())
    p.stdin.write(data)
    p.stdin.flush()
    while True:
        kind,msg=read(p)
        if kind=="cpu":
            send(kind)
            continue
        if kind!="text": raise RuntimeError(msg)
        send("duration","%.2f"%(time.perf_counter()-started))
        deliver(msg,mode,partial)
        return

def listen():
    import sounddevice as sd
    if "--devices" in sys.argv:
        for label,_ in inputs(sd):print(base64.b64encode(label.encode()).decode())
        return
    if "--meter" in sys.argv:
        meter(sd,base64.b64decode(sys.argv[-1]).decode() if sys.argv[-1]!="default" else "")
        return
    stream=None
    mode="raw"
    chunks=[]
    def capture(data,frames,timing,status):
        nonlocal lost
        lost=lost or status.input_overflow
        chunks.append(bytes(data))
    if "--test" in sys.argv:
        import wave
        with wave.open(sys.argv[2]) as f:
            assert f.getsampwidth()==2 and f.getnchannels()==1
            import numpy as np
            data=np.frombuffer(f.readframes(f.getnframes()),dtype="<i2").astype("float32")/32768
            launch()
            transcribe(f.getframerate(),data.tobytes())
        return
    cmd_refresh=False
    send("ready")
    for line in sys.stdin:
        try:
            cmd=line.strip()
            if cmd=="quit": break
            if cmd=="refresh" and stream is None:cmd_refresh=True
            if cmd=="install-editor" and stream is None:
                try:
                    import editor
                    editor.install()
                    send("installed")
                except Exception:
                    send("installerror")
            elif cmd=="warm" and stream is None:
                launch()
            elif cmd=="sleep" and stream is None:
                release()
                send("asleep")
            elif cmd in ("start","start raw","start yue","start formal","start raw simplified","start yue simplified","start formal simplified") and stream is None:
                mode=cmd.partition(" ")[2] or "raw"
                chunks,lost=[],False
                try:
                    name=mic_name()
                    if name or cmd_refresh:
                        # Refresh PortAudio only between streams, after a device change.
                        sd._terminate()
                        sd._initialize()
                        cmd_refresh=False
                    index=selected_device(sd,name)
                    opts={} if index is None else {"device":index}
                    rate=int(sd.query_devices(kind="input",**opts)["default_samplerate"])
                    stream=sd.RawInputStream(samplerate=rate,channels=1,dtype="float32",callback=capture,**opts)
                    stream.start()
                except Exception:
                    if stream is not None:stream.close()
                    chunks.clear()
                    stream=None
                    send("micerror")
                    continue
                send("record")
                launch()
            elif cmd in ("stop","cancel") and stream is not None:
                if not getattr(stream,"active",True):lost=True
                stream.stop()
                stream.close()
                stream=None
                if cmd=="cancel":
                    chunks.clear()
                    send("idle")
                    continue
                if not chunks: raise ValueError("未收到錄音")
                try: transcribe(rate,b"".join(chunks),lost,mode)
                finally: chunks.clear()
        except Exception as ex:
            if stream is not None: stream.close()
            stream=None
            chunks.clear()
            release()
            send("error",str(ex))
    if stream is not None: stream.close()

if __name__=="__main__":
    try:
        if "--engine" in sys.argv: inference()
        else: listen()
    except Exception:
        send("fatal",traceback.format_exc()[-900:])
    finally:
        release()
