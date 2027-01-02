#!/bin/sh
# シナリオの「#db 名前」の DB のうち、FMKaiin のツリーから作るものを、作業フォルダーに用意する。
# 共通の検査の道具（qa-common スキルの tools/winforms/run-ui.sh）が、シナリオごとに呼ぶ（../qa.config.json の db.prepare）。
#
# 使い方: sh prepare-db.sh <名前> <作業フォルダー> <検査する版のツリー> <流すビルドのフォルダー>
# 終了コード: 0 = 用意した、10 = この名前は知らない（呼んだ側が、QA_DB_DIR のファイルを探す）、ほか = 失敗（1 行目が、わけ）
#
#   demo   テンプレート DB（作業フォルダーの system/Data.mdb）に、架空データを入れる（ツリーの _doc/manual/tools/make-demo-db.ps1）
#   copy・dummy  開発用の Data.db（実データ）を使うものなので、検査では使わない
NAME="$1"
WORK="$2"
ROOT="$3"
PS32="/c/Windows/SysWOW64/WindowsPowerShell/v1.0/powershell.exe"

case "$NAME" in
  demo)
    cp "$WORK/system/Data.mdb" "$WORK/Data.db"
    "$PS32" -NoProfile -ExecutionPolicy Bypass -File "$(cygpath -w "$ROOT/_doc/manual/tools/make-demo-db.ps1")" -DbPath "$(cygpath -w "$WORK/Data.db")" > "$WORK/db.log" 2>&1
    if [ $? -ne 0 ]; then
      echo "架空データの投入に失敗しました"
      iconv -f CP932 -t UTF-8 "$WORK/db.log"
      exit 1
    fi
    ;;
  copy)
    echo "QA では #db copy（開発用の実データ）を使いません"
    exit 1
    ;;
  dummy)
    echo "QA では #db dummy（開発用の実データから作る DB）を使いません"
    exit 1
    ;;
  *)
    exit 10
    ;;
esac
exit 0
