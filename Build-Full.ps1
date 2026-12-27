param([string]$WeaselInstaller = "$PSScriptRoot\Installer\cache\weasel-0.18.0.0-installer.exe")
$ErrorActionPreference='Stop'
Set-Location -LiteralPath $PSScriptRoot
& "$PSScriptRoot\build.ps1"
$weasel='weasel-0.18.0.0-installer.exe'
$sha='F2EEBDC008DF4516A3392FB581885974A1AF4A66AEF8609BBDC9F7910B9943A8'
if(!(Test-Path -LiteralPath $WeaselInstaller)){
 if($PSBoundParameters.ContainsKey('WeaselInstaller')){throw 'Local installer not found'}
 New-Item -ItemType Directory -Force 'Installer\cache'|Out-Null
 Invoke-WebRequest -UseBasicParsing -Uri "https://github.com/rime/weasel/releases/download/0.18.0/$weasel" -OutFile $WeaselInstaller
}
if((Get-FileHash -LiteralPath $WeaselInstaller).Hash -ne $sha){throw 'Unexpected Weasel installer SHA256'}
$out=Join-Path $PSScriptRoot ('Build\'+(Get-Date -Format 'yyyyMMdd-HHmmss-fff'))
New-Item -ItemType Directory $out|Out-Null
$base=Join-Path $out 'Template'
Copy-Item -LiteralPath "$PSScriptRoot\Installer\Template" -Destination $base -Recurse
Copy-Item -LiteralPath $WeaselInstaller -Destination (Join-Path $base $weasel)
$items=foreach($rel in Get-Content 'Installer\files.txt' -Encoding UTF8){
 if(!$rel){continue}
 $dest=Join-Path "$base\Pet" $rel
 if($rel -notin 'Rime25\aba_pinyin.dict.yaml','Rime25\aba_shortcuts.txt','Rime25\aba_lex27.hash'){
  New-Item -ItemType Directory (Split-Path -Parent $dest) -Force|Out-Null
  Copy-Item -LiteralPath (Join-Path $PSScriptRoot $rel) -Destination $dest
 }
 [pscustomobject]@{file="Pet\$rel";sha=(Get-FileHash -LiteralPath $dest).Hash}
}
$items|ConvertTo-Json|Set-Content "$base\hashes.json" -Encoding UTF8
& "$base\Setup.ps1" -Mode Check
Set-Location -LiteralPath $PSScriptRoot
Add-Type -AssemblyName System.IO.Compression.FileSystem
$archive=Join-Path $out 'FullPayload.zip'
[IO.Compression.ZipFile]::CreateFromDirectory($base,$archive,[IO.Compression.CompressionLevel]::Optimal,$false,[Text.Encoding]::UTF8)
$exe=Join-Path $out 'Aba-Full.exe'
& "$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /platform:x64 /optimize+ /codepage:65001 "/out:$exe" "/resource:$archive,FullPayload" /r:System.Windows.Forms.dll /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll /r:Microsoft.CSharp.dll "$PSScriptRoot\Installer\FullSetup36.cs"
if($LASTEXITCODE){throw 'Full installer build failed'}
Write-Host $exe
