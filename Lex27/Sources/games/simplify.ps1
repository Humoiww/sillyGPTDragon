Set-Location $PSScriptRoot
New-Item -ItemType Directory -Force -Path simplified | Out-Null
Get-ChildItem raw/RIME-Extend-Dict/*.yaml | ForEach-Object {
  [Microsoft.VisualBasic.Strings]::StrConv([IO.File]::ReadAllText($_.FullName),[Microsoft.VisualBasic.VbStrConv]::SimplifiedChinese,2052) | Set-Content -Encoding utf8 "simplified/$($_.Name)"
}
