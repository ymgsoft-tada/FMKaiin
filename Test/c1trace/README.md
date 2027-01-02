# C1FlexReport の動きを測る道具

帳票エンジンを C1FlexReport から自前のものに置き換える前に、C1 がイベントを起こす順番、変更が効く時機、PDF に描かれる位置を測るための道具。測るのに使った計測用のビルドは、作る道具を 2026-12-16 に削除したので、いまは測れない(下の「仕組み」)。測った結果は、_Library の `_All\doc\Print\06_C1の実測.md` にある。

`pdf-drawlist.js` は、C1 を外した後も使う。`Test/baseline/C1/` の PDF を描画の一覧に直して、新しいエンジンの出力と比べる元にする。

新しいエンジン(comset の `Print` フォルダー)の出力を C1 と比べる道具(`replay.sh`)も、ここにある。C1 に渡された値の記録は、2026-12-15 に全部の帳票の分を取り、`Test/baseline/C1/` に残した。いまは新しく取れないので、比べるのは、残してある記録で行う(`replay.sh --baseline`)。

## 仕組み

製品のファイルは変えない。`FMKaiin/bk/ReportFlex.cs`(C1 の帳票の共通の処理)を作業フォルダーへ写し、記録と実験の処理を足したものに差し替えて、別の出力先へビルドしていた(計測用のビルド)。それを、`Test/run-ui.sh` と同じ、共通の検査の道具(`qa-common` スキルの `tools/winforms`)のドライバーで操作する。

**計測用のビルドは、もう作れない。** bk の帳票を使わないことに決まったので、計測用のビルドを作る `build.sh` と、そこから呼ぶ `make-trace.js`、計測用のビルドに足して値の記録(dump.txt)を書いていた `ReportTraceDump.cs` は、2026-12-16 に削除した。このため、下の「使い方」「実験」と、`FMK_DUMP=1` で記録を取る手順、`pack-baseline.sh` で記録をまとめ直す手順は、記録を取った当時の手順として残してあるもので、今は実行できない。`trace-summary.js`・`trace-pages.js` は、当時の記録(trace.log)を読むものなので、新しく使う場面は無い。取ってある記録は `Test/baseline/C1/` にあり、比べ直すには `replay.sh --baseline` を使う。

| ファイル | 役目 |
| --- | --- |
| `run.sh` | シナリオを 1 本実行し、記録(`trace.log`)を取る。計測用のビルドは作れなくなったので、今は、`Test/reptest/run.sh` が、テスト用のビルドでシナリオを実行するのに使う |
| `scenarios/T1.txt` | 所属医会別引落集計表(3 ページ)を、プレビュー → ページ送り → 拡大 → PDF 保存の順に操作する |
| `scenarios/T2.txt`・`T3.txt` | ページ番号の不具合が起きる条件を、実行する DB の写しのデータを変えて作り、PDF に保存する(T2: まとまりが、ちょうどページの終わりで終わる。T3: 最後のページが、ちょうど埋まる) |
| `trace-summary.js` | 記録を、明細の続きを 1 行にまとめて表示する |
| `trace-pages.js` | 記録を帳票ごとに分けて、C1 が 1 ページに置いた明細の行数と、帳票クラスの 1 ページの行数(MaxLine)を比べる |
| `pdf-drawlist.js` | PDF を、ページごとの描画の一覧(文字・線・四角・画像と、その位置)に直す |
| `drawlist-shift.js` | 同じ帳票の 2 つの描画の一覧を突き合わせて、位置の差を集計する |
| `drawlist-rows.js` | 描画の一覧の 1 ページ分を、明細の行ごとに並べて表示する |
| `replay.sh` | 値の記録を新しいエンジンに流し込んでページを作らせ、描くものの位置を、C1 の PDF と比べる |
| `RepReplay.cs` | 値の記録を読んで、新しいエンジンにページを作らせる(`replay.sh` が、comset の `Print` フォルダーのソースと一緒にコンパイルする) |
| `drawlist-compare.js` | C1 の描画の一覧と、新しいエンジンの描画の一覧を、1 つずつ対応させて比べる |
| `pack-baseline.sh` | 値の記録と、そのとき C1 が保存した PDF を、1 つの zip にまとめて `Test/baseline/C1` に残す。値の記録が新しく取れないので、今は使えない |
| `drawlist-pagenumbers.js` | 描画の一覧から、ページごとのページ番号(「1/3」の形)を取り出して、番号の並びを確かめる |

## 使い方(Git Bash)

計測用のビルドが作れた当時の手順である(上の「仕組み」)。当時は、先に FMKaiin を Debug でビルドし、FMKaiin.exe を閉じてから、計測用のビルドを作った。node が要る。

```sh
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
- **いまの画面からは、記録を取り直せない。** いまの画面(`FormOut○○2`)は、新しい帳票エンジンの版(`Report○○`)を呼ぶので、C1 を通らない。C1 の版(`FMKaiin/bk/ReportFlex○○.cs`)を呼ぶのは、メニューから開けない古い画面(`bk` の `FormOut○○`)だけである。取ってある記録は `Test/baseline/C1/` にあり、比べ直すには `replay.sh --baseline` を使う。

## 記録(trace.log)の形

計測用のビルドが書いたもの。1 行に 1 つ。タブ区切りで、「連番、スレッドの番号、種類、内容」の順に並ぶ。

| 種類 | 内容 |
| --- | --- |
| `EV` | C1 のイベント。イベントの名前、帳票の物(`#` と番号)、`c1page`(C1 が渡したページ)、`sec`(区画)、`repPage`・`line`(`ReportFlex.cs` が数えているページと行)。帳票クラスへ渡す前の値である |
| `CALL` | `ReportFlex.cs` の処理。`LoadReport`(帳票の名前、MaxLine、MaxPage、行数)、`LoadReport.loaded`(元の余白、用紙、向き、幅)、`SetCurrentPage`、`SetMargin`、`makeOutRep.Render.begin`・`end`(一括の描画。`end` に C1 のページ数)、`Export.begin`・`end` |
| `EXP` | 実験の書き換えを行った(`set`)、元に戻した(`restore`) |
| `MARGIN` | 余白の設定を、環境変数の値に置き換えた |

## 実験(環境変数)

計測用のビルドだけが読んだ環境変数である。今は働かない(上の「仕組み」)。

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

## 新しいエンジンの出力を、C1 と比べる

帳票クラスを動かさずに、新しいエンジンの配置の決まりだけを確かめる方法である。C1 での出力のときに、帳票クラスが項目に入れた値(文字、位置、フォントなど)を記録しておき、同じ値を新しいエンジンに渡して、出来たページを C1 の PDF と比べる。

今は、残してある記録で比べる(下の「残してある記録で比べる」)。

```sh
sh Test/c1trace/replay.sh --baseline R-01b --png 1
```

記録を取れた当時は、次のように、記録を取ってから比べた。`FMK_DUMP=1` は計測用のビルドだけが読んだので、今は実行できない。

```sh
FMK_DUMP=1 sh Test/c1trace/run.sh Test/c1trace/scenarios/T1.txt T1d
sh Test/c1trace/replay.sh T1d --png 1
```

- `FMK_DUMP=1` を付けると、`run.sh` は、PDF を保存したときの値を `<作業フォルダー>/run/<名前>/dump.txt` に記録した(計測用のビルドのとき)。行の多い帳票では、大きなファイルになる。
- `replay.sh` は、C1 も FMKaiin.exe も実行しない。エンジンを直したら、`replay.sh` だけをやり直せばよい。
- 帳票の定義は、`FMKaiin/bin/Debug/system/report` から読む(別の場所は、環境変数 `REP_DEFS` に指定する)。値の記録にある定義ファイルの名前は、記録を取った時点の `.flxr` である。同じ名前の `.rep` があれば、`.rep` を読む(`RepReplay.cs`)。新しいエンジンの帳票クラスが読むのも `.rep` である。
- 結果は `<作業フォルダー>/run/<名前>/replay` に出る(`--baseline` のときの名前は `baseline_<束の名前>`)。帳票ごとに、合ったか、合わないものが何件かを表示する。合わないものの中身は `<帳票の名前>.compare.txt` にある。
- `--png 1` を付けると、新しいエンジンが描いた 1 ページ目の画像(`engine/<帳票の名前>.p1.png`)も出る。
- `--pdf` を付けると、全ページを PDF(`engine/<帳票の名前>.pdf`)にも保存し、その PDF も C1 の PDF と比べる。製品と同じ保存の処理(`RepPrinter.SavePdf`。SkiaSharp で直に書く)を通すので、PDF の保存だけを、画面を使わずに確かめられる。結果の読み方は、下の「新しいエンジンの PDF を比べる」にある。
- `--biz` を付けると、新しいエンジンに、製品と同じフォントの置き換え(BIZ UD のフォント。`RepFontSubstitution.UseBizUd`)をさせる。C1 の出力は定義のとおりのフォントなので、置き換えると、縦の位置が最大 0.32 pt 動く。許す差を広げて使う(`--biz --tol 0.4`)。MS UI Gothic の項目がある会員別引落明細表だけは、横の位置も動くので、合わない。付けなければ、定義のとおりのフォントで比べる。
- 実際の帳票クラスを新しいエンジンで動かして比べる道具は、`Test/reptest/` にある。そこでは、`drawlist-compare.js` に `--mask-created` を付けて、作った日時の文字の数字の違いを見ないようにしている。
- 比べるのは、文字(位置・大きさ・色・中身)、線(両端・太さ・色)、四角(位置・大きさ・色)。許す差は 0.02 pt(`--tol` で変えられる)。文字については、はみ出した分を切り取る四角(一覧の `clip=`)も、あるか無いかと位置を比べる。ただし、フォントの大きさを枠に合わせた文字(エンジンの一覧の `fit=1`)は、枠にちょうど一杯で、はみ出す分が無い。C1 は、その一部にだけ切り取りを付けるので、エンジンが切り取らないときは、C1 の有無を見ない(件数だけ表示する)。フォントの名前は比べない。
- 実験(`FMK_EXP`)と一緒に使うと、決めた文字を C1 に出させて、新しいエンジンが同じ所で折り返すかを確かめられた(`text` で文字を入れる。結果は _Library の `_All\doc\Print\07_試作の結果.md` の 4.6)。計測用のビルドが要るので、今は使えない。
- 帳票の名前と同じ名前の PDF が無いときは、出力した順で対応させる(宛名ラベルは、3 つの定義とも、帳票の名前が同じである)。順は、`run.sh` がシナリオから書き出す `pdf-order.txt`(PDF を保存する順。1 行に 1 つ)を使う。残してある束では、zip の中にある。
- 記録の当て方: 区画ごとに、StartSection の後の値をすべて当て、PrintSection の後の値は、文字と描き方だけを当てる(位置・大きさ・表示するかどうかは、StartSection の時点で決まるため。_Library の `_All\doc\Print\06_C1の実測.md` の 3 章)。

### 残してある記録で比べる

全部の帳票の値の記録と PDF は、シナリオ 1 本分ずつ zip にまとめて、`Test/baseline/C1` に残してある(`R-01a.zip`・`R-01b.zip`・`R-01c.zip`)。C1 を外した後は、これで比べる。

```sh
sh Test/c1trace/replay.sh --baseline          # すべての束
sh Test/c1trace/replay.sh --baseline R-01b    # 1 つの束だけ
```

- zip は、`<作業フォルダー>/run/baseline_<束の名前>` に取り出してから比べる。リポジトリの中には、何も書かない。unzip が要る。
- **記録は、今は作り直せない。** 値の記録を取る計測用のビルドが、もう作れないためである(上の「仕組み」)。作ったときは、`FMK_DUMP=1` で `run.sh` を実行してから、`pack-baseline.sh` でまとめた。

```sh
FMK_DUMP=1 sh Test/c1trace/run.sh Test/scenarios/R-01b.txt all_R-01b
sh Test/c1trace/pack-baseline.sh all_R-01b R-01b
```

- `pack-baseline.sh` は、zip(`dump.txt`・`pdf-order.txt`・`out/*.pdf`)を作り直し、同じ PDF を `Test/baseline/C1` にも写す。PDF の写しは、開いて見るためのもので、Git には入れない(`.gitignore`)。zip は、Windows の `tar.exe` で作る。

### 値の記録(dump.txt)の形

1 行に 1 つ。タブ区切り。文字の中のタブ・改行・`\` は、`\t`・`\n`・`\r`・`\\` に置き換えてある。位置と大きさの単位は twip。

| 先頭 | 内容 |
| --- | --- |
| `REP` | 帳票の名前、1 ページの行数(MaxLine)、最大ページ数、行数、定義ファイルの名前(記録を取った時点の `.flxr`) |
| `PAGE` | `start`・`end`、C1 のページ |
| `SEC` | `S`(StartSection の後)・`P`(PrintSection の後)、区画、C1 のページ、区画を表示するか(1・0) |
| `T` | 文字の項目。名前、表示、Left、Top、Width、Height、内側の余白(左・上・右・下)、フォントの名前、大きさ、太字、斜体、下線、Align、TextFitMode、WordWrap、文字の色、文字 |
| `H` | そのほかの項目(線など)。名前、表示、Left、Top、Width、Height |

`T`・`H` は、直前の `SEC` の区画に置かれた項目である。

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
- 読めるのは、C1FlexReport(PdfFilter)が作る PDF と、新しいエンジンが SkiaSharp で書く PDF の形だけである。Microsoft Print to PDF など、ほかの作り方の PDF を読ませるときは、先に、読めているか(ページ数と文字)を確かめる。
- C1 は、1 つの項目の文字を、字の種類の変わり目で分けて出す(「医会」と「コード」)。文字を比べるときは、同じ行の文字をつないでから比べる。
- 帳票には作った日時が入る。`drawlist-shift.js` は、「作成」で終わる文字を比べない。

### 新しいエンジンの PDF を比べる

```sh
sh Test/c1trace/replay.sh --baseline --pdf
```

新しいエンジンが保存した PDF(`engine/<帳票の名前>.pdf`)を一覧に直し(`pdf/<帳票の名前>.dl`)、C1 の PDF の一覧と比べる。結果は `<帳票の名前>.pdf.compare.txt` に出る。

位置・大きさ・色・文字は、C1 と合う。ただし、PDF の作り方の違いで、次のものは「合わない」と数えられる。見た目とコピーできる文字は、C1 と同じである(確かめた結果は、_Library の `_All\doc\Print\07_試作の結果.md` の 10 章)。そのため、PDF の結果は表示するだけで、`replay.sh` の終了コードには入れない。

| 合わないと数えられるもの | 理由 |
| --- | --- |
| 太字の見出しの文字(1 文字ずつ、フォントの名前が `?`) | 太字の書体が無いフォントの太字は、1 文字ずつ位置を決めて、輪郭つきで描く。C1 は、同じ字を 1 つの文字列で入れる |
| 破線(C1 だけにある線) | SkiaSharp は、破線を、線ではなく、塗りの図形で入れる |
| 切り取りが違う文字 | フォントの大きさを枠に合わせた文字に、C1 だけが切り取りを付ける(エンジンの一覧の `fit=1` に当たる。PDF には、その印が無い) |
| C1 だけにある文字 | 切り取りで全部隠れる文字を、SkiaSharp は PDF に入れない |

エンジンか PDF の保存を直したら、ここに無い種類の「合わない」が増えていないかを見る。

## 注意

- 計測用のビルドには、製品のビルドで出来たライセンスのリソース(`FMKaiin/obj/Debug/fmkaiin.exe.licenses`)を、そのまま埋め込んでいた。出力先を変えたビルドでは、ライセンスのコンパイル(lc.exe)が失敗するためである。`Test/reptest/build.sh` も同じことをしている。
- 計測用のビルドは、配らなかった。作業フォルダーは、リポジトリの外に置く。
- 記録を取るので、帳票を出すのに、製品より時間がかかった。
