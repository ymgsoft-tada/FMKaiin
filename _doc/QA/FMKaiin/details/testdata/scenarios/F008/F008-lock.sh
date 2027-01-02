#!/bin/sh
# lock.sh <シナリオ名> <鍵の SQL> : シナリオの作業フォルダーの DB に、合図（result/lockon.png）で鍵をかけ、lockoff.png で外す（最長 300 秒）
# シナリオを流す前に、裏で動かしておく。作業フォルダーは <UITEST_WORK>/<シナリオ名>（tools/run-ui.sh が作るもの）
# 環境変数: UITEST_WORK（シナリオを流すときと同じもの）、QA_ROOT（検査する版のツリー Ishikai/FMKaiin。AppConst.cs のパスワードを読む）、
#   QA_JET（QaJet.exe。F020/QaJet.cs を csc でビルドしたもの）、QA_HIDDEN（QaHidden.exe。書かなければ <UITEST_WORK>/_driver/QaHidden.exe）
R="${UITEST_WORK:?UITEST_WORK を書いてください}/$1"
H="${QA_HIDDEN:-$UITEST_WORK/_driver/QaHidden.exe}"
J="${QA_JET:?QA_JET に QaJet.exe の場所を書いてください}"
PW="$(grep AppDBPassword "${QA_ROOT:?QA_ROOT に検査する版のツリーを書いてください}/FMKaiin/AppConst.cs" | sed 's/.*"\(.*\)".*/\1/')"
[ -n "$PW" ] || { echo "パスワードを AppConst.cs から読めません"; exit 2; }
"$H" "$J" lock "$(cygpath -w "$R/Data.db")" "$PW" "$(cygpath -w "$R/result/lockon.png")" "$(cygpath -w "$R/result/lockoff.png")" "$2" 300
