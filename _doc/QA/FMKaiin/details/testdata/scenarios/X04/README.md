# X04 配る形での動き — 流し方

配布用（Release）のビルドを、開発の PC の置き場（リポジトリの `_Library`・`bin\Debug`）に頼らずに起動する。結果の読み方は [X04.md](../../../runs/2026-12-29/cross/X04.md)。

## 準備

```sh
sh x04-prepare.sh <検査する版のツリーの根> <作業フォルダー>
```

- ツリーの根は、`Ishikai`・`_Library`・`_LibTools` がある所。[make-qa-build.sh](../../tools/make-qa-build.sh) を流したツリーを渡す（Excel を出した後に Excel を開く処理が、記録に替わっている）
- 作業フォルダーへツリーを写して、そこで Release をビルドする。元のツリーとリポジトリの `bin`・`obj`・`AssemblyInfo.cs` には書かない。ビルドの前の処理（`updateAppVersion.exe`）は、写しの `AssemblyInfo.cs` の版を書き換える
- `app` は、Release の出力に、git にある `FMKaiin/bin/Debug/system` を足したもの。インストーラー（`AppSetup.vdproj`）が入れるものと同じ組み合わせ。`app-nosys` は Release の出力だけ
- シナリオは、ツリーの写しの中の、検査の入口で流す。起動するフォルダーは、環境変数 `QA_SRC` で替える
- `Test/startup-test.ps1` の写しは [x04-tools.js](x04-tools.js) が作る。何を替えたかは、その中の説明にある

以下、`<P>` は `<作業フォルダー>/src/Ishikai/FMKaiin`、`<R>` は `<P>/_doc/QA/FMKaiin/details/testdata/tools/run-ui.sh`、`<S>` はこのフォルダーの写し（シナリオを置く所）。共通の環境変数（`QA_DB_DIR`・`QA_PYTHON`）は、検査の共通の指示のとおりに付ける。

## シナリオ

| もの | 中身 | 流し方 |
|---|---|---|
| [X04-rel.txt](X04-rel.txt) | ログイン画面の初期値（A-09）、主な画面、CSV・PDF・FB データ・Excel を 1 つずつ | `QA_SRC=<作業フォルダー>/app UITEST_WORK=… QA_SCENARIOS=<S> sh <R> X04-rel`。比べる Debug は、`QA_SRC` に検査用ビルドの `bin/Debug` を渡して同じシナリオを流す |
| [X04-compare.py](X04-compare.py) | 2 つの作業フォルダーの `out` を比べる。PDF は、作成日時と、帳票の「… 作成」の時刻を除いて、文字と絵を比べる | `<python> -I X04-compare.py <Release の作業フォルダー>/X04-rel <Debug の作業フォルダー>/X04-rel` |
| [X04-nosys.txt](X04-nosys.txt) | system フォルダーが無いときの扱い。いまの動き（QA-168、質問）を期待にしてある | `QA_SRC=<作業フォルダー>/app-nosys` で流す。いまの動きで err.log に書かれる失敗は、シナリオの `#errlog-ok` に書いてある |
| [X04-cwd.txt](X04-cwd.txt) | 作業フォルダーが実行ファイルの横でないときの起動。いまの動き（QA-167、質問）を期待にしてある | `X04_CWD=cwd QA_SRC=<作業フォルダー>/app` で流す。メッセージを閉じた後にアプリが終わるのは、いまの動き（シナリオの `#exit-ok`） |
| `X04-startup.ps1`（準備で作る） | `Test/startup-test.ps1` の写し。Release の FMKaiin.exe をプロセスとして起動する（A-04・A-05・J-01～J-03、X-cwd・X-nosys） | `<UITEST_WORK>/_driver/QaHidden.exe` から 32 ビットの PowerShell で、`-Work`（新しいフォルダー）・`-Src <作業フォルダー>/app`・`-Tree <P>`・`-DemoDb <qa-demo.db>` を渡す。`-Case` で 1 つだけ流せる |
| [X04-tpl-check.ps1](X04-tpl-check.ps1) | テンプレート DB の写しの、版と 0.4.0 の列の有無を読む | QaHidden から 32 ビットの PowerShell で、`-Db <Data.mdb の写し>`・`-AppConst <P>/FMKaiin/AppConst.cs` |

## 気をつけること

- `X04-startup.ps1` を QaHidden の中で流すと、題の無い小さな画面が 2 つ数えられ、その撮影で数分止まることがある。「メッセージは 1 回」の NG は、題が「エラー」の画面が 1 回出ていれば、道具のせいとみなす（Debug でも同じ）。前面の画面は見えないデスクトップでは読めない（A-04 の「前面」の NG）
- `X04-startup.ps1` の J-06・A-05・J-01 の期待値は、テンプレートの版が 0.3.0、アプリが 0.3.0 だったときのもの。いまの版での見方は X04.md
- `X04-startup.ps1` は FMKaiin.exe を直接起動する。ほかの担当の検査と並べると、二重起動の判定（A-04）がぶつかる
