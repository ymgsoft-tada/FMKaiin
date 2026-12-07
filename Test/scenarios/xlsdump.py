# G（Excel 出力）の check.py から使う。Test/xls-dump.ps1 で Excel のファイルを JSON にして読み込む。
#
#   import xlsdump
#   book = xlsdump.load(<Excel のファイル>)        # 開けなければ RuntimeError
#   sh = book.sheet("振込依頼書")
#   sh.value("H5")  sh.text("H5")  sh.formula("X5")  sh.print_area  sh.validations  sh.hidden_columns
import json
import os
import subprocess

HERE = os.path.dirname(os.path.abspath(__file__))
DUMP = os.path.join(HERE, "..", "xls-dump.ps1")


class Sheet:
    def __init__(self, d):
        self.name = d["name"]
        self.visible = d["visible"]
        self.print_area = d["printArea"]
        self.used_range = d["usedRange"]
        self.cells = d["cells"] or {}
        self.validations = d["validations"] or []
        self.hidden_rows = d["hiddenRows"] or []
        self.hidden_columns = d["hiddenColumns"] or []

    def value(self, addr):
        c = self.cells.get(addr)
        return None if c is None else c.get("v")

    def text(self, addr):
        c = self.cells.get(addr)
        return "" if c is None else c.get("t", "")

    def formula(self, addr):
        c = self.cells.get(addr)
        return None if c is None else c.get("f")


class Book:
    def __init__(self, d):
        self.file = d["file"]
        self.sheets = [Sheet(s) for s in d["sheets"]]

    def names(self):
        return [s.name for s in self.sheets]

    def sheet(self, name):
        for s in self.sheets:
            if s.name == name:
                return s
        raise KeyError("シートがありません: " + name)


def load(path):
    out = path + ".json"
    subprocess.run(
        ["powershell", "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", DUMP, path, out],
        stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL, timeout=300,
    )
    if not os.path.exists(out):
        raise RuntimeError("JSON ができませんでした: " + out)
    d = json.load(open(out, encoding="utf-8"))
    if "error" in d:
        raise RuntimeError(d["error"])
    return Book(d)


def col_name(n):
    """1 始まりの列番号を列名にする（1 → A、24 → X）"""
    s = ""
    while n > 0:
        n, m = divmod(n - 1, 26)
        s = chr(65 + m) + s
    return s
