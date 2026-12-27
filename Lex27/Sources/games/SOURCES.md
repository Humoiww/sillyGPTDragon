# 龙窝游戏与 ACG 可选词库

下列文件在 out/ 下分组提供。输入源共 56 个文件，校验依据在 manifest.json。仅使用词语与标题，不引入游戏对白全文、音频或图片。

| 词库 | 条数 | 上游与署名 | 许可与范围 |
| --- | ---: | --- | --- |
| games | 25,040 | [极乐实验室游戏特征词](https://github.com/jilelab/acg-chinese-words/tree/ca967f7692538cad1799e105969bc033acce7d1c) 与 [Zer4tul Ke 游戏扩展词库](https://github.com/zer4tul/RIME-Extend-Dict/tree/c25819ae1e1139ae3abbc46383b8244408db861e) | 上游均 MIT |
| anime | 32,750 | 上述作者的动画特征词与动画扩展 | 上游均 MIT |
| kichiku | 987 | 极乐实验室的鬼畜、宅舞词 | MIT |
| wow | 59,806 | Zer4tul Ke 的 game_wow 词库 | MIT |
| genshin | 6,797 | [xunkong/GenshinWords](https://github.com/xunkong/GenshinWords/tree/aaac69934c0655a133e6eb97b4365ac69f5bbeb7/words) 原神词库贡献者 | GPL-3.0，原词表与转换脚本随附 |
| arknights | 13,377 | [PRTS 全体贡献者](https://prts.wiki) 及 [WantChane 转换项目](https://github.com/WantChane/fcitx5-pinyin-arknights/tree/4b9e596bccdf112135c8c3941b5bac4d53d11cc7) | [CC BY-NC-SA 4.0](https://creativecommons.org/licenses/by-nc-sa/4.0/)，非商用、署名、相同方式共享。工具代码 MIT |
| moegirl | 115,977 | [萌娘百科贡献者](https://zh.moegirl.org.cn/) 及 [Outvi V 与 mw2fcitx 贡献者](https://github.com/outloudvi/mw2fcitx/releases/tag/20261211)，基于该版 moegirl.dict.yaml 的标题词 | 站点文字遵循 CC BY-NC-SA，保留上游各版本条款，参见 [3.0](https://creativecommons.org/licenses/by-nc-sa/3.0/) 和 [4.0](https://creativecommons.org/licenses/by-nc-sa/4.0/)。本组修改部分采用 CC BY-NC-SA 4.0。仅生成器代码 MIT |

各上游 README 与 LICENSE 存于 raw/<项目名>/。游戏名、角色名与商标仍属各自权利人，本项目不代表官方。明日方舟、萌娘百科两组适用于非商业个人使用，须单独保留署名与许可。请勿把代码许可套用到所有数据上。若再分发，应保留本说明、第三方许可与相应源文件。

## 可复现转换

在本文件所在目录使用 PowerShell 7 运行 ./simplify.ps1，再运行 node convert.cjs。转换脚本会先核对原始文件的 Git 对象摘要或 GitHub Release 的 SHA-256。使用已随附的 raw 快照时不需要网络。若需重建快照，运行 ./retry.ps1，可用 manifest.json 下载固定版本。fetch.ps1 仅用于生成清单。

2026-12-27 处理步骤包括将繁体扩展词转换为简体，筛选 2 至 11 字的纯汉字词，剔除部分站务页面，对无读音词条使用项目 Lex24 的雾凇拼音字词表按最长匹配补音，过滤无读音项，按主题优先去重并设置保守权重。雾凇来源与许可见 ../../Lex24/README.md 和 ../../Lex24/LICENSE。未逐项人工核对多音字。特征词、百科标题和旧版本魔兽词中存在冷门词和语义噪音，适合做可选补充包。Minecraft 仓库的测试标题快照不是专用 Minecraft 词库，未参与输出。
