$ErrorActionPreference='Stop'
Set-Location (Split-Path $PSScriptRoot -Parent)
$version=(Get-Item dist\YueVoice.exe).VersionInfo.ProductVersion
if ($version -notmatch '^\d+\.\d+\.\d+$') {throw 'Invalid product version'}
if ($env:GITHUB_REF_TYPE -eq 'tag' -and $env:GITHUB_REF_NAME -ne "v$version") {throw 'Version tag mismatch'}
$name="YueVoice-Setup-$version-x64.exe"
$setup=Get-Item "dist\$name"
foreach ($file in @($setup,(Get-Item dist\YueVoice.exe),(Get-Item dist\Uninstall.exe))) {
    $info=$file.VersionInfo
    if ($info.ProductName -ne '粵聲 YueVoice' -or $info.ProductVersion -ne $version -or $info.FileVersion -ne "$version.0") {
        throw "Invalid executable metadata $file ($($info.ProductName), $($info.FileVersion), $($info.ProductVersion))"
    }
}
if ((Get-Content dist\SHA256SUMS.txt -Raw).Trim() -cne "$((Get-FileHash $setup.FullName).Hash)  $name") {throw 'Installer hash mismatch'}
$assembly=[Reflection.Assembly]::Load([IO.File]::ReadAllBytes($setup.FullName))
$expected='YueVoice.exe Uninstall.exe inventory.py ai.sha256 LICENSE THIRD_PARTY_NOTICES.md PRIVACY.md DISCLAIMER.md CHANGELOG.md README.md terms.txt engine.py listener.py editor.py requirements.txt cuda.txt model.sha256'.Split(' ')
if (Compare-Object $expected $assembly.GetManifestResourceNames()) {throw 'Unexpected installer resources'}
foreach ($entry in $expected) {
    $source=if ($entry.EndsWith('.exe')) {"dist\$entry"} else {$entry}
    $stream=$assembly.GetManifestResourceStream($entry)
    try {
        if ((Get-FileHash -InputStream $stream).Hash -ne (Get-FileHash -LiteralPath $source).Hash) {throw "Payload mismatch $entry"}
    } finally {$stream.Dispose()}
}
Write-Output "Verified $name and $($expected.Count) resources."

$csc="$env:SystemRoot\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
& $csc /nologo /codepage:65001 /platform:x64 /r:dist\YueVoice.exe /out:dist\FeaturesTest.exe ci\FeaturesTest.cs
if($LASTEXITCODE){throw 'Feature test compilation failed'}
& .\dist\FeaturesTest.exe
if($LASTEXITCODE){throw 'Feature tests failed'}
