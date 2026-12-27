$j=Get-Content manifest.json -Raw|ConvertFrom-Json;$base=$PWD.Path
$j|ForEach-Object -Parallel { $out=Join-Path $using:base $_.target; if(Test-Path $out){return};$src=$_.src
foreach($url in @($src,($src -replace '^https://raw.githubusercontent.com/([^/]+/[^/]+)/([^/]+)/','https://cdn.jsdelivr.net/gh/$1@$2/'))){
 try{Invoke-WebRequest -Uri $url -OutFile $out -TimeoutSec 10 -ErrorAction Stop;break}catch{Write-Output "$url failed"}}
} -ThrottleLimit 3
Get-ChildItem raw -Recurse -File|Measure-Object
