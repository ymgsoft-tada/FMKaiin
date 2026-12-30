import sys, re, pymupdf as fitz
for n in sys.argv[1:]:
    d = fitz.open(n); t = "\n".join(p.get_text() for p in d)
    print(n.split('/')[-1], "pages", len(d))
    print("  1桁の月:", sorted(set(re.findall(r"\d{4}年\d月(?!\d)", t)))[:8])
    print("  2桁の月:", sorted(set(re.findall(r"\d{4}年\d\d月", t)))[:8])
    lines = [l.strip() for l in t.splitlines()]
    print("  短いコード:", sorted(set(l for l in lines if re.fullmatch(r"\d{1,4}", l)))[:20])
    print("  5桁0埋め:", sorted(set(l for l in lines if re.fullmatch(r"0\d{4}", l)))[:10])
