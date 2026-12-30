# F035-reflect の出力を照らす。基本情報から取る値は新しい値。基本情報から取らない値（QA-092。仕様か決まっていない）は変わらないこと
import os, sys, re, zipfile
import pymupdf
o = os.path.join(sys.argv[1], 'out'); ok = True
def chk(cond, name, expect, actual):
    global ok
    if cond:
        print('ok ' + name)
    else:
        print('NG %s 期待 %s / 実際 %s' % (name, expect, actual)); ok = False
t = pymupdf.open(os.path.join(o, 'reflect-r015.pdf'))[0].get_text()
chk('：検証用の医師会' in t, '請求書の口座名義', '新しい名称（検証用の医師会）が出る', '出ていない')
chk('TEL:099-111-2222' in t and 'FAX:099-333-4444' in t, '請求書の電話と FAX', '新しい値（099-111-2222・099-333-4444）', '出ていない')
chk('横浜銀行' in t and '当座' in t and '0000012' in t, '請求書の振込先', '新しい振込元（横浜銀行・当座・0000012）', '出ていない')
chk('2026年12月分' in t, '請求書の題の年', '西暦（2026年12月分）', '出ていない')
t = pymupdf.open(os.path.join(o, 'reflect-iryo.pdf'))[0].get_text()
first = t.splitlines()[0] if t.splitlines() else ''
chk(first == '検証用の医師会', '医療機関一覧の見出し', '検証用の医師会', first)
h = open(os.path.join(o, 'reflect-fb.TXT'), 'rb').read().split(b'\r\n')[0].decode('cp932')
chk(len(h) == 120, 'FB のヘッダーの字数', '120', len(h))
chk(h[4:14] == '1234567890', 'FB の委託者コード', '1234567890', h[4:14])
chk(h[54:58] == '1225' and h[58:62] == '0138' and h[77:80] == '611', 'FB の引落日と取引銀行・支店', '1225・0138・611', '%s・%s・%s' % (h[54:58], h[58:62], h[77:80]))
chk(h[95:96] == '2' and h[96:103] == '0000012', 'FB の預金種目と口座番号', '2・0000012', '%s・%s' % (h[95:96], h[96:103]))
chk('ｹﾝｼｮｳ' not in h, 'FB の委託者名（QA-092）', '基本情報のフリガナを含まない', '含む')
z = zipfile.ZipFile(os.path.join(o, 'reflect-furikomi.xlsx'))
ss = z.read('xl/sharedStrings.xml').decode('utf-8')
chk('検証用の医師会' not in ss, '総合振込の依頼人（QA-092）', '基本情報の名称を含まない', '含む')
sys.exit(0 if ok else 1)
