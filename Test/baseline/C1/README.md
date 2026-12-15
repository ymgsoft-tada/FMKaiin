# C1FlexReport での帳票の出力(比べる元)

帳票エンジンを C1FlexReport から自前のものに置き換える前の、FMKaiin の全帳票の出力を、PDF で残したもの。置き換えた後の出力と重ねて比べる元にする。調査と決定は、comset の `doc\Print\00_目次.md` にある。

| 項目 | 内容 |
| --- | --- |
| 作った日 | 2026-12-15 |
| データ | `Test/dummy/Data.db`(開発用の DB の個人の列を、`Test/make-dummy-db.ps1` で架空の値に置き換えたもの)。氏名・住所・口座名義などは架空。銀行・学校・医会などのマスターの名称は、元のまま |
| 作り方 | `sh Test/run-ui.sh R-01a R-01b R-01c`。プレビューの「PDF 作成」で保存し、作業フォルダーの `out` から、ここへ写した |
| プログラム | 2026-12-15 の作業ツリーの Debug ビルド。ページ番号の不具合 2 種類(10 本)、所属医会別引落集計表の印刷ジョブ名、会員別引落明細表の会費コードの 0 埋め、会員一覧表(参加医会)の 1 ページの行数(68 → 70)を直した後のもの。直す前の出力ではない |
| 条件 | 対象年月は 2026/12、対象年は 2026 年。ほかは、条件の画面の初期値(全件)。医療機関情報は、一覧の先頭の 1 件。宛名ラベルは、宛先を「会員」にした全件 |

## ファイルとページ数

| ファイル | 帳票 | 定義 | ページ数 |
| --- | --- | --- | ---: |
| `KaiinJoho.pdf` | 会員情報 | `KaiinJoho.flxr` / `KaiinJoho` | 628 |
| `KaiinList.pdf` | 会員一覧表(銀行名) | `KaiinJoho.flxr` / `KaiinList` | 42 |
| `KaiinListIkai.pdf` | 会員一覧表(参加医会) | `KaiinJoho.flxr` / `KaiinListIkai` | 53 |
| `IryoKikan.pdf` | 医療機関情報 | `IryoKikan.flxr` / `IryoKikan` | 1 |
| `IryoKikanList.pdf` | 医療機関一覧表 | `IryoKikan.flxr` / `IryoKikanList` | 33 |
| `04_KaihiUchiwakeMonth.pdf` | 会費月別内訳 | `Kaihi.flxr` | 628 |
| `05_KaihiUchiwakeYear.pdf` | 年会費内訳書 | `Kaihi.flxr` | 1,207 |
| `06_KaihiList.pdf` | 会費種別一覧表 | `Kaihi.flxr` | 83 |
| `07_KaihiListBank.pdf` | 会費種別一覧表(銀行有) | `Kaihi.flxr` | 83 |
| `10_KaihiYoteiYear.pdf` | 年間会費徴収予定通知書 | `Kaihi.flxr` | 1,208 |
| `11_HikiotoshiKaiinMeisai.pdf` | 会員別引落明細表 | `Hikiotoshi.flxr` | 68 |
| `12_HikiotoshiIkaiMeisai.pdf` | 所属医会別引落明細表 | `Hikiotoshi.flxr` | 123 |
| `13_HikiotoshiIkaiShukei.pdf` | 所属医会別引落集計表 | `Hikiotoshi.flxr` | 3 |
| `14_HikiotoshiKakunin.pdf` | 引落金額確認表 | `Hikiotoshi.flxr` | 22 |
| `15_SeikyuMinyukin.pdf` | 未入金者用請求書 | `Hikiotoshi.flxr` | 647 |
| `16_ChoshuMeisaiYear.pdf` | 年間会費徴収明細書 | `Hikiotoshi.flxr` | 629 |
| `17_HikiotoshiKozaShukei.pdf` | 引落口座別集計表 | `Hikiotoshi.flxr` | 4 |
| `AtenaLabel12.pdf` | 宛名ラベル 12面 | `AtenaLabel.flxr` | 53 |
| `AtenaLabel20A.pdf` | 宛名ラベル 20面 余白なし | `AtenaLabel20A.flxr` | 32 |
| `AtenaLabel20B.pdf` | 宛名ラベル 20面 | `AtenaLabel20B.flxr` | 32 |

## 比べるときに気を付けること

- 帳票には、作った日時(`2026/12/15 09:46 作成` の形)が入る。比べるときは、ここを除く。
- 20 本とも、プレビューのページ数と PDF のページ数が同じ。
- 会員一覧表(参加医会)は、1 ページの行数を 70 に直した後の出力である。直す前は、PDF でページの変わり目の 2 行が重複し、最後の 74 行が出なかった(`00_目次.md` の 6 章)。直した後の PDF に、3,708 行がすべて 1 回ずつ出ていることを、DB の件数と比べて確かめた。
- PDF から文字を取り出して比べるときは、内容の順(`pdftotext -raw`)で取り出す。配置の順(`-layout`)では、会員名の列と会費の列が、違う行に並ぶことがある。
- ダミーの DB を作り直すと、元の DB が変わっていれば、出力も変わる。作り直したときは、この PDF も作り直す。
- PDF の文字は、画像ではなく、フォントを埋め込んだ文字で入っている。
- 位置まで比べるときは、PDF を描画の一覧(文字・線・四角と、その位置)に直す(`Test/c1trace/pdf-drawlist.js`。使い方は `Test/c1trace/README.md`)。
- 余白の設定を動かした出力は、残していない。動かした出力は、ここの出力の全体を、決まった量だけ平行に動かしたものと同じである(comset の `doc\Print\06_C1の実測.md` の 5 章)。
