"""R030-check.py（期待値 expected と、振込依頼書・納付書・総合振込・FB を突き合わせる）を、照らし（<ID>.check.py）から流す。

R030-check.py は「NG <確かめ> 期待 … 実際 …」を出し、最後に「NG <件数>」の行を出す。最後の行は件数なので、ここで「照合の NG <件数> 件」に書き換える
（道具が「NG」で始まる行を失敗の 1 件として数えるため）。
"""
import os
import re
import subprocess
import sys

HERE = os.path.dirname(os.path.abspath(__file__))


def run(work, sett):
    """R030-check.py を流して、(NG の行の並び, 出力の全部の行) を返す。最後の件数の行は外す。"""
    out = os.path.join(work, "out")
    r = subprocess.run([sys.executable, os.path.join(HERE, "R030-check.py"), sett, out], capture_output=True,
                       encoding="utf-8", errors="replace", env=dict(os.environ, PYTHONIOENCODING="utf-8"))
    lines = r.stdout.splitlines()
    if r.returncode != 0 or not lines or not re.match(r"^NG \d+$", lines[-1]):
        print(r.stdout)
        print(r.stderr)
        raise RuntimeError("R030-check.py が最後まで流れなかった")
    count = lines.pop()
    return [l for l in lines if l.startswith("NG ")], lines, count


def main(work, sett):
    ngs, lines, count = run(work, sett)
    for l in lines:
        print(l)
    print("照合の " + count + " 件")
    return 1 if ngs else 0
