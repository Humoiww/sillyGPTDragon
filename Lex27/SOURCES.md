# 龙窝拼音 V27 数据来源

按组保留许可，不将整包视为统一授权。仅为个人非商业环境配置。明日方舟及萌娘百科含非商用、署名、相同方式共享要求。转发或另作他用前请按组核对许可和第三方权利。

- chinese-meme-dict — 作者：sky（出力）、楠（出token）— CC BY 4.0。流行简码、直球简码、B 站弹幕、抽象语录和网络黑话源自[固定版本](https://github.com/re-skylar/chinese-meme-dict/tree/e02f1eaf823000dbfa31ea0427afe920466f3626)，加上项目简码与补充词。[处理和署名](Sources/webwords/CREDITS.md)。开黑与报点补充见 comms.txt。
- 游戏、动漫、鬼畜、原神、明日方舟、魔兽与萌娘百科分别来自极乐实验室、Zer4tul Ke、xunkong、PRTS 贡献者和 WantChane、萌娘百科贡献者和 mw2fcitx 等。[版本、许可、修改和原始署名](Sources/games/SOURCES.md)。其中 MIT、GPL-3.0、CC BY-NC-SA 等各自适用于对应数据。说明中的数量为二次合并前的中间值。未选用 Minecraft 数据。
- [万象拼音 amzxyz/RIME-LMDG](https://github.com/amzxyz/RIME-LMDG/tree/20836e9d4fad502e2804e0a6b91c1072312b2bdc/dicts) 的简码、方言、地名、人物、化学、生物、医学和药品，见 [CC BY 4.0](Sources/license.wan)。简码仅保留三键起且能对齐拼音首字母的条目。
- [清华大学 THUOCL](https://github.com/thunlp/THUOCL/tree/a30ce79d895d01ab5132a5c74c29703ff7efb4cc/data) 的 IT、汽车、饮食、法律、成语及仓库主分支诗句，见 [MIT](Sources/license.thu)。
- [gaboolic 白霜拼音热词](https://github.com/gaboolic/rime-frost/blob/master/cn_dicts_cell/exthot.dict.yaml) 为离线快照，见 [GPL-3.0](Sources/license.frost)。[iDvel 雾凇拼音扩展](https://github.com/iDvel/rime-ice/tree/1b6b7d8f02889df9a7fb17e6597bcb4b3835c8f9/cn_dicts) 和基础读音见 [Lex24](../Lex24/README.md) 与 [GPL-3.0](../Lex24/LICENSE)。

在项目目录运行 `node --max-old-space-size=3500 Lex27/merge.cjs` 即可用 Sources 中的快照和中间表重建。转换包括简体整理、补音、剔除异常条目、降权与跨组去重。多音字与梗的分组未逐条人工校对。以 [groups.tsv](groups.tsv) 为最终计数，按词条和简码记录计，可能包含同词不同编码。去重后某个词可能只归属一个组。个人学习记录和基础词库独立保留。
