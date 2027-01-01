$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
$null=New-Item -Force -ItemType Directory dist
& "$env:SystemRoot\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /codepage:65001 /target:winexe /platform:x64 /out:dist\YueVoice.exe Voice.cs
if($LASTEXITCODE){throw 'Compilation failed'}
$zip='YueVoice-1.0.0-win-x64.zip'
Compress-Archive -Path dist\YueVoice.exe,README.md,terms.txt,engine.py,listener.py,requirements.txt,model.sha256,Install.cmd,Install.ps1 -DestinationPath "dist\$zip" -Force
"$((Get-FileHash "dist\$zip").Hash)  $zip" | Set-Content -Encoding ascii dist\SHA256SUMS.txt
