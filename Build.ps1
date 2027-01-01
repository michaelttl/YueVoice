param([switch]$Test)
$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
$null=New-Item -Force -ItemType Directory dist
$csc="$env:SystemRoot\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
& $csc /nologo /codepage:65001 /target:winexe /platform:x64 /out:dist\YueVoice.exe Voice.cs
if($LASTEXITCODE){throw 'Compilation failed'}
$files='README.md','terms.txt','engine.py','listener.py','requirements.txt','cuda.txt','model.sha256','dist\YueVoice.exe'
$res=$files | ForEach-Object {"/resource:$_,$([IO.Path]::GetFileName($_))"}
$flags=@('/target:winexe')
$setup='YueVoice-Setup-1.1.0-x64.exe'
if($Test){$flags=@('/target:exe','/define:TEST');$setup='TestRepair.exe'}
& $csc /nologo /codepage:65001 /platform:x64 /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll /r:Microsoft.CSharp.dll @flags @res "/out:dist\$setup" Setup.cs
if($LASTEXITCODE){throw 'Setup compilation failed'}
if(!$Test){"$((Get-FileHash "dist\$setup").Hash)  $setup" | Set-Content -Encoding ascii dist\SHA256SUMS.txt}
