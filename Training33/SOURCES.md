# 龙窝拼音 V33 本地训练资料

在项目根目录运行 `node --max-old-space-size=3072 Rime25/train33.cjs` 生成 Rime25/aba33.dat。使用 Node.js 内置模块，在本地离线构建。无需把本目录复制进输入法。

* train.conllu 来自 [Universal Dependencies Chinese GSDSimp r2.15](https://github.com/UniversalDependencies/UD_Chinese-GSDSimp/tree/r2.15) 的 zh_gsdsimp-ud-train.conllu。作者与沿革见[树库说明](https://universaldependencies.org/treebanks/zh_gsdsimp/index.html)，许可 [CC BY-SA 4.0](ud-license.txt)。采用训练集句子中的词序抽取相邻搭配。没有把开发集或测试集并入。
* jieba.txt 为 [Sun Junyi 等维护的结巴 v0.42.1 词典](https://github.com/fxsjy/jieba/blob/v0.42.1/jieba/dict.txt)，保留 [MIT 许可](jieba-license.txt)。使用词性首字母估计相邻词性概率。
* 原有 Lex27/core.tsv 提供词频、读音及可拆分词条，来源和许可见 Lex27。Rime25/dialogue33.txt 是项目手工补充的分词例句。训练脚本将这些统计与上下文证据合并，存储胜出词、分差、证据类别及读音索引。无应用名称特征，无个人输入日志。
* Rime 原生语法模型独立加载，来源与校验见 [octagram-source.md](../Rime25/octagram-source.md)。各文件保留原有许可。此包供本地实验使用，未对混合数据作统一再授权。
