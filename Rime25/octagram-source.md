# 龙窝拼音 · 简体八股文语法模型

本项目采用 [lotem/rime-octagram-data 简体分支](https://github.com/lotem/rime-octagram-data/tree/f8ce3b534733e489a8470a7c2adf5a154e8ea069) 的原始 zh-hans-t-essay-bgw.gram 文件。上游通过公开互联网语料自动生成搭配数据，可能有错误。与简体字词典配套，在 Rime 的 script_translator 阶段参与候选路径打分。

- 上游许可见 [GNU LGPL 第 3 版](https://github.com/lotem/rime-octagram-data/blob/f8ce3b534733e489a8470a7c2adf5a154e8ea069/LICENSE)。项目包中的 Lex24/LICENSE 为 GNU GPL 第 3 版全文。
- 原文件长度 40,925,228 字节。Git blob f7cca6501ebf1f01c8314d2a762a0138319926d3。SHA-256 D3CB2438C1FDCD6A855DD6CA8F5C1060A29273C6B64C2C2C69AF67CD71B6AA7E。
- [上游词组搭配配置](https://github.com/lotem/rime-octagram-data/blob/master/grammar.yaml) 采用 hans 组。模型须放在小狼毫 Rime 用户目录，文件名与 grammar/language 指定的名称一致并保留 .gram 后缀。
- [librime 的前文获取](https://github.com/rime/librime/blob/master/src/rime/gear/script_translator.cc#L307-L311) 在启用 contextual_suggestions 时读取同串前文或最近一次提交记录，不能据此宣称它能识别整个文档或真实语义。

与 [万象模型 LTS](https://github.com/amzxyz/RIME-LMDG/releases/tag/LTS) 的发布数据作了体积及配置比较。万象简体 .gram 在检查时为 383,997,996 字节，推荐参数与万象词库配合。未运行万象与八股文的准确率对比测试。
