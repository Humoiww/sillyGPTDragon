# 龙窝网络词库来源与处理

chinese-meme-dict — 作者：sky（出力）、楠（出token）— CC BY 4.0

- [中文网络梗词库](https://github.com/re-skylar/chinese-meme-dict) 的[固定版本](https://github.com/re-skylar/chinese-meme-dict/tree/e02f1eaf823000dbfa31ea0427afe920466f3626)共 10,808 条。原始文件及署名要求在 raw/chinese-meme-dict。许可见 [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/)。
- 本次按原标签、出处、释义与词形分组，仅保留适合拼音输入的汉字短语。已去掉不适合输入法的模板、标点以及一部分常见词和噪声，对高频弹幕表达、口头禅与简码作了人工补充，按使用场景赋权，不转发原释义。部分词含粗口，用词会有社区差异。
- 注音参考项目 Lex24 内的[雾凇拼音](https://github.com/iDvel/rime-ice/tree/1b6b7d8f02889df9a7fb17e6597bcb4b3835c8f9/cn_dicts) 字表和基础词库，许可在 Lex24/LICENSE。采用按词频和切分代价动态规划，再人工校正常见多音字。未能对每一条音义和分组逐一审校。
- 网络黑话 5,644，B 站与弹幕 273，抽象与语录 1,419。共 7,336 条全拼词条，其中 7,167 来自所选语料，169 优先采用人工整理表。另有 110 条流行简码。计数为合并到桌宠其他词库并去重前。
- 在 QA27/webwords 执行 `node extract.cjs`，用本地快照和 ../../Lex24 重新生成。脚本会先比对四份原始文件的 Git blob ID。再执行 `node refine.cjs` 验证字段、读音个数和去重结果。无网络、无额外包依赖。
- 另查阅 AstrBot RAG 与 Rime Selected，前者 MIT 不涵盖正文语料，后者网络热词标明取自搜狗。未把这两份语料用于生成。
