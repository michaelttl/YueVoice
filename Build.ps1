param([switch]$Test)
$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
$null=New-Item -Force -ItemType Directory dist
$csc="$env:SystemRoot\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
& $csc /nologo /codepage:65001 /target:winexe /platform:x64 /win32icon:YueVoice.ico /resource:YueVoice.ico /resource:Recording.ico /r:Microsoft.CSharp.dll /out:dist\YueVoice.exe /r:System.Runtime.Serialization.dll Voice.cs Features.cs Settings.cs Assets.cs I18n.cs VersionInfo.cs LoginShortcut.cs
if($LASTEXITCODE){throw 'Compilation failed'}
& $csc /nologo /codepage:65001 /target:winexe /platform:x64 /win32icon:YueVoice.ico /r:Microsoft.CSharp.dll /out:dist\Uninstall.exe Uninstall.cs I18n.cs VersionInfo.cs LoginShortcut.cs Assets.cs
if($LASTEXITCODE){throw 'Uninstaller compilation failed'}
$files='dist\Uninstall.exe','inventory.py','ai.sha256','LICENSE','THIRD_PARTY_NOTICES.md','PRIVACY.md','DISCLAIMER.md','CHANGELOG.md','README.md','terms.txt','engine.py','listener.py','editor.py','requirements.txt','cuda.txt','model.sha256','dist\YueVoice.exe'
$res=$files | ForEach-Object {"/resource:$_,$([IO.Path]::GetFileName($_))"}
$flags=@('/target:winexe')
$version=(Get-Item dist\YueVoice.exe).VersionInfo.ProductVersion
$setup="YueVoice-Setup-$version-x64.exe"
if($Test){$flags=@('/target:exe','/define:TEST');$setup='TestRepair.exe'}
& $csc /nologo /codepage:65001 /platform:x64 /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll /r:Microsoft.CSharp.dll @flags @res /win32icon:YueVoice.ico "/out:dist\$setup" Setup.cs I18n.cs VersionInfo.cs LoginShortcut.cs Assets.cs
if($LASTEXITCODE){throw 'Setup compilation failed'}
if(!$Test){"$((Get-FileHash "dist\$setup").Hash)  $setup" | Set-Content -Encoding ascii dist\SHA256SUMS.txt}
