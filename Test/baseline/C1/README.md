# C1FlexReport での帳票の出力(比べる元)

帳票エンジンを C1FlexReport から自前のものに置き換える前の、FMKaiin の全帳票の出力(PDF)と、そのとき帳票クラスが C1 に渡した値の記録を残したもの。置き換えた後の出力と比べる元にする。どちらも、今は作り直せない(下の「作り直すとき」)。調査と決定は、_Library の `_All\doc\Print\00_目次.md` にある。

| 項目 | 内容 |
| --- | --- |
| 作った日 | 2026-12-15 |
| データ | `Test/dummy/Data.db`(開発用の DB の個人の列を、`Test/make-dummy-db.ps1` で架空の値に置き換えたもの)。氏名・住所・口座名義などは架空。銀行・学校・医会などのマスターの名称は、元のまま |
| 作り方 | 計測用のビルド(`Test/c1trace/build.sh` で作ったもの。build.sh は 2026-12-16 に削除した)で、シナリオ `R-01a`・`R-01b`・`R-01c` を実行し、プレビューの「PDF 作成」で保存した。同じ実行で、値の記録も取った。手順は、下の「作り直すとき」 |
| プログラム | 2026-12-15 の作業ツリーの Debug ビルドに、記録の処理を足した計測用のビルド(足すのは `FMKaiin/ReportFlex.cs` の写しだけで、帳票の出力は変わらない。このファイルは、同じ日のうちに `FMKaiin/bk/ReportFlex.cs` へ移した)。ページ番号の不具合 2 種類(10 本)、所属医会別引落集計表の印刷ジョブ名、会員別引落明細表の会費コードの 0 埋め、会員一覧表(参加医会)の 1 ページの行数(68 → 70)を直した後のもの。直す前の出力ではない |
| 条件 | 対象年月は 2026/12、対象年は 2026 年。ほかは、条件の画面の初期値(全件)。医療機関情報は、一覧の先頭の 1 件。宛名ラベルは、宛先を「会員」にした全件 |

## 置いてあるもの

| ファイル | Git | 内容 |
| --- | --- | --- |
| `R-01a.zip`・`R-01b.zip`・`R-01c.zip` | 入れる | シナリオ 1 本分の束。合わせて約 17 MB |
| `*.pdf`(20 本) | 入れない(`.gitignore`) | zip の中の PDF と同じもの。開いて見るための写し。合わせて約 25 MB |

zip の中身は、次の 3 つである。

| 中身 | 内容 |
| --- | --- |
| `out/*.pdf` | C1 が保存した PDF |
| `dump.txt` | PDF を保存したときに、帳票クラスが項目に入れた値の記録(形は `Test/c1trace/README.md`)。3 本で約 274 MB |
| `pdf-order.txt` | PDF を保存した順(1 行に 1 つ)。帳票の名前と PDF の名前が合わない帳票(宛名ラベル)を、この順で対応させる |

PDF と値の記録は、同じ 1 回の実行で出来たものを組にしてある。片方だけを入れ替えない。

### PDF を zip から戻す

リポジトリを取ってきた直後は、PDF が無い。見たいときは、zip から取り出す(Git Bash)。

```sh
for z in Test/baseline/C1/*.zip; do unzip -j -o "$z" 'out/*.pdf' -d Test/baseline/C1; done
```

### 新しいエンジンの出力と比べる

```sh
sh Test/c1trace/replay.sh --baseline
```

zip を作業フォルダー(リポジトリの外)へ取り出して、値の記録を新しいエンジンに流し込み、出来たページを PDF と数値で比べる。C1 も FMKaiin.exe も実行しない。ここの PDF の写しは使わない。

### 作り直すとき

**今は作り直せない。** 作り直すには、C1 の帳票(bk の `ReportFlex○○.cs`)を通る計測用のビルドが要る。bk の帳票を使わないことに決まったので、そのビルドを作る `Test/c1trace/build.sh` は、2026-12-16 に削除した。ここにある zip は、置き換えた後も比べる元として残す。

作ったときは、FMKaiin を Debug でビルドし、FMKaiin.exe を閉じてから、`build.sh` で計測用のビルドを作り、次のように実行した。`pack-baseline.sh` は、zip を作り直し、PDF の写しも置き換える。

```sh
for n in R-01a R-01b R-01c; do
  FMK_DUMP=1 sh Test/c1trace/run.sh Test/scenarios/$n.txt all_$n && sh Test/c1trace/pack-baseline.sh all_$n $n
done
```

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

定義の列は、出力を残した時点(C1)の定義ファイルの名前である。これらの `.flxr` は、2026-12-16 に `FMKaiin/bin/Debug/system/report` から削除したので、いまは無い。そのフォルダーにあるのは、同じ名前の `.rep` の 7 つで、新しいエンジンは `.rep` を読む。値の記録にある `.flxr` の名前も、`replay.sh` が同じ名前の `.rep` に読み替える(_Library の `_All\doc\Print\07_試作の結果.md` の 15 章)。

## 比べるときに気を付けること

- 帳票には、作った日時(`2026/12/15 13:57 作成` の形)が入る。比べるときは、ここを除く。
- 20 本とも、プレビューのページ数と PDF のページ数が同じ。
- 会員一覧表(参加医会)は、1 ページの行数を 70 に直した後の出力である。直す前は、PDF でページの変わり目の 2 行が重複し、最後の 74 行が出なかった(`00_目次.md` の 6 章)。直した後の PDF に、3,708 行がすべて 1 回ずつ出ていることを、DB の件数と比べて確かめた。
- PDF から文字を取り出して比べるときは、内容の順(`pdftotext -raw`)で取り出す。配置の順(`-layout`)では、会員名の列と会費の列が、違う行に並ぶことがある。
- ダミーの DB を作り直すと、元の DB が変わっていれば、出力も変わる。作り直したときは、この PDF も作り直す、という決まりだった。今は PDF を作り直せない(上の「作り直すとき」)ので、ダミーの DB を作り直すと、ここの出力と比べられなくなる。
- PDF の文字は、画像ではなく、フォントを埋め込んだ文字で入っている。
- 位置まで比べるときは、PDF を描画の一覧(文字・線・四角と、その位置)に直す(`Test/c1trace/pdf-drawlist.js`。使い方は `Test/c1trace/README.md`)。
- 2026-12-15 に、PDF を、値の記録を取った回のものに入れ替えた。入れ替える前の 20 本と比べて、作った日時のほかは、ページ数・文字・位置がすべて同じだった。
- 余白の設定を動かした出力は、残していない。動かした出力は、ここの出力の全体を、決まった量だけ平行に動かしたものと同じである(_Library の `_All\doc\Print\06_C1の実測.md` の 5 章)。
