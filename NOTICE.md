# 阿巴龙 · 素材与第三方许可说明

## 原创程序代码与脚本

Required Notice: Copyright (c) 2026 Humoiww — sillyGPTDragon (https://github.com/Humoiww/sillyGPTDragon)

[PolyForm Noncommercial License 1.0.0](LICENSE) 仅适用于项目作者有权许可的原创程序代码和脚本。第三方代码及另有许可的内容保留各自条款。该许可不涵盖角色、美术、模型、词库、训练数据或其他数据文件。下文分别列出相关来源。

## GPT 白龙娘

- 角色形象设计及参考图作者为 [ZipZipPipe](https://space.bilibili.com/4168597)。
- 原作图集为 [《AI娘化》](https://www.pixiv.net/artworks/148186519)。作者在 [《“亿万”身家的她们》](https://www.bilibili.com/video/BV1bARXBYEZz/) 的简介中说明了图片的二次创作用途。
- 阿巴龙将该形象改编为 Windows 桌宠，涉及 3D 造型、骨骼、动作及渲染。ZipZipPipe 的署名指向角色原设，不代表作者参与了软件开发或为本项目背书。

本项目按署名、非商业方式使用这一形象。请保留作者及原作链接。视频简介中 CC BY-NC-SA 4.0 的声明明确指向鲸鱼娘，本项目不据此为 GPT 白龙娘或程序代码指定该协议。作者允许二创的说明没有明确列出独立模型素材包或应用商店发行的授权范围。计划以这些方式分发时，请先向相关权利人确认。

| 涉及的角色素材 | 位置 |
| --- | --- |
| 可编辑角色工程及预览 | `Blender/V08`、`Blender/V14`、`Blender/V15`、`Blender/V16` |
| 运行时角色模型、绑定数据及预览 | `Rig16` |
| 旧版动作帧 | `White08`、`White15`、`White15R` |

## 龙窝拼音与安装组件

以下路径以仓库根目录为准。Full 安装后，可在 `Pet` 目录下按相同路径查看随附说明。构建脚本和原始数据见 [sillyGPTDragon 源码仓库](https://github.com/Humoiww/sillyGPTDragon)。

| 组件 | 署名、来源和许可 |
| --- | --- |
| 雾凇拼音基础词库及索引 | [iDvel / 雾凇拼音](https://github.com/iDvel/rime-ice/tree/1b6b7d8f02889df9a7fb17e6597bcb4b3835c8f9/cn_dicts) · [说明](Lex24/README.md) · [GPL-3.0](Lex24/LICENSE) |
| 扩展词库与简码 | [分组来源](Lex27/SOURCES.md) · [网络用语署名](Lex27/Sources/webwords/CREDITS.md) · [游戏与百科词条](Lex27/Sources/games/SOURCES.md) · [补充读音](Lex28/SOURCES.md) |
| 本地训练模型 `Rime25/aba33.dat` | [训练方法与来源](Training33/SOURCES.md) · UD Chinese GSDSimp [CC BY-SA 4.0](Training33/ud-license.txt) · 结巴词典 [MIT](Training33/jieba-license.txt) · Lex27 基础词库 |
| 模糊音索引 `Rime25/aba34.dat` | 由仓库中的 `Rime25/fuzzy34.cjs` 从 `Lex27/core.tsv` 生成，沿用[基础词库来源说明](Lex27/SOURCES.md) |
| 八股文语法模型 | [lotem / rime-octagram-data 来源与校验](Rime25/octagram-source.md) · [LGPL-3.0](Rime25/octagram-LICENSE) |
| Full 随附的小狼毫安装器 | [Rime / Weasel 0.18.0 发布页](https://github.com/rime/weasel/releases/tag/0.18.0) · [对应源码与依赖许可](https://github.com/rime/weasel/tree/0.18.0) |

各项许可分别适用于对应内容。明日方舟、萌娘百科等词库含非商业和相同方式共享条款。Full 安装包用于个人迁移，随附说明不构成对整包的统一再授权。再次分发前，请逐项核对署名、修改说明、许可文本和对应源文件要求。
