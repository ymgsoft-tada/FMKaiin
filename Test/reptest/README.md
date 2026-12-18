# 新しい帳票エンジンで、実際の帳票クラスを動かして確かめる道具

帳票クラス(`FMKaiin/UpdateReport/Report○○.cs`)とプレビューの画面を、自前の帳票エンジン(comset の `Print` フォルダー)に切り替えた後の出力が、C1FlexReport のときの出力と同じ位置になるかを確かめる。

`Test/c1trace/replay.sh` は、C1 に渡された値の記録をエンジンに流し込んで、配置の決まりだけを確かめる。こちらは、帳票クラスそのものを動かすので、イベントの順番やページ番号の渡し方まで含めて確かめられる。

## 仕組み

製品のファイルは変えない。プレビューの画面(`FMKaiin/UpdateForm/FormReportPreview2.cs`)を作業フォルダーへ写し、「PDF 作成」で保存できたときに、同じページの並びを「描くものの一覧」としても書く処理を足して、別の出力先へビルドする。一覧を、残してある C1 の PDF(`Test/baseline/C1/*.zip`)から作った一覧と、数値で比べる。

テスト用のビルドの出力先には、`FMKaiin/bin/Debug` を写す。帳票の定義は、その中の `system/report/*.rep` を、製品と同じに読む。

| ファイル | 役目 |
| --- | --- |
| `build.sh` | テスト用のビルドを作る |
| `make-hook.js` | `FormReportPreview2.cs` の写しに、一覧を書く処理を足す(`build.sh` が呼ぶ)。足す先の行が見つからないときは、止まる |
| `make-program.js` | `Program.cs` の写しから、帳票のフォントを BIZ UD のフォントに置き換える設定(`RepFontSubstitution.UseBizUd`)を外す(`build.sh` が呼ぶ)。外す行が見つからないときは、止まる |
| `run.sh` | テスト用のビルドでシナリオを実行し、出来た一覧を C1 の出力と比べる |

製品は、起動のときに、帳票のフォントを BIZ UD のフォントに置き換える。比べる相手(C1 の出力)は、定義のとおりのフォント(ＭＳ ゴシック など)で作ってあるので、テスト用のビルドは、置き換えをしないで動かす。置き換えた後の配置は、`sh Test/c1trace/replay.sh --baseline --biz --tol 0.4` で出せる(`Test/c1trace/README.md`)。

## 使い方(Git Bash)

先に FMKaiin を Debug でビルドし、FMKaiin.exe を閉じておく。node と unzip が要る。

```sh
sh Test/reptest/build.sh
sh Test/reptest/run.sh            # 残してある束すべて(R-01a・R-01b・R-01c)
sh Test/reptest/run.sh R-01c      # 1 つの束だけ
sh Test/reptest/run.sh --compare-only --head 20 --tail 20   # 前の回の一覧を、先頭と末尾の 20 ページだけ比べ直す
```

- 作業フォルダーは、既定で `%TEMP%/FMKaiinRepTest`。変えるときは、環境変数 `REPTEST_WORK` に、リポジトリの外のフォルダーを指定する。
- 結果は `<作業フォルダー>/run/rep_<束の名前>` に出る。帳票ごとに、合ったか、合わないものが何件かを表示する。合わないものの中身は `compare/<PDF の名前>.txt` にある。
- 比べるのは、文字(位置・大きさ・色・中身・はみ出した分を切り取る四角)、線(両端・太さ・色)、四角(位置・大きさ・色)。許す差は 0.02 pt(`--tol` で変えられる)。作った日時の文字は、数字の違いを見ない。切り取りの比べ方は、`Test/c1trace/README.md` にある。
- `--compare-only` は、シナリオを実行せず、前の回に出来た一覧を比べ直す。`--head <n>`・`--tail <n>` は、先頭と末尾の n ページだけを比べる(ページ数は、いつも比べる)。時間がかかるのはシナリオの実行(1 束 10 ～ 15 分)で、比べる時間は、全ページでも 1 帳票 1 秒ほどである。
- 新しいエンジンが保存した PDF(SkiaSharp で直に書いたもの)は、`out` に残る。こちらは、この道具では比べていない。PDF そのものを C1 の PDF と比べるときは、`sh Test/c1trace/replay.sh --baseline --pdf` を使う(`Test/c1trace/README.md` の「新しいエンジンの PDF を比べる」)。
- シナリオの実行は `Test/c1trace/run.sh` を使う。DB は `Test/dummy/Data.db`(架空のデータ)。
- 帳票クラスか comset を変えたら、FMKaiin をビルドし直してから、`build.sh` をやり直す。`build.sh` は comset をビルドしない(`BuildProjectReferences=false`)。テスト用のビルドに入る comset.dll は、製品の `FMKaiin/bin/Debug` にあるものの写しである(`build.sh` が写す)。FMKaiin をビルドし直さずに、帳票エンジン(comset の `Print`)の直しを確かめるときは、`build.sh` の後で、作業フォルダーの `bin` の comset.dll を、いまの `_Library` のソースからビルドしたものに入れ替えてから流す(製品の `bin/Debug` は変えない)。

## 注意

- 帳票に、実行した日で変わる内容があると、C1 の出力を残した日(2026-12-15)と違う日には、そこが合わなくなる。2026-12-16 に流したときは、04・05・10・16 の 4 本が、印字した日付だけ違った(_Library の `_All\doc\Print\07_試作の結果.md` の 15.2)。
- テスト用のビルドは、配らない。作業フォルダーは、リポジトリの外に置く。
