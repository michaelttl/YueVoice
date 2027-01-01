"""Build a relative ownership list without claiming unrelated user files."""
from pathlib import Path
from importlib import metadata
import sys, os

root=Path(__file__).resolve().parent

def collect():
    runtime=root/'runtime'
    if Path(sys.prefix).resolve()!=runtime.resolve():raise RuntimeError("Unexpected environment")
    files=set()
    def remember(f):
        f=Path(os.path.abspath(f))
        if f.is_relative_to(runtime) and f.is_file():
            files.add(f.relative_to(root).as_posix())
    for dist in metadata.distributions(path=[str(runtime/'Lib/site-packages')]):
        for item in dist.files or ():
            remember(dist.locate_file(item))
    for name in ['pyvenv.cfg','.gitignore','CACHEDIR.TAG','.lock','Lib/site-packages/_virtualenv.py','Lib/site-packages/_virtualenv.pth']:
        remember(runtime/name)
    for name in ['python.exe','pythonw.exe','activate','activate.bat','activate.ps1','activate.csh','activate.fish','activate.nu','activate_this.py','deactivate.bat','pydoc.bat']:
        remember(runtime/'Scripts'/name)
    for p in (runtime/'Lib').rglob('*.pyc'):
        if p.parent.name=='__pycache__':remember(p)
    for name in ('editor','inventory','engine','listener'):
        for f in (root/'__pycache__').glob(name+'.*.pyc'):
            files.add(f.relative_to(root).as_posix())
    old=root/'owned.txt'
    if old.is_file():
        files.update(f for f in old.read_text(encoding='utf-8-sig').splitlines() if f.startswith('python/'))
    base=Path(sys.base_prefix).resolve()
    if base.is_relative_to((root/'python').resolve()) and base.name.startswith('cpython-'):
        for filename in ('.gitignore','.lock'):
            if (root/'python'/filename).is_file():files.add('python/'+filename)
        for p in base.rglob('*'):
            if not p.is_file() or p.is_symlink():continue
            rel=p.relative_to(root).as_posix()
            if (root/'python.new').exists() or p.suffix=='.pyc' or (not old.exists() and p.suffix.lower() in
                ('.py','.pyd','.dll','.exe','.lib','.h','.pdb','.cat','.pth','.zip','.def','.tcl','.enc','.msg','.tm','.ico','.bmp','.gif','.cfg','.ini','.pem','.whl')):
                files.add(rel)
    tmp=root/'owned.new'
    tmp.write_text('\n'.join(sorted(files))+'\n',encoding='utf8')
    tmp.replace(old)
    (root/'python.new').unlink(missing_ok=True)

def repair():
    import editor
    editor.BASE=root/'model'
    editor.BASE.mkdir(exist_ok=True)
    for row in (root/'model.sha256').read_text(encoding='ascii').splitlines():
        if not row.strip():continue
        sha,name=row.split()
        if name not in ('config.json','model.bin','preprocessor_config.json','tokenizer.json','vocabulary.json'):
            raise ValueError('Unsupported model file')
        editor.fetch('https://huggingface.co/Systran/faster-whisper-large-v3/resolve/edaa852ec7e145841d8ffdb056a99866b5f0a478/'+name,name,sha.lower())

if __name__=='__main__':
    if sys.argv[1]=='collect':collect()
    elif sys.argv[1]=='speech':repair()
    elif sys.argv[1]=='ai':
        import editor
        editor.install()
    else:raise ValueError('Unknown task')
