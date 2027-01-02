#!/bin/sh
# 開発用のシナリオ（Test/scenarios）の「#db 名前」の DB を、作業フォルダーに用意する。
# 共通の検査の道具（qa-common スキルの tools/winforms/run-ui.sh）が、シナリオごとに呼ぶ（qa.config.json の db.prepare）。
#
# 使い方: sh prepare-db.sh <名前> <作業フォルダー> <検査する版のツリー> <流すビルドのフォルダー>
# 終了コード: 0 = 用意した、10 = この名前は知らない、ほか = 失敗（1 行目が、わけ）
#
#   copy   開発用の Data.db（流すビルドのフォルダーのもの）をコピーする（件数の多い帳票・改ページ・処理時間の確認用。実データが入っている）
#   dummy  開発用の Data.db の個人の情報を、架空の値に置き換えた DB を使う（Test/dummy/Data.db。無ければ Test/make-dummy-db.ps1 で作る）。
#          件数・金額は開発用の DB と同じで、氏名・住所などが架空。帳票の出力を残すとき（R のシナリオ）に使う。
#          別のファイルを使うときは、環境変数 UITEST_DUMMY_DB に指定する
#   ほか（demo など）は、検査の用意（_doc/QA/FMKaiin/details/testdata/tools/prepare-db.sh）に任せる
#
# 注意:
#   開発用の Data.db と、流すビルドのフォルダーには書き込まない。
#   「#db copy」の作業フォルダーと結果には、実データが入る。リポジトリへ持ち込まないこと。検証が済んだら消すこと。
HERE="$(cd "$(dirname "$0")" && pwd)"
NAME="$1"
WORK="$2"
SRC="$4"
PS32="/c/Windows/SysWOW64/WindowsPowerShell/v1.0/powershell.exe"
DUMMY_DB="${UITEST_DUMMY_DB:-$HERE/dummy/Data.db}"

case "$NAME" in
  copy)
    cp "$SRC/Data.db" "$WORK/Data.db" || { echo "開発用の Data.db を写せませんでした: $SRC/Data.db"; exit 1; }
    ;;
  dummy)
    if [ ! -f "$DUMMY_DB" ]; then
      mkdir -p "$(dirname "$DUMMY_DB")"
      "$PS32" -NoProfile -ExecutionPolicy Bypass -File "$(cygpath -w "$HERE/make-dummy-db.ps1")" -Source "$(cygpath -w "$SRC/Data.db")" -Out "$(cygpath -w "$DUMMY_DB")" > "$WORK/db.log" 2>&1
      if [ $? -ne 0 ]; then
        echo "ダミーの DB を作れませんでした"
        iconv -f CP932 -t UTF-8 "$WORK/db.log"
        exit 1
      fi
    fi
    cp "$DUMMY_DB" "$WORK/Data.db" || { echo "ダミーの DB を写せませんでした: $DUMMY_DB"; exit 1; }
    ;;
  *)
    exec sh "$HERE/../_doc/QA/FMKaiin/details/testdata/tools/prepare-db.sh" "$@"
    ;;
esac
exit 0
