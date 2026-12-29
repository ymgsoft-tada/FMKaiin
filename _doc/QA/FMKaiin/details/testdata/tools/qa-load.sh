#!/bin/sh
# 検査の負荷の上限を、流している途中で変える。
#
# 使い方（Git Bash）:
#   sh qa-load.sh light          ふだんの上限（同時に 2 本、CPU 4 個）。利用者が PC を使っている間はこれ
#   sh qa-load.sh heavy          席を外している間の上限（同時に 6 本、CPU 16 個）。利用者の許しをもらってから
#   sh qa-load.sh pause          新しく始めない（動いているものは、最後まで動く）
#   sh qa-load.sh set <本> <CPU>  数を指定する
#   sh qa-load.sh show           いまの上限と、動いている数を見る
F="$(cygpath -u "$TEMP")/FMKaiinQaLimits.txt"
case "$1" in
  light) rm -f "$F" ;;
  heavy) echo "6 16" > "$F" ;;
  pause) echo "0 4" > "$F" ;;
  set)
    case "$2$3" in ''|*[!0-9]*) echo "数を 2 つ指定してください" >&2; exit 2 ;; esac
    [ -n "$3" ] || { echo "数を 2 つ指定してください" >&2; exit 2; }
    echo "$2 $3" > "$F" ;;
  show) ;;
  *) sed -n '2,9p' "$0"; exit 2 ;;
esac
echo "上限（本 CPU）: $(cat "$F" 2>/dev/null || echo "2 4")"
echo "動いているアプリ: $(tasklist | grep -c '^UiDriver.exe')"
