# R034 の CSV（out\kaiin*.csv）を、出力の直前に書き出した一覧の表（out\kaiin*-list.tsv）と突き合わせる
# 使い方: python F003-load.check.py <作業フォルダー>
# 違いは「NG <ファイル>: <確かめの名前> 期待 … / 実際 …」の形で出す（確かめの名前に、流すたびに変わる値を入れない）
import csv, os, re, sys

work = sys.argv[1]
ok = 0
ng = 0

def report(cond, msg, expected=None, actual=None):
    global ok, ng
    detail = '' if expected is None else ' 期待 %s / 実際 %s' % (expected, actual)
    if cond:
        ok += 1
        print('ok ' + msg + detail)
    else:
        ng += 1
        print('NG ' + msg + detail)

def read_tsv(path):
    # 行の終わりは LF だけ。備考の中の改行は CRLF のまま入っている
    lines = re.split(r'(?<!\r)\n', open(path, encoding='utf-8-sig', newline='').read())
    if lines and lines[-1] == '':
        lines.pop()
    head = lines[0].split('\t')
    return [dict(zip(head, line.split('\t'))) for line in lines[1:]]

def num(v):
    try:
        n = int(float(v))
    except ValueError:
        return ''
    return '' if n == 0 else str(n)

def text(v):
    return v.replace('\r', '').replace('\n', '').strip()

def memo(v):
    return v.replace('\r\n', ' ').replace('\r', ' ').replace('\n', ' ').strip()

def ym(v):
    return v[:7]

ident = lambda v: v
MAP = [
    ('会員CD', 'CD_Kaiin', lambda v: str(int(v))),
    ('氏名', 'Kaiin_Name', text), ('フリガナ', 'Kaiin_NameKana', text), ('旧氏名', 'Kaiin_NameOld', text),
    ('性別', 'Kaiin_Sex', num), ('生年月日', 'Kaiin_DateBirth', ident), ('在籍区分', 'Kaiin_TypeZaiseki', num),
    ('郵便番号', 'Kaiin_Post', text), ('住所1', 'Kaiin_Addr1', text), ('住所2', 'Kaiin_Addr2', text),
    ('電話番号', 'Kaiin_Tel1', text), ('携帯電話番号', 'Kaiin_Tel2', text), ('メール1', 'Kaiin_Mail1', text), ('メール2', 'Kaiin_Mail2', text),
    ('銀行コード', 'Kaiin_BankCode1', num), ('支店コード', 'Kaiin_BankShitenCode1', num), ('口座区分', 'Kaiin_BankKozaType1', num),
    ('口座番号', 'Kaiin_BankKozaNo1', text), ('口座名義', 'Kaiin_BankKozaName1', text),
    ('入会年月日', 'Kaiin_DateNyukai', ident), ('退会年月日', 'Kaiin_DateTaikai', ident),
    ('旧氏名フリガナ', 'Kaiin_NameKanaOld', text), ('FAX番号', 'Kaiin_Fax', text),
    ('医籍登録番号', 'Kaiin_IsekiTorokuNo', num), ('医籍登録年月日', 'Kaiin_DateIsekiToroku', ident),
    ('出身校', 'Kaiin_ShusshinKo', text), ('卒業年月', 'Kaiin_DateSotsugyo', ym), ('出身校(大学院)', 'Kaiin_ShusshinIn', text),
    ('修了年月', 'Kaiin_DateShuryo', ym), ('学位取得年月', 'Kaiin_DateShutokuGakui', ym),
    ('申請年月日', 'Kaiin_DateShinsei', ident), ('承認日', 'Kaiin_DateShonin', ident), ('登録日', 'Kaiin_DateToroku', ident),
    ('退会事由メモ', 'Kaiin_TaikaiEtcmemo', text), ('指定医その他', 'Kaiin_ShiteiiEtc', text),
    ('口座2銀行コード', 'Kaiin_BankCode2', num), ('口座2支店コード', 'Kaiin_BankShitenCode2', num), ('口座2口座区分', 'Kaiin_BankKozaType2', num),
    ('口座2口座番号', 'Kaiin_BankKozaNo2', text), ('口座2口座名義', 'Kaiin_BankKozaName2', text),
    ('口座3銀行コード', 'Kaiin_BankCode3', num), ('口座3支店コード', 'Kaiin_BankShitenCode3', num), ('口座3口座区分', 'Kaiin_BankKozaType3', num),
    ('口座3口座番号', 'Kaiin_BankKozaNo3', text), ('口座3口座名義', 'Kaiin_BankKozaName3', text),
    ('文書送付先', 'Kaiin_BunshoSofusaki', lambda v: {'true': '施設', 'false': '自宅'}.get(v, '')),
    ('FAX送付先', 'Kaiin_FaxSofusaki', lambda v: {'true': '施設', 'false': '自宅'}.get(v, '')),
    ('月別会費内訳', 'Kaiin_KaihiUchiwake', lambda v: {'true': '不要', 'false': '必要'}.get(v, '')),
    ('自宅住所掲載', 'Kaiin_JushoKeisai', lambda v: {'true': '可', 'false': '不可'}.get(v, '')),
    ('備考', 'Kaiin_Memo', memo),
]

def check(csvpath, tsvpath):
    name = os.path.basename(csvpath)
    print('-- ' + name)
    raw = open(csvpath, 'rb').read()
    report(raw[:3] == b'\xef\xbb\xbf', name + ': UTF-8 の BOM が付いている')
    report(raw.count(b'\n') == raw.count(b'\r\n'), name + ': 行の終わりがすべて CRLF', raw.count(b'\n'), raw.count(b'\r\n'))
    csvrows = list(csv.reader(open(csvpath, encoding='utf-8-sig', newline='')))
    head = csvrows[0]
    body = csvrows[1:]
    report(len(head) == 87, name + ': 見出しの列の数', 87, len(head))
    report(all(len(r) == len(head) for r in body), name + ': どの行も見出しと同じ列の数', 0, sum(1 for r in body if len(r) != len(head)))
    lst = sorted(read_tsv(tsvpath), key=lambda r: int(r['CD_Kaiin']))
    report(len(body) == len(lst), name + ': 行の数が一覧の会員の数と同じ（INV-51）', len(lst), len(body))
    report([r[0] for r in body] == [str(int(r['CD_Kaiin'])) for r in lst], name + ': 並びが会員コードの順で、一覧と同じ会員')
    diff = 0
    for crow, drow in zip(body, lst):
        c = dict(zip(head, crow))
        for col, fld, f in MAP:
            exp = f(drow[fld])
            if c[col] != exp:
                diff += 1
                if diff <= 20:
                    print('   違い: 会員 %s の %s: CSV=%r 期待=%r' % (c['会員CD'], col, c[col][:60], exp[:60]))
    report(diff == 0, name + ': 会員の表から直接とる列が、表の値と同じ（違いの数）', 0, diff)

# out の kaiin*.csv ごとに、同じ名前の -list.tsv と突き合わせる（kaiin.csv なら kaiin-list.tsv）
out = os.path.join(work, 'out')
for name in sorted(os.listdir(out)):
    if name.startswith('kaiin') and name.endswith('.csv'):
        tsv = os.path.join(out, name[:-4] + '-list.tsv')
        if os.path.exists(tsv):
            check(os.path.join(out, name), tsv)
# 同じ条件で 2 回出したもの（kaiin.csv と kaiin-again.csv）は、中身が同じ
again = os.path.join(out, 'kaiin-again.csv')
if os.path.exists(again):
    report(open(again, 'rb').read() == open(os.path.join(out, 'kaiin.csv'), 'rb').read(), 'kaiin-again.csv: 同じ条件で 2 回出した CSV が、バイトまで同じ（D4）')
print('検査 %d 件、NG %d 件' % (ok + ng, ng))
sys.exit(1 if ng else 0)
