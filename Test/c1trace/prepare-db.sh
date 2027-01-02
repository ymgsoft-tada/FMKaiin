#!/bin/sh
# Test/c1trace/run.sh が流すシナリオの DB を、作業フォルダーに用意する。
# 共通の検査の道具（qa-common スキルの tools/winforms/run-ui.sh）が、シナリオごとに呼ぶ（qa.config.json の db.prepare）。
#
# 使い方: sh prepare-db.sh <名前> <作業フォルダー> <検査する版のツリー> <流すビルドのフォルダー>
# 終了コード: 0 = 用意した、ほか = 失敗（1 行目が、わけ）
#
# シナリオの「#db 名前」に関係なく、いつも Test/dummy/Data.db（架空のデータ）を使う。
# 別のファイルを使うときは、環境変数 UITEST_DUMMY_DB に指定する。
HERE="$(cd "$(dirname "$0")" && pwd)"
WORK="$2"
DUMMY_DB="${UITEST_DUMMY_DB:-$HERE/../dummy/Data.db}"

if [ ! -f "$DUMMY_DB" ]; then
  echo "DB がありません: $DUMMY_DB（Test/make-dummy-db.ps1 で作ります）"
  exit 1
fi
cp "$DUMMY_DB" "$WORK/Data.db" || { echo "DB を写せませんでした: $DUMMY_DB"; exit 1; }
exit 0
