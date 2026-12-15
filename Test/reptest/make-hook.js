// プレビューの画面（FormReportPreview2.cs）の写しに、テスト用の処理を足す。製品のファイルは変えない。
//
// 使い方: node make-hook.js <元の FormReportPreview2.cs> <書き出す先>
//
// 足す処理: 「PDF 作成」で保存できたら、同じページの並びを「描くものの一覧」として、
//   環境変数 FMK_DL_DIR のフォルダーに書く（<連番>_<帳票の名前>.dl）。環境変数が無ければ、何もしない。
//   一覧は、C1 の出力と位置を数値で比べるために使う（run.sh）。
'use strict';
const fs = require('fs');

const [src, dst] = process.argv.slice(2);
if (!src || !dst) { console.error('usage: node make-hook.js <FormReportPreview2.cs> <out>'); process.exit(2); }

let s = fs.readFileSync(src, 'utf8');
const anchor = '            repInfo.SavePDF();';
if (s.split(anchor).length !== 2) {
  console.error('足す先の行が見つかりません（FormReportPreview2.cs の PDF 作成の処理が変わっています）: ' + anchor.trim());
  process.exit(1);
}
const eol = s.includes('\r\n') ? '\r\n' : '\n';
const hook = [
  '            if (repInfo.SavePDF() == true)',
  '            {',
  '                string dlDir = Environment.GetEnvironmentVariable("FMK_DL_DIR");',
  '                if (string.IsNullOrEmpty(dlDir) == false)',
  '                {',
  '                    System.IO.Directory.CreateDirectory(dlDir);',
  '                    int dlNo = System.IO.Directory.GetFiles(dlDir, "*.dl").Length + 1;',
  '                    RepDrawList.Save(System.IO.Path.Combine(dlDir, dlNo.ToString("000") + "_" + repInfo.Reportname + ".dl"), repInfo.Pages);',
  '                }',
  '            }',
].join(eol);
s = s.replace(anchor, () => hook);
fs.writeFileSync(dst, s, 'utf8');
