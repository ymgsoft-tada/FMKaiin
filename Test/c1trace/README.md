# C1FlexReport の動きを測る道具

帳票エンジンを C1FlexReport から自前のものに置き換える前に、C1 がイベントを起こす順番、変更が効く時機、PDF に描かれる位置を測るための道具。C1 を外すと測れなくなるので、外す前に使う。測った結果は、comset の `doc\Print\06_C1の実測.md` にある。

`pdf-drawlist.js` は、C1 を外した後も使う。`Test/baseline/C1/` の PDF を描画の一覧に直して、新しいエンジンの出力と比べる元にする。

## 仕組み

製品のファイルは変えない。`FMKaiin/ReportFlex.cs` を作業フォルダーへ写し、記録と実験の処理を足したものに差し替えて、別の出力先へビルドする(計測用のビルド)。それを、`Test/run-ui.sh` と同じドライバー(`Test/UiDriver`)で操作する。

| ファイル | 役目 |
| --- | --- |
| `build.sh` | 計測用のビルドを作る |
| `make-trace.js` | `ReportFlex.cs` の写しに、記録と実験の処理を足す(`build.sh` が呼ぶ)。足す先の行が見つからないときは、止まる |
| `run.sh` | 計測用のビルドでシナリオを 1 本実行し、記録(`trace.log`)を取る |
| `scenarios/T1.txt` | 所属医会別引落集計表(3 ページ)を、プレビュー → ページ送り → 拡大 → PDF 保存の順に操作する |
| `scenarios/T2.txt`・`T3.txt` | ページ番号の不具合が起きる条件を、実行する DB の写しのデータを変えて作り、PDF に保存する(T2: まとまりが、ちょうどページの終わりで終わる。T3: 最後のページが、ちょうど埋まる) |
| `trace-summary.js` | 記録を、明細の続きを 1 行にまとめて表示する |
| `trace-pages.js` | 記録を帳票ごとに分けて、C1 が 1 ページに置いた明細の行数と、帳票クラスの 1 ページの行数(MaxLine)を比べる |
| `pdf-drawlist.js` | PDF を、ページごとの描画の一覧(文字・線・四角・画像と、その位置)に直す |
| `drawlist-shift.js` | 同じ帳票の 2 つの描画の一覧を突き合わせて、位置の差を集計する |
| `drawlist-rows.js` | 描画の一覧の 1 ページ分を、明細の行ごとに並べて表示する |
| `drawlist-pagenumbers.js` | 描画の一覧から、ページごとのページ番号(「1/3」の形)を取り出して、番号の並びを確かめる |

## 使い方(Git Bash)

先に FMKaiin を Debug でビルドし、FMKaiin.exe を閉じておく。node が要る。

```sh
sh Test/c1trace/build.sh
sh Test/c1trace/run.sh Test/c1trace/scenarios/T1.txt T1
node Test/c1trace/trace-summary.js "$TEMP/FMKaiinC1Trace/run/T1/trace.log"
```

全部の帳票を測るときは、PDF を保存するシナリオ(`Test/scenarios/R-01a.txt`・`R-01b.txt`・`R-01c.txt`)を、そのまま使う。

```sh
sh Test/c1trace/run.sh Test/scenarios/R-01b.txt all_R-01b
node Test/c1trace/trace-pages.js "$TEMP/FMKaiinC1Trace/run/all_R-01b/trace.log"
```

- 作業フォルダーは、既定で `%TEMP%/FMKaiinC1Trace`。変えるときは、環境変数 `C1TRACE_WORK` に、リポジトリの外のフォルダーを指定する。
- 結果は `<作業フォルダー>/run/<名前>` に出る。同じ名前でもう一度実行すると、前の結果は消える。
- DB は `Test/dummy/Data.db`(架空のデータ)を使う。
- `FMKaiin/ReportFlex.cs` を変えたら、`build.sh` をやり直す。

## 記録(trace.log)の形

1 行に 1 つ。タブ区切りで、「連番、スレッドの番号、種類、内容」の順に並ぶ。

| 種類 | 内容 |
| --- | --- |
| `EV` | C1 のイベント。イベントの名前、帳票の物(`#` と番号)、`c1page`(C1 が渡したページ)、`sec`(区画)、`repPage`・`line`(`ReportFlex.cs` が数えているページと行)。帳票クラスへ渡す前の値である |
| `CALL` | `ReportFlex.cs` の処理。`LoadReport`(帳票の名前、MaxLine、MaxPage、行数)、`LoadReport.loaded`(元の余白、用紙、向き、幅)、`SetCurrentPage`、`SetMargin`、`makeOutRep.Render.begin`・`end`(一括の描画。`end` に C1 のページ数)、`Export.begin`・`end` |
| `EXP` | 実験の書き換えを行った(`set`)、元に戻した(`restore`) |
| `MARGIN` | 余白の設定を、環境変数の値に置き換えた |

## 実験(環境変数)

### FMK_EXP: 明細の 1 行だけ、項目の値を書き換える

帳票クラスの処理の後で、1 ページ目の指定した行の項目を書き換え、次の行で元に戻す。変更が、その行に効くのか、次の行から効くのかを、出来上がった PDF で確かめる。

```sh
FMK_EXP="print;3;FldIkaiCode;fontsize;16,start;18;FldIkaiCode;fontsize;16" sh Test/c1trace/run.sh Test/c1trace/scenarios/T1.txt T1e
```

1 つの実験は「イベント;行;項目;動作;値」で、複数あるときは「,」でつなぐ。

| 部分 | 書くもの |
| --- | --- |
| イベント | `start`(StartSection)、`print`(PrintSection) |
| 行 | ページの中の行(0 始まり) |
| 項目 | 帳票定義の項目の名前(文字の項目だけ) |
| 動作と値 | `fontsize`(pt)、`visible`(1・0)、`align`(`RightMiddle` など)、`left`(足す量。twip)、`width`(twip)、`text`(文字)、`fit`(`AutoFontSize`・`AutoCharSpacing` など)、`wordwrap`(1・0)、`forecolor`(色の名前) |

値に「,」と「;」は書けない。

### FMK_MARGIN: 余白の設定を当てる

「横,縦」(0 ～ 100。50 が「ずらさない」)を、レジストリを書き換えずに当てる。帳票を読み込んだ直後に当たる(余白設定の画面で OK を押したときと同じ処理)。

```sh
FMK_MARGIN="100,100" sh Test/c1trace/run.sh Test/c1trace/scenarios/T1.txt T1m
```

## PDF を比べる

```sh
node Test/c1trace/pdf-drawlist.js Test/baseline/C1/13_HikiotoshiIkaiShukei.pdf --out a.txt
node Test/c1trace/pdf-drawlist.js <比べる PDF> --out b.txt
node Test/c1trace/drawlist-shift.js a.txt b.txt
```

描画の一覧は、1 行に 1 つの命令で、タブ区切り。単位はポイント(1/72 インチ)、原点はページの左上で、y は下向き。

| 先頭 | 内容 |
| --- | --- |
| `P` | ページ番号、幅、高さ |
| `T` | 文字。x、y(基線の左端)、大きさ、フォントの名前、文字 |
| `L` | 線。x1、y1、x2、y2、太さ、破線、色 |
| `R` | 四角。x、y(左上)、幅、高さ、塗り・線、色 |
| `C` | 曲線を含む図形(外接する四角) |
| `I` | 画像 |

- `--pages 1-3` で、ページを絞る。
- 読めるのは、C1FlexReport(PdfFilter)が作る PDF の形だけである。Microsoft Print to PDF など、ほかの作り方の PDF を読ませるときは、先に、読めているか(ページ数と文字)を確かめる。
- C1 は、1 つの項目の文字を、字の種類の変わり目で分けて出す(「医会」と「コード」)。文字を比べるときは、同じ行の文字をつないでから比べる。
- 帳票には作った日時が入る。`drawlist-shift.js` は、「作成」で終わる文字を比べない。

## 注意

- 計測用のビルドには、製品のビルドで出来たライセンスのリソース(`FMKaiin/obj/Debug/fmkaiin.exe.licenses`)を、そのまま埋め込む。出力先を変えたビルドでは、ライセンスのコンパイル(lc.exe)が失敗するためである。
- 計測用のビルドは、配らない。作業フォルダーは、リポジトリの外に置く。
- 記録を取るので、帳票を出すのに、製品より時間がかかる。
