#!/bin/sh
# 本体は、共通の検査の道具（qa-common スキルの tools/winforms/run-ui.sh）。ここは、このアプリの設定（../qa.config.json）を渡して、それを呼ぶだけ。
# 使い方と環境変数は、本体の先頭の説明
REAL="$(node "$(dirname "$0")/qa-common.js" path winforms/run-ui.sh)" || exit 2
QA_CONFIG="$(cd "$(dirname "$0")/.." && pwd)/qa.config.json" exec sh "$REAL" "$@"
