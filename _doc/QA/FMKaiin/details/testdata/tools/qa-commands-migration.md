# 足した命令をまとめたことによる、シナリオの直し

2026-12-29 の記録。別々に足していた命令を [QaCommands.cs](QaCommands.cs) にまとめたとき、名前が変わった命令を使っていたシナリオの一覧。差し替えが済んだら、`convert-scenarios.js` と一緒に消してよい。

直すときは `node convert-scenarios.js ../scenarios --write` を流す。`--write` を付けなければ、下の一覧を表示するだけで、何も書き換えない。

## 命令の名前

| 前 | 後 |
|---|---|
| `vk <キー>` | `vkey <キー>` |
| `post <キー> <回数>` | `vkey <キー> [回数]`（間隔は 300 ミリ秒になる） |
| `postgap <キー> <回数> <間隔>` | `vkey <キー> <回数> <間隔>` |
| `key-twice`・`vkey-twice` | `vkey <キー> 2 <間隔>`（残したシナリオでは使っていない。手で直す） |
| `typeadd` / `pasteadd` | `type-add` / `paste-add` |
| `taborder` | `tab-order` |
| `top` | `show-top` |
| `show-mem` | `res` |

## シナリオ

「先頭の説明」は、足した命令の説明の場所を `qa-commands.md` に変えるだけのもの。かっこの中は、直す行の数。

- F004-1/F004-1-badcode.txt: 先頭の説明（1）、post → vkey（1）
- F004-1/F004-1-baddate.txt: 先頭の説明（1）、post → vkey（1）
- F004-1/F004-1-bank.txt: 先頭の説明（1）、vk → vkey（3）
- F004-1/F004-1-blankname.txt: 先頭の説明（1）
- F004-1/F004-1-cancel-errlog.txt: 先頭の説明（1）
- F004-1/F004-1-double-key.txt: 先頭の説明（1）、postgap → vkey（2）
- F004-1/F004-1-ishikai-blank.txt: 先頭の説明（1）、vk → vkey（3）
- F004-1/F004-1-ishikai-mismatch.txt: 先頭の説明（1）、vk → vkey（3）
- F004-1/F004-1-limits.txt: 先頭の説明（1）、taborder → tab-order（3）
- F004-1/F004-1-load.txt: 先頭の説明（1）、post → vkey（2）
- F004-1/F004-1-required.txt: 先頭の説明（1）、vk → vkey（18）
- F004-1/F004-1-roundtrip.txt: 先頭の説明（1）、vk → vkey（2）、pasteadd → paste-add（1）
- F004-1/F004-1-ym.txt: 先頭の説明（1）
- F004-1/F004-1-zero.txt: 先頭の説明（1）
- F006/F006-T01.txt: 先頭の説明（1）
- F020/F020-T01.txt: 先頭の説明（1）
- F022/F022-ym.txt: 先頭の説明（1）
- F027/F027-A.txt: 先頭の説明（1）
- F027/F027-T01.txt: 先頭の説明（1）
- F027/F027-T02.txt: 先頭の説明（1）
- F027/F027-ym-leave.txt: 先頭の説明（1）
- F027/F027-ym-seireki.txt: 先頭の説明（1）
- F027/F027-ym-wareki.txt: 先頭の説明（1）
- F032/F032-ym.txt: 先頭の説明（1）
- F033/F033-ym.txt: 先頭の説明（1）
- F034/F034-ym.txt: 先頭の説明（1）
- F042/F042-T01.txt: 先頭の説明（1）
- F048/F048-A.txt: 先頭の説明（1）
- F048/F048-B.txt: 先頭の説明（1）
- F048/F048-T01.txt: 先頭の説明（1）
- F048/F048-T02.txt: 先頭の説明（1）
- R014/R014-boundary.txt: 先頭の説明（1）
- R014/R014-demo.txt: 先頭の説明（1）
- R014/R014-koza1.txt: 先頭の説明（1）
- R014/R014-koza2.txt: 先頭の説明（1）
- R014/R014-koza3.txt: 先頭の説明（1）
- R014/R014-load.txt: 先頭の説明（2）、show-mem → res（15）
