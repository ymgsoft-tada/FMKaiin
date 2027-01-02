#!/bin/sh
# 動作検証のシナリオ（Test/scenarios/<ID>.txt）を、検証用の作業フォルダーで実行する。
# 本体は、共通の検査の道具（qa-common スキルの tools/winforms/run-ui.sh）。ここは、開発用の設定（qa.config.json）を渡して、それを呼ぶだけ。
# 行うことの細かい所と、ほかの環境変数は、本体の先頭の説明。命令は、検査のシナリオ（_doc/QA/FMKaiin/details/testdata/scenarios）と同じものが使える。
#
# 使い方（Git Bash）:
#   sh Test/run-ui.sh A-01            指定したシナリオを実行する（複数指定できる）
#   sh Test/run-ui.sh                 すべてのシナリオを実行する
#
# 行うこと（シナリオごと）:
#   1. FMKaiin/bin/Debug を、作業フォルダー <作業フォルダー>/<ID> へ複製する（Data.db・backup・ログは除く）
#   2. 検証用の Data.db を用意する。シナリオの先頭の「#db」の行で選ぶ（用意するのは、検査の用意のスクリプトと、Test/prepare-db.sh）
#        #db demo   テンプレート DB（system/Data.mdb）に、架空データを入れる（既定。_doc/manual/tools/make-demo-db.ps1）
#        #db copy   開発用の Data.db をコピーする（件数の多い帳票・改ページ・処理時間の確認用。実データが入っている）
#        #db dummy  開発用の Data.db の個人の情報を、架空の値に置き換えた DB を使う（Test/dummy/Data.db。無ければ Test/make-dummy-db.ps1 で作る）
#                   件数・金額は開発用の DB と同じで、氏名・住所などが架空。帳票の出力を残すとき（R のシナリオ）に使う
#      制限時間は 180 秒。長いシナリオは、先頭に「#timeout 秒」の行を書く
#   3. 検査のドライバーをコンパイルして、作業フォルダーで実行する。画面は、利用者に見えない所（見えないデスクトップ）に出る
#   4. Test/scenarios/<ID>.check.py があれば、操作が通った後に実行する
#   結果は <作業フォルダー>/<ID>/result（result.log と画像）。
#
# 前提:
#   先に FMKaiin を Debug でビルドしてあること。
#   作業フォルダーは、既定で %TEMP%/FMKaiinUiTest。変えるときは、環境変数 UITEST_WORK にリポジトリの外のフォルダーを指定する。
#   「#db dummy」の DB は、既定で Test/dummy/Data.db。別のファイルを使うときは、環境変数 UITEST_DUMMY_DB に指定する。
#   C# コンパイラーの場所が違う場合は、環境変数 CSC に csc.exe のパスを指定する。
#   道具は、流すたびに、いまの共通の道具で作り直す（本体の QA_TOOLS_REFRESH）。同じ作業フォルダーで、2 つを同時に流さない。
#   作り直さないときは、QA_TOOLS_REFRESH= （空）を付ける。
#
# 注意:
#   開発用の Data.db と bin/Debug には書き込まない。
#   「#db copy」の作業フォルダーと結果には、実データが入る。リポジトリへ持ち込まないこと。検証が済んだら消すこと。
HERE="$(cd "$(dirname "$0")" && pwd)"
REAL="$(node "$HERE/../_doc/QA/FMKaiin/details/testdata/tools/qa-common.js" path winforms/run-ui.sh)" || exit 2
QA_CONFIG="$HERE/qa.config.json" QA_TOOLS_REFRESH="${QA_TOOLS_REFRESH-1}" exec sh "$REAL" "$@"
