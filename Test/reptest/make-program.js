// 起動の処理（Program.cs）の写しから、帳票のフォントを置き換える設定と、保存してある余白設定を当てる設定を外す。製品のファイルは変えない。
//
// 使い方: node make-program.js <元の Program.cs> <書き出す先>
//
// 外す理由: 製品は、起動のときに、帳票のフォントを BIZ UD のフォントに置き換える（RepFontSubstitution.UseBizUd）。
//   比べる相手（Test/baseline/C1 の、C1 の出力）は、定義のとおりのフォント（ＭＳ ゴシックなど）で作ってある。
//   置き換えたままだと、縦の位置が少し動き、MS UI Gothic の項目は横の位置も動くので、数値で比べられない。
//   テスト用のビルドは、定義のとおりのフォントで動かす。
'use strict';
const fs = require('fs');

const [src, dst] = process.argv.slice(2);
if (!src || !dst) { console.error('usage: node make-program.js <Program.cs> <out>'); process.exit(2); }

let s = fs.readFileSync(src, 'utf8');
const anchor = 'ComponentPrint.RepFontSubstitution.UseBizUd();';
if (s.split(anchor).length !== 2) {
  console.error('外す行が見つかりません（Program.cs の、帳票のフォントの設定が変わっています）: ' + anchor);
  process.exit(1);
}
s = s.replace(anchor, () => '// （テスト用のビルド）帳票のフォントは置き換えない');

// 保存してある余白設定（印字の位置の調整）を当てる設定も外す。
// 比べる相手（C1 の出力）は、印字の位置を動かさずに作ってある。この PC に保存してある値で位置が動くと、数値で比べられない。
const marginAnchor = 'ComponentPrint.RepReportInfo.MarginProvider = AppReportMargin.Load;';
if (s.split(marginAnchor).length !== 2) {
  console.error('外す行が見つかりません（Program.cs の、帳票の余白設定を当てる設定が変わっています）: ' + marginAnchor);
  process.exit(1);
}
s = s.replace(marginAnchor, () => '// （テスト用のビルド）保存してある余白設定は当てない');
fs.writeFileSync(dst, s, 'utf8');
