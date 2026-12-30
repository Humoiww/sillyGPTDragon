# 阿巴龙 · sillyGPTDragon

Windows 桌宠和龙窝拼音的 V36 Full 开发工程。包含实时 3D 龙娘、可互动的龙床、窗口动作、Codex 对话与自主行为、四川模糊音和本地语境选词。

## 代码许可

欢迎 Fork 阿巴龙，自己改着玩，也欢迎把改版分享给大家。项目作者有权许可的原创程序代码和脚本采用 [PolyForm Noncommercial 1.0.0](LICENSE)（`PolyForm-Noncommercial-1.0.0`）。

- **可以做什么**　出于非商业目的使用、修改、制作衍生作品，分享源码或编译版。无需公开自己的修改源码。
- **分享时带上什么**　请随代码或程序附上许可证全文或[官方条款链接](https://polyformproject.org/licenses/noncommercial/1.0.0)，并保留 [NOTICE.md](NOTICE.md) 中以 `Required Notice:` 开头的署名行。
- **商业用途**　将代码做成付费产品、广告变现或用于商业服务等，通常需要另行取得授权。许可证对教育机构、公共研究机构等列明的组织有专门许可，详见原文。
- **适用范围**　角色形象、模型、图像、词库、训练数据、模型数据、第三方组件及另有许可的内容均不在上述代码许可范围内。分享含这些内容的版本时，请逐项核对[素材与第三方许可说明](NOTICE.md)。

## 角色署名

阿巴龙的形象参考了 **[ZipZipPipe](https://space.bilibili.com/4168597)** 创作的 GPT 白龙娘。原作见 [Pixiv《AI娘化》](https://www.pixiv.net/artworks/148186519)，二创说明见 [B 站《“亿万”身家的她们》](https://www.bilibili.com/video/BV1bARXBYEZz/) 的视频简介。

本项目是非官方、非商业的桌宠二创。使用相关形象请保留作者署名和出处，不得商用。角色模型、动作图及第三方数据的来源与使用范围见[素材与第三方许可说明](NOTICE.md)。

## 从源码启动

在 Windows 10/11 x64、.NET Framework 4.8 和 Windows PowerShell 5.1 下，建议克隆到较短的可写路径。编译桌宠不需要 Node.js、Blender 或 Visual Studio。

```powershell
git clone https://github.com/Humoiww/sillyGPTDragon.git
Set-Location sillyGPTDragon
.\build.ps1
Start-Process .\Dragon.exe -ArgumentList '--test' -Wait
Get-Content .\smoke.log
```

自检在隔离目录测试开机启动快捷方式并自动退出。要正常运行，先从托盘退出已有实例，再启动 `.\Dragon.exe`。右键通知区域里的龙头像可以隐藏、暂停、退出和设置登录自启动。

**首次运行注意**　开发版直接运行会使用代码默认值，可能移动窗口、发起联网候选请求，并在已配置 Codex 时处理当前窗口截图。若要沿用安装包的安静初始设置，在首次启动前执行下面的命令。不要覆盖已有设置。

```powershell
foreach ($file in 'aba-settings.json','Lex24.off') {
    if (!(Test-Path $file)) { Copy-Item "Installer\Template\Pet\$file" . }
}
```

## 构建 Full 安装器

运行 `.\Build-Full.ps1`。首次会下载并校验官方 [小狼毫 0.18.0](https://github.com/rime/weasel/releases/tag/0.18.0) 安装器。也可以传入已下载的文件离线构建。

```powershell
.\Build-Full.ps1 -WeaselInstaller 'D:\Downloads\weasel-0.18.0.0-installer.exe'
```

产物在 `Build\时间戳\Aba-Full.exe`。安装器先请求确认，部署输入法前还会单独确认并备份同名配置。龙窝拼音依赖小狼毫的默认用户目录。Codex 功能需要本机自行配置和登录。

## 开发入口

| 要改的部分 | 文件 |
| --- | --- |
| 托盘、主循环与启动 | [Dragon.cs](Dragon.cs) |
| 3D 运动与渲染 | [Motion16.cs](Motion16.cs)、[Dynamics16.cs](Dynamics16.cs)、[Render16.cs](Render16.cs) |
| 可编辑模型 | [角色](Blender/V16)、[龙床](Blender/V23) |
| 拼音与训练 | [Rime25](Rime25)、[实测记录](IME-Review.md)、[训练来源](Training33/SOURCES.md) |
| 安装器 | [Installer](Installer)、[打包脚本](Build-Full.ps1) |

继续开发请看[工程接手说明](开发从这里开始.md)和[历史版本说明](HISTORY.md)。历史文档中的本机路径、归档包及旧版测试文件不属于当前仓库的运行依赖。

## 数据与许可

仓库不包含个人学习数据库、聊天、运行日志、登录凭据、屏幕截图及原始人物参考图。请勿提交自己的运行数据。第三方素材与数据按各自条款使用，部分词库包含非商用及相同方式共享要求。详见 [Lex24](Lex24/README.md)、[Lex27](Lex27/SOURCES.md)、[Lex28](Lex28/SOURCES.md)、[语言模型](Rime25/octagram-source.md)。另见[本地训练资料](Training33/SOURCES.md)和[小狼毫 0.18.0 上游说明](https://github.com/rime/weasel/tree/0.18.0)。仓库公开不代表全部内容采用统一许可。
