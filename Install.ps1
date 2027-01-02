# Source checkout only. Release users can directly run the checksum-verified setup.
$ErrorActionPreference='Stop'
& "$PSScriptRoot\Build.ps1"
Start-Process -FilePath "$PSScriptRoot\dist\YueVoice-Setup-1.7.0-x64.exe"
