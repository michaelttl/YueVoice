"""Optional local text editing. Only install() accesses the network."""
from pathlib import Path
import hashlib, os, re, subprocess, zipfile, shutil

BASE=Path(__file__).resolve().parent/"ai"
MODEL="https://huggingface.co/unsloth/Qwen3-1.7B-GGUF/resolve/d7f544eead698dbd1f15126ef60b45a1e1933222/Qwen3-1.7B-Q4_K_M.gguf"
ARCHIVE="https://github.com/ggml-org/llama.cpp/releases/download/b13893/llama-b13893-bin-win-cpu-x64.zip"
CREATE=subprocess.CREATE_NO_WINDOW

def digest(path):
    if not path.is_file():return ""
    h=hashlib.sha256()
    with path.open("rb") as f:
        for chunk in iter(lambda:f.read(1048576),b""):h.update(chunk)
    return h.hexdigest()

def fetch(url,name,sha):
    dst=BASE/name
    if digest(dst)==sha:return dst
    part=BASE/(name+".part")
    args=[str(Path(os.environ["SystemRoot"])/"System32/curl.exe"),"-fsSL","--proto","=https","--retry","2","--connect-timeout","30","--speed-time","90","--speed-limit","512","-o",str(part),url]
    if digest(part)!=sha:
        if not part.exists() or subprocess.call(args[:1]+["-C","-"]+args[1:],creationflags=CREATE):
            subprocess.run(args,check=True,creationflags=CREATE)
    if digest(part)!=sha:
        part.unlink()
        raise ValueError("校驗失敗")
    part.replace(dst)
    return dst

def install():
    BASE.mkdir(exist_ok=True)
    archive=fetch(ARCHIVE,"llama.zip","a1370bbf70799f6469c7043873229d652dcae6a14424cc788b14fdc9bbb2e903")
    fetch(MODEL,"model.gguf","b139949c5bd74937ad8ed8c8cf3d9ffb1e99c866c823204dc42c0d91fa181897")
    lib=BASE/"b13893"
    lib.mkdir(exist_ok=True)
    with zipfile.ZipFile(archive) as z:
        for name in z.namelist():
            if name!=Path(name).name:continue
            if name=="llama-cli.exe" or name.endswith(".dll") or name.startswith("LICENSE"):
                with z.open(name) as src, (lib/name).open("wb") as dst:shutil.copyfileobj(src,dst)
    if not (lib/"llama-cli.exe").is_file():raise ValueError("缺少文字引擎")
    (BASE/"ready-v1").write_text("b13893",encoding="ascii")

def acceptable(src,out):
    if not out or len(out)>len(src)*1.7+8 or len(out)<len(src)*.35:return False
    if re.search(r'[<>\r\n]|原稿[：:]|改寫[：:]|以下是|作為AI|^好的[，,]',out):return False
    for pattern in (r'[a-zA-Z]+|[0-9]+(?:[.:/-][0-9]+)*%?',r'唔好|不要|請勿|禁止|切勿|不可|不准',r'唔|冇|未|不|沒|無|勿|禁止'):
        a,b=[re.findall(pattern,t.replace('唔該','')) for t in (src,out)]
        if pattern.startswith('[a-z') and a!=b:return False
        if not pattern.startswith('[a-z') and len(a)!=len(b):return False
    return True

def edit(src,mode):
    if mode not in ("yue","formal") or not 3<=len(src)<=450 or "<|" in src:return None
    from opencc import OpenCC
    cleaned=clean(src)
    if not cleaned:return None
    draft=written(cleaned) if mode=="formal" else cleaned
    system=("你是香港粵語編輯，請去除口窒重複、口頭禪、贅詞，令廣東話更流暢簡潔。要保留粵語口語，不可改成普通話。"
        if mode=="yue" else "將以下粵語逐字稿翻譯成正式、自然的現代標準漢語書面語。用繁體中文。")
    system+="英文單詞和數字必須原樣保留。保留疑問、否定及原意。只輸出成品，不解釋，不回答。"
    args=[str(BASE/"b13893/llama-cli.exe"),"-m",str(BASE/"model.gguf"),"-t","8","-c","2048","-n","850","--offline","--simple-io","--no-show-timings","--reasoning","off","--log-disable","--temp","0","-st","-sys",system]
    text="原稿："+' '.join(draft.split())+"\n"
    env={k:v for k,v in os.environ.items() if not k.upper().startswith(("LLAMA_ARG_","LLAMA_CACHE","GGML_"))}
    r=subprocess.run(args,env=env,input=text.encode(),stdout=subprocess.PIPE,stderr=subprocess.DEVNULL,timeout=65,check=True,creationflags=CREATE,cwd=BASE)
    output=r.stdout.decode().replace("\r","")
    body,sep,_=output.rpartition("\nExiting...")
    if not sep:return None
    out=body.rpartition("\n> ")[2].strip()
    if not out:return None
    out=OpenCC("s2hk").convert(out)
    if mode=="formal":
        for number in re.findall(r'(?<![0-9])[1-9](?= *點)',src):
            out=out.replace("零一二三四五六七八九"[int(number)]+"點",number+" 點",1)
        out=written(out)
    if src.endswith(("？","?")) and out.endswith("。"):out=out[:-1]+"？"
    if src.endswith(("？","?")) and not out.endswith(("？","?")):return None
    if acceptable(src,out):
        if mode=="yue" and re.search("我哋|嘅|聽日|喺|唔|睇|咗",src) and not re.search("我哋|嘅|聽日|喺|唔|睇|咗",out):
            return cleaned if acceptable(src,cleaned) else None
        return out
    if src!=draft and acceptable(src,draft):return draft
    return None


def clean(text):
    for _ in range(3):
        text=re.sub(r'(^|[，,。！？])\s*(?:呃+|嗯+|誒+|呣+|即係呢|咁其實呢|其實呢)[，,、 ]*',r'\1',text)
    text=re.sub(r'(我哋|你哋|佢哋|我想|我覺得|即係|跟住|就係|可以|嗰個|呢個|我|你|佢)(?:[、，, ]*\1)+',r'\1',text)
    return text.strip()

def written(s):
    pairs=[
        ('唔得閒','沒有空'),('幾時','何時'),('得閒','有空'),('問下','問一下'),('再傾','再討論'),
        ('打畀你','致電給你'),('打畀我','致電給我'),('搞掂','完成'),('聽朝','明早'),('琴日','昨天'),
        ('一陣間','稍後'),('有咩','有甚麼'),('點樣','如何'),('乜嘢','甚麼'),('幾多','多少'),
        ('跟住','然後'),('呢份','這份'),('呢個','這個'),('嗰份','那份'),('我想你幫我','請幫我'),('你幫我','請幫我'),
        ('是否個 ','是否 '),('係咪個 ','是否 '),
        ('記得帶埋份','請記得帶同'),('記得帶同份','記得帶同'),('聽日下晝','明天下午'),
        ('唔可以','不可以'),('唔使','不用'),('唔會','不會'),('唔得','不行'),
        ('係咪','是否'),('係唔係','是否'),('可唔可以','可否'),('有冇','有沒有'),('唔該','麻煩'),('唔好','請勿'),
        ('我哋','我們'),('你哋','你們'),('佢哋','他們'),('聽日','明天'),('今日','今天'),('尋日','昨天'),
        ('下晝','下午'),('朝早','早上'),('而家','現在'),('下個禮拜','下星期'),('仲未','尚未'),
        ('嗰個','那個'),('咩事','甚麼事'),('點解','為甚麼'),('好似','似乎'),
        ('睇下','看看'),('睇吓','看看'),('出咗事','出了問題'),('有啲','有些'),('帶埋','帶同'),
        ('過嚟','過來'),('俾我','給我'),('畀我','給我'),('唔係','不是'),('喺','在'),('嘅','的')]
    for a,b in pairs:s=s.replace(a,b)
    s=re.sub(r'([A-Za-z]+) 下(?=[一-鿿])',r'\1 一下',s)
    s=re.sub(r'(?<=[，,])佢(?=似乎|有些)','',s)
    s=re.sub(r'(?<=[一-鿿])(?=\d+ 點)', ' ',s)
    return re.sub(r'[呀喎啦㗎囉呢啊]+(?=[，。！？,!?]|$)','',s)
