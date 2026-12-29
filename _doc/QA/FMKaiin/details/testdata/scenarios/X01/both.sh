#!/bin/sh
# both.sh <シナリオ…>   枠を 1 回だけ取り、1.0.1 と 1.1.0 を続けて流す(枠の中で動くのは、いつも 1 本)
W=D:/temp/cc/claude/f9695674968b5f73/82bab010-d321-4caa-aafe-a52c3bfbb51b/scratchpad/qa
if [ -z "$QA_IN_SLOT" ]; then
  QA_IN_SLOT=1 exec $W/run/X01/_driver/QaHidden.exe --limit run "${QA_LANES:-2}" "$(cygpath -w /usr/bin/sh)" "$0" "$@"
fi
for v in v101 v110; do sh $W/scen/X01/go.sh $v "$@"; done
