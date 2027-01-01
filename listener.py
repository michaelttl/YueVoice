import sys,base64,traceback,gc
def send(kind,msg=""):
    print(kind+" "+base64.b64encode(msg.encode()).decode(),flush=True)
try:
    import sounddevice as sd
    import engine as e
    import numpy as np
    import av
    def resample(samples,rate):
        if rate==16000:return samples
        r=av.AudioResampler(format="flt",layout="mono",rate=16000)
        f=av.AudioFrame.from_ndarray(samples.reshape(1,-1),format="flt",layout="mono")
        f.sample_rate=rate
        return np.concatenate([x.to_ndarray()[0] for x in r.resample(f)+r.resample(None)])
    def capture(data,frames,timing,status):
        if status.input_overflow:lost.append(True)
        chunks.append(data[:,0].copy())
    def warm(device):
        m=e.load(device)
        list(m.transcribe(np.zeros(16000,dtype=np.float32),language="yue",beam_size=1,temperature=0.0)[0])
        return m
    config=e.ROOT/"device.txt"
    cpu="--cpu" in sys.argv or (config.exists() and config.read_text().strip()=="cpu")
    device="cpu" if cpu else "cuda"
    try:model=warm(device)
    except Exception:
        if device=="cpu":raise
        device="cpu"
        model=warm(device)
    if "--test" in sys.argv:
        a=__import__("faster_whisper.audio",fromlist=["decode_audio"]).decode_audio(sys.argv[2],sampling_rate=48000)
        rate=48000
        send("text",e.decode(model,resample(a,rate)))
        sys.exit()
    send("ready",device)
    stream=None
    for cmd in sys.stdin:
        try:
            cmd=cmd.strip()
            if cmd=="quit":break
            if cmd=="start" and stream is None:
                chunks,lost=[],[]
                rate=int(sd.query_devices(kind="input")["default_samplerate"])
                stream=sd.InputStream(samplerate=rate,channels=1,dtype="float32",callback=capture)
                stream.start()
                send("record")
            elif cmd in ("stop","cancel") and stream is not None:
                stream.stop()
                stream.close()
                stream=None
                if cmd=="cancel":
                    chunks.clear()
                    send("idle")
                    continue
                if not chunks:raise ValueError("未收到錄音")
                a=resample(np.concatenate(chunks),rate)
                chunks.clear()
                try:
                    try:txt=e.decode(model,a)
                    except (RuntimeError,MemoryError):
                        if device=="cpu":raise
                        model=None
                        gc.collect()
                        device="cpu"
                        model=warm(device)
                        send("cpu")
                        txt=e.decode(model,a)
                    send("partial" if lost else "text",txt)
                    txt=None
                finally:del a
        except Exception as ex:
            if stream is not None:stream.close()
            stream=None
            chunks=[]
            send("error",str(ex))
    if stream is not None:stream.close()
except Exception:
    send("fatal",traceback.format_exc()[-900:])
