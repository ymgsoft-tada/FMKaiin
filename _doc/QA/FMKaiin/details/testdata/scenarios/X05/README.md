# X05 途中の失敗 — 流し方

保存・引落データ作成・取込・データ保存・データ復旧・PDF 保存の途中で、鍵・書き込み不可・停止を起こす。結果の読み方は [X05.md](../../../runs/2026-12-29/cross/X05.md)。仕掛けを使ってよい範囲は [D-15](../../../decisions.md)（検査用の写しの DB と、自分が起こしたプロセスだけ）。

## 準備

1. 検査する版の `Test/qa-run-ui.sh` に、[tool/X05-run-ui.patch](tool/X05-run-ui.patch) の `QA_REUSE` の所を足して、`Test/qa-run-ui-x05.sh` を作る
   - `QA_REUSE=<作業フォルダーの名前>`: 複製も DB の用意もせず、前のシナリオの作業フォルダーのまま流す（止めた後の起動を見るため）。結果は `result-<シナリオ>`、記録は `driver-<シナリオ>.log`
   - 同じ差分の `QA_COMMANDS`（ドライバーに入れる `QaCommands.cs` を替える）は、もう要らない。止める命令（`kill-…`）と仕掛けの命令（`lock`・`attr`・`deny` など）は、道具の本体の [tools/QaCommands.cs](../../tools/QaCommands.cs) にある（説明は [qa-commands.md](../../tools/qa-commands.md)）
2. [F020/QaJet.cs](../F020/QaJet.cs) を csc でビルドして `QaJet.exe` を作る（鍵をかける道具。`lock` のほかに `dump` を使う）
3. [tool/x.sh](tool/x.sh) の先頭に書いた環境変数を入れて、`. tool/x.sh` で読み込む。パスワードは `AppConst.cs` から読むので、どのファイルにも書かない

シナリオの中のファイルの場所（G12 の CSV、`files/mark.dbz`・`files/load.dbz`）は、目印（`<データのフォルダー>`・`<files>`）で書いてある。鍵の要らないシナリオは [fix-ws.js](../../tools/fix-ws.js) の `run` で流せて、用意も道具が行う。鍵の要るもの（`lockrun`）と `QA_REUSE` で続けるものは、下の関数で流す。目印は手で置き換える。

## x.sh の関数

| 関数 | すること |
|---|---|
| `run <シナリオ>` | 枝番 `L` の作業フォルダーで流す |
| `lockrun <シナリオ> <SQL> [秒]` | シナリオの `put result\lockon.png on` で `QaJet lock` が `<SQL>` の行に鍵をかけ、`put result\lockoff.png off` で外す |
| `srun <シナリオ> [SQL]` | 起動で止まったとき（150 秒たっても命令が 1 つも進まない）は、その作業フォルダーの UiDriver.exe だけを止めて、3 回までやり直す。SQL があれば `lockrun` |
| `keep <シナリオ> <回> [もとの DB]` | driver.log と画像を `keep` へ写す。もとの DB を渡すと、全部の表・全部の列を比べる（`dumpall.ps1` と `diffall.py`） |
| `hdump <DB> <出力>` | 引落データの表だけを書き出す（負荷用の DB は全部の表だと重い） |

## シナリオ

期待値は正しい動きを書いてある（関係する台帳の番号は、先頭の `#qa`。要確認でいまの動きを期待にしたものは `#spec-open`）。止めるだけのもの（`#look`）は、続きのシナリオで確かめる。止めた後に `QA_REUSE` で続けるものは「続き」の列に書いた。

| シナリオ | 仕掛け | 流し方 | 続き |
|---|---|---|---|
| X05-kedit-a | 会員の表に鍵 | `srun X05-kedit-a "UPDATE t_kaiin SET LastUpdate = LastUpdate"` | |
| X05-kedit-b | 参加医会の表に鍵 | `srun X05-kedit-b "UPDATE t_kaiin_kaihi SET LastUpdate = LastUpdate"` | |
| X05-kadd | 参加医会の表に鍵（追加は断られない。OK） | `srun X05-kadd "UPDATE t_kaiin_kaihi SET LastUpdate = LastUpdate"` | |
| X05-kadd2 | 参加医会の表に CHECK 制約（シナリオの中の `sql`） | `srun X05-kadd2` | X05-kadd2-after |
| X05-kdel | 参加医会の表に鍵 | `srun X05-kdel "UPDATE t_kaiin_kaihi SET LastUpdate = LastUpdate"` | X05-kdel-after |
| X05-chosei | 調整の表に鍵 | `srun X05-chosei "UPDATE t_kaiin_chosei SET LastUpdate = LastUpdate"` | |
| X05-kaihi・X05-kaihi2 | 会費の表に鍵 | `srun X05-kaihi2 "UPDATE t_kaihi SET LastUpdate = LastUpdate"` | |
| X05-kikan | 標榜科目の表に鍵 | `srun X05-kikan "UPDATE t_iryokikan_shinryoka SET LastUpdate = LastUpdate"` | |
| X05-kyu | 参加医会の表に CHECK 制約 | `srun X05-kyu` | X05-kyu-after（制約を外して、もう一度移行する） |
| X05-kyu-clear | 参加医会の表に CHECK 制約（シナリオの中の `sql`）。「移行前に会員データをクリアする」を付けて移行する。CSV の場所は `<データのフォルダー>` で書いてある（先頭の説明） | `srun X05-kyu-clear` | |
| X05-mkdbz・X05-mkdbz-load | なし（復旧に使う `mark.dbz`・`load.dbz` を作る） | `srun X05-mkdbz`。できた `out` の .dbz を `files` へ写す | |
| X05-rs-ro | Data.db を読み取り専用（`attr`） | `srun X05-rs-ro` | |
| X05-rs-deny | backup フォルダーへの書き込みを拒む（`deny`） | `srun X05-rs-deny` | |
| X05-rs-kill | 復旧の途中で止める（`kill-on-size`） | `srun X05-rs-kill` | X05-after |
| X05-bk-kill | データ保存の途中で止める（`kill-on-size`。いつも書きかけの zip が残る大きさで止める。続きは、書きかけと 0 バイトの 2 つの形で復旧の失敗を見る） | `srun X05-bk-kill` | X05-bk-after |
| X05-bk-lock | 保存先を別のプロセスがつかむ（`lock`） | `srun X05-bk-lock` | |
| X05-pdf | 保存先の PDF を読むだけで開く（`lock-read`） | `srun X05-pdf` | |
| X05-hk-kill1・X05-hk-kill2 | 引落データの再作成の途中で止める（`kill-after`・`kill-on-change`） | `srun X05-hk-kill1` | X05-hk-after |

続きは `QA_REUSE=<前のシナリオ> run <続きのシナリオ>` で流す。

## 気をつけること

- 保存の失敗を起こすシナリオでは、アプリが失敗をエラー ログに書く。書くのが正しい動きなので、シナリオの先頭の `#errlog-ok` に、期待した失敗の文を書いてある（印の説明は [qa-commands.md](../../tools/qa-commands.md) の「シナリオの印」）
- 仕掛けの属性と ACL（`attr`・`deny`）は、シナリオの終わりで外れないことがある。流した後に `attrib` と `icacls` で確かめ、残っていれば外す
- 鍵（行の UPDATE）では、追加（INSERT）は断られない。追加の失敗は CHECK 制約で起こす
- 止める命令を使うシナリオは、ドライバーのプロセスごと止めるので、`driver.log` は止めた所で終わる。合否は続きのシナリオと DB の比べで見る
