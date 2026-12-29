# F035-reflect の出力を照らす。基本情報から取る値は新しい値、固定の値（QA-092・QA-092）は変わらないこと
import os, sys, re, zipfile
import pymupdf
o = os.path.join(sys.argv[1], 'out'); ok = True
def chk(cond, msg):
    global ok
    print(('ok ' if cond else 'NG ') + msg); ok = ok and cond
t = pymupdf.open(os.path.join(o, 'reflect-r015.pdf'))[0].get_text()
chk('：検証用の医師会' in t, '請求書の口座名義が新しい名称')
chk('TEL:099-111-2222' in t and 'FAX:099-333-4444' in t, '請求書の電話と FAX が新しい値')
chk('横浜銀行' in t and '当座' in t and '0000012' in t, '請求書の振込先が新しい振込元（当座・7 桁に 0 埋め）')
chk('2026年12月分' in t, '日付表示を西暦にすると、請求書の題も西暦')
t = pymupdf.open(os.path.join(o, 'reflect-iryo.pdf'))[0].get_text()
chk(t.splitlines()[0] == '検証用の医師会', '医療機関一覧の見出しが新しい名称')
h = open(os.path.join(o, 'reflect-fb.TXT'), 'rb').read().split(b'\r\n')[0].decode('cp932')
chk(len(h) == 120, 'FB のヘッダーは 120 字')
chk(h[4:14] == '1234567890', 'FB の委託者コードが新しい振込元のもの')
chk(h[54:58] == '1225' and h[58:62] == '0138' and h[77:80] == '611', 'FB の引落日と、取引銀行・支店が新しい振込元')
chk(h[95:96] == '2' and h[96:103] == '0000012', 'FB の預金種目（当座）と口座番号')
chk('ｹﾝｼｮｳ' not in h, 'FB の委託者名は基本情報から取らない（QA-092）')
z = zipfile.ZipFile(os.path.join(o, 'reflect-furikomi.xlsx'))
ss = z.read('xl/sharedStrings.xml').decode('utf-8')
chk('検証用の医師会' not in ss, '総合振込の依頼人は基本情報から取らない（QA-092）')
sys.exit(0 if ok else 1)
