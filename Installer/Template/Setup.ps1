param([ValidateSet('Install','Restore','Check','Trial')][string]$Mode='Install')
$ErrorActionPreference='Stop'
Set-Location -LiteralPath $PSScriptRoot
$src=Join-Path $PSScriptRoot 'Pet\Rime25'
$dst=Join-Path $env:APPDATA Rime
$vault=Join-Path $env:LOCALAPPDATA AbaDragonV34
$tool=Join-Path $env:ProgramFiles 'Rime\weasel-0.18.0\WeaselDeployer.exe'
$files=@(Get-ChildItem -LiteralPath $src -File | Where-Object {$_.Name -like 'aba*' -or $_.Name -in 'default.custom.yaml','weasel.custom.yaml','zh-hans-t-essay-bgw.gram'}|ForEach-Object Name)
$files+=@(Get-ChildItem "$src\lua" -File -Filter 'aba*.lua'|ForEach-Object {'lua\'+$_.Name})
$installer=Join-Path $PSScriptRoot 'weasel-0.18.0.0-installer.exe'
function Verify-Payload {
 if((Get-FileHash -LiteralPath $installer).Hash -ne 'F2EEBDC008DF4516A3392FB581885974A1AF4A66AEF8609BBDC9F7910B9943A8'){throw '小狼毫安装包校验失败'}
 $items=Get-Content -LiteralPath "$PSScriptRoot\hashes.json" -Raw -Encoding UTF8|ConvertFrom-Json
 foreach($entry in $items){
  if((Get-FileHash -LiteralPath (Join-Path $PSScriptRoot $entry.file)).Hash -ne $entry.sha){throw ('文件校验不符 '+$entry.file)}
 }
 $expected=(Get-FileHash "$src\aba_pinyin.dict.yaml").Hash+' '+(Get-FileHash "$src\aba_shortcuts.txt").Hash
 if($expected -ne (Get-Content "$src\aba_lex27.hash" -Raw).Trim()){throw '词库版本不匹配'}
 Write-Host "已校验 $($items.Count) 个程序、模型、配置及素材文件。" -ForegroundColor Green
}
function Deploy-Rime {
 if($Mode -eq 'Trial'){return}
 $p=Start-Process -FilePath $tool -ArgumentList '/deploy' -PassThru -Wait -WindowStyle Hidden
 if($p.ExitCode -ne 0){throw "部署失败，返回值 $($p.ExitCode)"}
}
function Copy-Config($backup){
 foreach($rel in $files){
  $path=Join-Path $dst $rel
  if(Test-Path -LiteralPath $path){
   if(!(Test-Path -LiteralPath $path -PathType Leaf)){throw "路径冲突 $path"}
   Copy-Item -LiteralPath $path -Destination (Join-Path $backup $rel)
  }
 }
 if($Mode -eq 'Install'){
  Set-Content "$backup\ready" $id
  Set-Content $marker $id
 }
 foreach($rel in $files){
  $path=Join-Path $dst $rel
  Copy-Item -LiteralPath (Join-Path $src $rel) -Destination $path -Force
  (Get-Item -LiteralPath $path).LastWriteTime=Get-Date
 }
}
function Restore-Config($backup){
 $save=Join-Path $backup ('after-'+[guid]::NewGuid().ToString('N'))
 New-Item -ItemType Directory -Path "$save\lua" -Force|Out-Null
 foreach($rel in $files){
  $path=Join-Path $dst $rel
  if(Test-Path -LiteralPath $path){Move-Item -LiteralPath $path -Destination (Join-Path $save $rel)}
  $orig=Join-Path $backup $rel
  if(Test-Path -LiteralPath $orig){
   Copy-Item -LiteralPath $orig -Destination $path
   (Get-Item -LiteralPath $path).LastWriteTime=Get-Date
  }
 }
 Deploy-Rime
 Write-Host "已还原原配置。更改后的文件保存在 $save"
}
if($Mode -ne 'Restore'){Verify-Payload}
if($Mode -eq 'Check'){return}
if($Mode -eq 'Trial'){
 $vault=Join-Path $PSScriptRoot ('Trial-'+[guid]::NewGuid().ToString('N'))
 $dst=Join-Path $vault Rime
 New-Item -ItemType Directory -Path "$dst\lua","$vault\old\lua","$dst\aba_pinyin.userdb" -Force|Out-Null
 Set-Content "$dst\default.custom.yaml" 'original'
 Set-Content "$dst\aba_pinyin.userdb\sample" 'untouched'
 Copy-Config "$vault\old"
 foreach($rel in $files){if((Get-FileHash "$src\$rel").Hash -ne (Get-FileHash "$dst\$rel").Hash){throw "Trial failed $rel"}}
 Restore-Config "$vault\old"
 if((Get-Content "$dst\default.custom.yaml") -ne 'original' -or (Get-Content "$dst\aba_pinyin.userdb\sample") -ne 'untouched' -or (Test-Path "$dst\aba34.dat")){throw 'Trial failed'}
 Write-Host "Trial OK $($files.Count)";return
}
if(![Environment]::Is64BitProcess){throw '请在 64 位 Windows 中通过随包 CMD 启动。'}
function Check-Location {
 $p=Get-ItemProperty -LiteralPath 'HKCU:\Software\Rime\Weasel' -ErrorAction SilentlyContinue
 if($p.RimeUserDir -and ([Environment]::ExpandEnvironmentVariables($p.RimeUserDir)).TrimEnd('\') -ne $dst){throw '检测到自定义 Rime 目录。此版本龙窝要求使用默认用户目录，未写入。'}
}
Check-Location
if(!(Test-Path -LiteralPath $tool)){
 if($Mode -eq 'Restore'){throw '未找到小狼毫 0.18.0，原始备份保留在本机。'}
 if((Get-ChildItem "$env:ProgramFiles\Rime\*\WeaselDeployer.exe" -ErrorAction SilentlyContinue) -or (Get-Process WeaselServer -ErrorAction SilentlyContinue)){throw '检测到其他版本或非标准安装路径。为避免降级，已停止。'}
 Write-Host '将打开官方小狼毫安装程序。选择简体中文，保留默认安装和用户目录。'
 if((Read-Host '输入 Y 继续，其他键退出') -ne 'Y'){return}
 $p=Start-Process -FilePath $installer -PassThru
 $p.WaitForExit()
 if(!(Test-Path -LiteralPath $tool)){throw '未检测到小狼毫。请完成官方安装后再次运行。'}
 Check-Location
}
$marker=Join-Path $vault 'active.txt'
if($Mode -eq 'Restore'){
 if(!(Test-Path $marker)){throw '未找到本工具的待还原备份。'}
 $id=(Get-Content $marker -Raw).Trim()
 if($id -notmatch '^[0-9a-f]{32}$'){throw '备份编号异常'}
 $backup=Join-Path $vault $id
 if(!(Test-Path "$backup\ready")){throw '备份不完整'}
 if((Read-Host '将保存当前龙窝配置并还原安装前配置，不卸载小狼毫。输入 Y 确认') -ne 'Y'){return}
 Restore-Config $backup
 Move-Item -LiteralPath $marker -Destination "$backup\restored.txt"
 return
}
if(Test-Path $marker){Write-Host '已经安装过，请使用 Win + 空格切到小狼毫。若要重新安装，先运行 3-Restore.cmd。';return}
Write-Host "目标目录 $dst"
Write-Host '会备份并替换小狼毫方案列表和外观配置，以及同名龙窝文件。原方案暂时不在菜单中显示。'
Write-Host '不会替换个人学习库，不改 Windows 默认输入法或热键。请先结束正在输入的拼音。'
if((Read-Host '输入 Y 安装龙窝拼音，其他键退出') -ne 'Y'){return}
$id=[guid]::NewGuid().ToString('N')
$backup=Join-Path $vault $id
New-Item -ItemType Directory -Path "$backup\lua","$dst\lua" -Force|Out-Null
Write-Host "配置备份 $backup"
try{
 Copy-Config $backup
 Deploy-Rime
 foreach($name in 'aba_pinyin.table.bin','aba_pinyin.prism.bin','aba_pinyin.schema.yaml'){
  if(!(Test-Path -LiteralPath "$dst\build\$name")){throw "缺少部署产物 $name"}
 }
 if(!(Select-String -LiteralPath "$dst\build\default.yaml" -SimpleMatch 'aba_pinyin' -Quiet)){throw '龙窝方案未载入'}
}catch{
 if(!(Test-Path $marker)){throw}
 Write-Warning $_.Exception.Message
 Restore-Config $backup
 Move-Item -LiteralPath $marker -Destination "$backup\restored.txt"
 throw '部署未通过，已恢复原配置。'
}
Write-Host '好了！按 Win + 空格切到小狼毫。桌宠可单独运行 2-Dragon.cmd。' -ForegroundColor Green
