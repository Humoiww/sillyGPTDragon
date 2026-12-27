# Return to Microsoft Pinyin and Windows' standard Ctrl+Shift layout cycling.
$ErrorActionPreference='Stop'
$tip='0804:{81D4E9C9-1D3B-41BC-9E6C-4B40BF79E35E}{FA550B04-5AD7-411F-A5AC-CA038EC515D7}'
if(!((Get-WinUserLanguageList).InputMethodTips -contains $tip)){throw "Microsoft Pinyin is not enabled."}
Set-WinDefaultInputMethodOverride -InputTip $tip
$k='HKCU:\Keyboard Layout\Toggle'
if(!(Test-Path $k)){New-Item -Path $k|Out-Null}
New-ItemProperty -Path $k -Name 'Layout Hotkey' -Value '2' -PropertyType String -Force | Out-Null
Add-Type -TypeDefinition 'using System.Runtime.InteropServices;public class RestoreLayout25{[DllImport("user32.dll")]public static extern bool SystemParametersInfo(int action,int param,int v,int send);}'
[RestoreLayout25]::SystemParametersInfo(91,0,0,0)
Get-WinDefaultInputMethodOverride
