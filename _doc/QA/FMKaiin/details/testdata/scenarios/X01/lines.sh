W=D:/temp/cc/claude/f9695674968b5f73/82bab010-d321-4caa-aafe-a52c3bfbb51b/scratchpad/qa
for f in $W/run/X01/v101/$1/out/*.pdf; do $W/py/Scripts/python -W ignore -X utf8 $W/scen/X01/tool/linecmp.py $f $W/run/X01/v110/$1/out/$(basename $f) 2>&1 | tail -4; done
