#!/bin/sh
# 本体は、共通の検査の道具（qa-common スキルの tools/core/qa-load.sh）。ここは、それを呼ぶだけ。使い方は、引数なしで流すと出る
REAL="$(node "$(dirname "$0")/qa-common.js" path core/qa-load.sh)" || exit 2
exec sh "$REAL" "$@"
