# redo-RE-K37-atena20a: 負荷用の 20 面 A を、R018 の照合（chkatena）で照らす。条件（.cases.json）とシナリオは、このフォルダーのものを読ませる。引数は作業フォルダー
import os, sys
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, "..", "R018"))
import chkatena
chkatena.HERE = HERE
sys.exit(chkatena.run(sys.argv[1], "redo-RE-K37-atena20a").finish())
