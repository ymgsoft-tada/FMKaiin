# 検査のシナリオの命令

命令の説明は、次の所にある。ここには写さない。

| 命令 | 説明のある所 |
|---|---|
| どのアプリでも使える命令（画面の操作と確かめ、打鍵と貼り付け、IME、画面の配置、保存・開くの画面、ファイルの仕掛け、印刷の画面、途中で止める、日時の見せかけ、流し方など） | 共通の検査の道具（`qa-common` スキルの `tools`）の `winforms/README.md` |
| S 系の一覧（`SDataGrid`）の命令。見出しのクリックでの並べ替え、表示の順、指している行 | `_Library` の `_All/qa/winforms/SGrid.cs` の先頭 |
| 帳票の部品の命令。仮想のプリンターへの印刷、紙の絵 | `_Library` の `_All/qa/winforms/RepPrint.cs` の先頭 |
| FMKaiin だけの命令のうち、ログイン | [FMKaiinApp.cs](../commands/FMKaiinApp.cs) の先頭 |
| FMKaiin だけの命令のうち、プレビューの描き終わりを待つ、設定の保存を失敗させる、SQL の結果を書き出す | [FMKaiinCommands.cs](../commands/FMKaiinCommands.cs) の先頭 |

シナリオのコメントが、この文書の「ファイルの仕掛け」のような節を指していて、ここに無いときは、共通の `winforms/README.md` の同じ名前の節を見る。

動かし方は、[product-model.md](../../product-model.md) の「検査用の環境」にある。画面ごとの操作の決まり（一覧つきの編集画面で、入力欄に値を入れる前にすること など）は、[Test/scenarios/README.md](../../../../../../Test/scenarios/README.md) の「決まり」にある。

FMKaiin だけの命令か、S 系に合わせるコードを直したら、[qa-commands-test.txt](qa-commands-test.txt) を流して、命令が動くことを確かめる。どのアプリでも使える命令を直すときは、共通の道具の決まり（`tools/README.md`）に従う。

## シナリオの印

流し方と終わりの判定を変える印（`#errlog-ok`・`#exit-ok`・`#dpi-aware`）の説明は、共通の `winforms/README.md` の「シナリオの印」にある。FMKaiin での、エラー ログの名前と 1 件の区切り、高 DPI の宣言のファイルは、[qa.config.json](../qa.config.json) の `errorLog` と `manifest`。

次の印は、流し方も終わりの判定も変えない。読む人と、シナリオを調べる道具のための印。どの場面で付けるかの決まりは、[product-model.md](../../product-model.md) の「残すシナリオと失敗の控え」が指す先にある。

| 印 | 内容 |
|---|---|
| `#qa <番号> …` | 関係する台帳の番号（`QA-…`）。そのシナリオが、その問題を見つけるとは限らない |
| `#spec-open <番号> …` | 仕様か誤りかが決まっていない質問の番号。その所の期待値は、いまの動き |
| `#look <理由>`・`#today-ok <理由>` | 見るだけのシナリオ・流す日で結果が変わらないシナリオ。点検（`lint`）での扱いは、共通の `winforms/qa-baseline.js` の先頭 |
| `#need …` | 流す前に要る用意のうち、シナリオの中の目印から分からないもの。書き方は共通の `winforms/qa-prep.js` の先頭、FMKaiin で書ける表の組は [qa.prep.js](../qa.prep.js) の先頭 |

## 気をつけること

どのアプリにも当てはまることは、共通の `winforms/README.md` の「決まり」と「気をつけること」にある。FMKaiin だけのことは、次のとおり。

- **印刷プレビューは `close` で閉じる。** `key F12` は使えない
