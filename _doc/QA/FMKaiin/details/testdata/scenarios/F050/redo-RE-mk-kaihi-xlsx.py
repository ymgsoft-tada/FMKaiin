# -*- coding: utf-8 -*-
"""FH: 旧データ移行（F050）の「会費（区分1）」の形の .xlsx を、架空の値で作る。Excel は使わない（zip を直に書く）。
  python mk-kaihi-xlsx.py <出力.xlsx> <会費区分 1|2> [先頭の会費コード（既定 99001）] [special（サロゲートの字の名称の行を足す）|ng（改行の名称、名称なしと改行の口座名義の行、コードの重なった予備行を足す）|noname（コードだけで名称の無い行を足す）|long（255 字を超える名称・口座名義の行を足す）|max（ちょうど 255 字の名称・口座名義の行を足す）|-] [足す行の数（負荷用）]
  RE: FH の写しに、先頭のコードと special を足した
  redo-RE-K13-*・redo-RE-K36-kyu が使うファイルの引数（2026-12-29 の記録の読み込んだ行数・コードから）:
    re-kaihi1.xlsx 1 99001 special ／ re-kaihi1-ng.xlsx 1 99001 ng ／ re-kaihi1-noname.xlsx 1 99021 noname ／ re-kaihi2.xlsx 2 99101 ／ re-kaihi1b.xlsx 1 99011 ／ re-kaihi2-many.xlsx 2 70001 - 1100
  F050-nagai が使うファイルの引数: nagai-kaihi-long.xlsx 1 99201 long ／ nagai-kaihi-max.xlsx 1 99211 max
形の根拠: AppExcelImportKaihi（表の上に「会費区分ｺｰﾄﾞ」、次の行に値。見出しは 会費ｺｰﾄﾞ・会費名称・１月～１２月・合計・iFAXｸﾞﾙｰﾌﾟ）。
"""
import sys, zipfile
from xml.sax.saxutils import escape
OUT, TYPE = sys.argv[1], sys.argv[2]
BASE = int(sys.argv[3]) if len(sys.argv) > 3 else 99001
KIND = sys.argv[4] if len(sys.argv) > 4 else "-"
MANY = int(sys.argv[5]) if len(sys.argv) > 5 else 0
if not OUT or TYPE not in ('1', '2') or KIND not in ('special', 'ng', 'noname', 'long', 'max', '-'):
    sys.exit('引数が正しくありません')
months = ['１月', '２月', '３月', '４月', '５月', '６月', '７月', '８月', '９月', '１０月', '１１月', '１２月']
head = ['会費ｺｰﾄﾞ', '会費名称'] + months + ['合計', 'iFAXｸﾞﾙｰﾌﾟ']
rows = [['会費区分ｺｰﾄﾞ'], [TYPE], head,
        [str(BASE), '検査の会費甲'] + ['1000'] * 12 + ['12000', ''],
        [str(BASE + 1), '検査の会費乙'] + ['500'] * 6 + [''] * 6 + ['9999', '0']]
if KIND == 'special':
    rows.append([str(BASE + 2), '検査の会費\U00020BB7'] + ['300'] * 12 + ['3600', ''])
if KIND == 'ng':                                    # 画面では登録できない値（QA-105）。誤りの行は 3 件（3 つめは、コードの重なった予備行）
    head += ['銀行ｺｰﾄﾞ', '支店ｺｰﾄﾞ', '口座区分', '口座番号', '口座名義']
    rows.append([str(BASE + 2), '改行の\n会費'] + ['300'] * 12 + ['3600', ''])
    rows.append([str(BASE + 3), ''] + ['300'] * 12 + ['3600', '', '138', '611', '1', '1000002', 'ｶｲ\nｷﾞｮｳ'])
    rows += [[str(BASE + 4)], [str(BASE + 4)]]
if KIND == 'noname':                                # 名称の無い行。月額も口座も無い（コードだけの予備行）ので、件数を知らせて、移行は続ける
    rows.append([str(BASE + 2), ''] + [''] * 12 + ['0', '0'])
if KIND in ('long', 'max'):                         # DB の列の長さ（255 字）を超える値と、ちょうどの値（QA-184）。long の誤りの行は 3 件
    head += ['銀行ｺｰﾄﾞ', '支店ｺｰﾄﾞ', '口座区分', '口座番号', '口座名義']
    n = 256 if KIND == 'long' else 255
    rows.append([str(BASE + 2), '名' * (n - 1) + '終'] + ['300'] * 12 + ['3600', '', '138', '611', '1', '1000002', 'ﾒ' * (n - 1) + 'ﾝ'])
    if KIND == 'long':
        rows.append([str(BASE + 3), '口座の会費'] + ['300'] * 12 + ['3600', '', '138', '611', '1', '1000002', 'ﾒ' * 300])
        rows.append([str(BASE + 4), '番号の会費'] + ['300'] * 12 + ['3600', '', '138', '611', '1', '9' * 300, 'ﾒｲｷﾞ'])
    rows.append([str(BASE + 5), '口座なしの会費'] + ['300'] * 12 + ['3600', '', '', '', '', '9' * 300, 'ﾒ' * 300])     # 口座が無いので、口座の列は登録に使わない
for i in range(MANY):
    rows.append([str(BASE + 10 + i), "負荷の会費%04d" % i] + [str(100 + i % 900)] * 12 + [str((100 + i % 900) * 12), ""])
def col(i):
    s = ''
    i += 1
    while i:
        i, r = divmod(i - 1, 26)
        s = chr(65 + r) + s
    return s
xml = ['<?xml version="1.0" encoding="UTF-8" standalone="yes"?><worksheet xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main"><sheetData>']
for r, vals in enumerate(rows, 1):
    xml.append('<row r="%d">' % r)
    for c, v in enumerate(vals):
        if v != '':
            xml.append('<c r="%s%d" t="inlineStr"><is><t>%s</t></is></c>' % (col(c), r, escape(v)))
    xml.append('</row>')
xml.append('</sheetData></worksheet>')
with zipfile.ZipFile(OUT, 'w', zipfile.ZIP_DEFLATED) as z:
    z.writestr('[Content_Types].xml', '<?xml version="1.0" encoding="UTF-8" standalone="yes"?><Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types"><Default Extension="rels" ContentType="application/vnd.openxmlformats-package.relationships+xml"/><Default Extension="xml" ContentType="application/xml"/><Override PartName="/xl/workbook.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml"/><Override PartName="/xl/worksheets/sheet1.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml"/></Types>')
    z.writestr('_rels/.rels', '<?xml version="1.0" encoding="UTF-8" standalone="yes"?><Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships"><Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument" Target="xl/workbook.xml"/></Relationships>')
    z.writestr('xl/workbook.xml', '<?xml version="1.0" encoding="UTF-8" standalone="yes"?><workbook xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main" xmlns:r="http://schemas.openxmlformats.org/officeDocument/2006/relationships"><sheets><sheet name="Sheet1" sheetId="1" r:id="rId1"/></sheets></workbook>')
    z.writestr('xl/_rels/workbook.xml.rels', '<?xml version="1.0" encoding="UTF-8" standalone="yes"?><Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships"><Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet" Target="worksheets/sheet1.xml"/></Relationships>')
    z.writestr('xl/worksheets/sheet1.xml', ''.join(xml))
print('ok', OUT)
