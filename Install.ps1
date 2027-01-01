param([string]$Destination = "$env:LOCALAPPDATA\Programs\YueVoice", [switch]$NoShortcuts)
$ErrorActionPreference='Stop'
Set-Location -LiteralPath $PSScriptRoot
$null=New-Item -ItemType Directory -Force -Path $Destination
$Destination=(Resolve-Path -LiteralPath $Destination).Path
function FetchFile($url,$file,$hash){
 if((Test-Path -LiteralPath $file) -and (Get-FileHash -LiteralPath $file).Hash -eq $hash){return}
 Write-Host "Downloading $file"
 & "$env:SystemRoot\System32\curl.exe" --fail --location --retry 3 -C - $url -o "$file.part"
 if($LASTEXITCODE -ne 0){throw "Download interrupted. Re-run setup to resume."}
 if((Get-FileHash -LiteralPath "$file.part").Hash -ne $hash){throw "Checksum mismatch. Discard $file.part before retrying."}
 Move-Item -LiteralPath "$file.part" -Destination $file -Force
}
function RunUv {
 & "$Destination\tools\uv.exe" @args
 if($LASTEXITCODE -ne 0){throw "uv failed"}
}
FetchFile 'https://github.com/astral-sh/uv/releases/download/0.11.21/uv-x86_64-pc-windows-msvc.zip' "$Destination\uv.zip" 'ace861f360c6de2babedc1607d0f454b6b09a820dbc8182dc15af927e4df9589'
Expand-Archive -LiteralPath "$Destination\uv.zip" -DestinationPath "$Destination\tools" -Force
$env:UV_PYTHON_INSTALL_DIR="$Destination\python"
$env:UV_NO_CONFIG='1'
if(!(Test-Path "$Destination\runtime\Scripts\python.exe")){
 RunUv venv --managed-python --python 3.10 "$Destination\runtime"
}
RunUv pip install --only-binary :all: --python "$Destination\runtime\Scripts\python.exe" -r requirements.txt
$null=New-Item -ItemType Directory -Force -Path "$Destination\model"
$base='https://huggingface.co/Systran/faster-whisper-large-v3/resolve/edaa852ec7e145841d8ffdb056a99866b5f0a478'
foreach($line in Get-Content model.sha256){
 $hash,$name=$line -split '  '
 FetchFile "$base/$name" "$Destination\model\$name" $hash
}
foreach($file in 'YueVoice.exe','listener.py','engine.py','README.md'){Copy-Item -LiteralPath $file -Destination $Destination -Force}
if(!(Test-Path "$Destination\terms.txt")){Copy-Item terms.txt $Destination}
if(!$NoShortcuts){
 $shell=New-Object -ComObject WScript.Shell
 foreach($folder in 'DesktopDirectory','Startup'){
  $link=Join-Path ([Environment]::GetFolderPath($folder)) '粵聲 YueVoice.lnk'
  $shortcut=$shell.CreateShortcut($link)
  if((Test-Path -LiteralPath $link) -and $shortcut.TargetPath -ne "$Destination\YueVoice.exe"){Write-Warning "Existing shortcut preserved: $link";continue}
  $shortcut.TargetPath="$Destination\YueVoice.exe"
  $shortcut.WorkingDirectory=$Destination
  $shortcut.Save()
 }
}
Write-Host "Installed. Start $Destination\YueVoice.exe"
