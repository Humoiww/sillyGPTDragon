# chinese-meme-dict · 中文网络梗词库

一个开放的**中文网络梗 / 流行语 / 群聊黑话**词库。**免费使用，只需署名。**

- **数据条数**：**10808 条**
- **许可证**：[**CC BY 4.0**](LICENSE) — 免费商用、可修改、可分发，**唯一要求是署名**
- **署名**：sky（出力）、楠（出token）— 详见 [ATTRIBUTION.md](ATTRIBUTION.md)
- **格式**：单一 JSON 文件，UTF-8，无外部依赖
- **扩展**：欢迎 PR 扩充，见 [CONTRIBUTING.md](CONTRIBUTING.md)

> **复用请保留这段：**
> ```
> chinese-meme-dict — 作者：sky（出力）、楠（出token）— CC BY 4.0
> https://github.com/re-skylar/chinese-meme-dict
> ```

## 为什么有这个库

中文互联网的梗词典要么散落在各网站、要么带版权限制、要么早已失效。
这个库的目标是提供一个**干净、结构化、可自由分发**的版本，让任何聊天机器人、
NLP 项目、输入法、浏览器插件都能直接拿去用。

## 数据格式

`data/memes.json`：

```json
{
  "schema": 1,
  "license": "CC-BY-4.0",
  "attribution": {
    "authors": [
      { "name": "sky", "role": "出品/出力" },
      { "name": "楠",  "role": "Token赞助" }
    ],
    "source": "https://github.com/re-skylar/chinese-meme-dict",
    "required_notice": "chinese-meme-dict — 作者：sky（出力）、楠（出token）— CC BY 4.0"
  },
  "count": 10808,
  "entries": [
    {
      "t": "蚌埠住了",
      "m": "蚌埠谐音绷不住了，意思是情绪被戳中，想笑到憋不住或者难过到快撑不住。",
      "o": "不详",
      "d": "2021",
      "tag": ["谐音梗", "情绪"]
    }
  ]
}
```

| 字段 | 类型 | 说明 |
|---|---|---|
| `t` | string | 词条本身 |
| `m` | string | 释义（口语化，12-60 个汉字） |
| `o` | string | 出处 / 来源，不确定时为 `"不详"` |
| `d` | string | 大致流行年份（4 位），不确定时为 `""` |
| `tag` | string[] | 标签，1-4 个 |

程序读取 `attribution.required_notice` 即可自动输出合规署名。

## 覆盖范围

114 个主题，包括但不限于：

| 类别 | 内容 |
|---|---|
| **时代年轮** | 2000 年 BBS / 猫扑天涯 / 微博时代 / 各年度热词，一直到 2026 |
| **AI 圈** | DeepSeek、梁文峰、深度求索、GPT、Claude、Gemini、Qwen、GLM、Kimi、文心一言、豆包、混元、英伟达、算力 |
| **职场生活** | 打工人、内卷、裁员、摸鱼、消费降级、租房、考公考研、相亲、装修、养娃 |
| **情绪社交** | emo、破防、社恐社牛、MBTI、搭子、舔狗、婚恋 |
| **网络表达** | 拼音缩写、谐音梗、数字梗、句式梗、弹幕梗、表情包梗、颜文字 |
| **影视动漫游戏** | 甄嬛传、让子弹飞、狂飙、三体、咒术、原神、LOL、王者荣耀、国漫、独立游戏 |
| **地域文化** | 东北话、川渝话、粤语、各地方言、美食、宠物、星座玄学、历史 |

## 使用方式

**推荐 jsDelivr（国内更稳）：**

```bash
curl -L https://cdn.jsdelivr.net/gh/re-skylar/chinese-meme-dict@main/data/memes.json
```

备用（需能访问 GitHub）：

```bash
curl -L https://raw.githubusercontent.com/re-skylar/chinese-meme-dict/main/data/memes.json
```

### Python

```python
import json, urllib.request

URL = "https://cdn.jsdelivr.net/gh/re-skylar/chinese-meme-dict@main/data/memes.json"
data = json.loads(urllib.request.urlopen(URL, timeout=15).read())

# 打印必须保留的署名
print(data["attribution"]["required_notice"])

# 建索引
index = {e["t"].lower(): e for e in data["entries"]}
print(index["蚌埠住了"]["m"])
```

### 注意事项

- 文件约 **2.3 MB**（gzip 后 0.92 MB），建议下载后本地缓存，不要每次请求都拉
- 若做精确匹配，用 `dict`；做子串/模糊匹配，建议导入 SQLite 或建倒排索引
- 梗的语义会随时间漂移，建议定期更新

## 贡献

**欢迎 PR 扩充词库**，不需要提前打招呼。

1. Fork
2. 在 `data/raw/` 新建主题文件（或追加到已有文件）
3. 跑 `python scripts/merge.py` 重新合并（自动校验 + 去重）
4. 提 PR

字段规范、内容红线、释义风格示例都在 **[CONTRIBUTING.md](CONTRIBUTING.md)**。

## 数据来源与版权

**全部释义由 AI 原创撰写**，用口语化方式重新组织表达，
**不转载、不摘抄**任何百科或网站原文。词条本身是公共领域的语言事实。

释义文本是本库的版权客体，以 **CC BY 4.0** 授权。

> 若你发现某条释义与你所知不符，欢迎提 Issue 或 PR 修正——梗的语义会漂移，库需要持续校正。

## 目录结构

```
data/
  memes.json        # 成品（给使用者，2.3MB）
  memes.json.gz     # gzip 版（0.92MB）
  raw/              # 147 个分主题原始批次（给贡献者）
scripts/
  merge.py          # 校验 + 去重 + 合并
ATTRIBUTION.md      # 署名要求与复用方式
CONTRIBUTING.md     # 贡献指南
LICENSE             # CC BY 4.0 全文
```

## 致谢

「双路对照」判断圈内黑话的思路参考了 [MaiBot](https://github.com/Mai-with-u/MaiBot)（GPL-3.0）。
本仓库的词条内容为独立原创，与上游无代码或文本复用关系。

## 许可证

[CC BY 4.0](LICENSE) — 自由使用，**保留署名即可**。