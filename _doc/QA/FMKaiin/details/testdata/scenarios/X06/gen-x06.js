// X06 のシナリオを作る。node gen-x06.js  （このフォルダーに X06-*.txt を書く）
const fs = require("fs");
const path = require("path");
const here = __dirname;
if (!here) { throw new Error("フォルダーが分かりません"); }
// blocks 回、per 回ずつ繰り返し、そのたびに res
const rep = (blocks, per, cmd) => Array.from({ length: blocks }, () => `repeat ${per} ${cmd}\nres`).join("\n");
// extra は、題の次に置く先頭の行（期待値・#look など）。#look は、決まりの順（ふつうの行の後）に置く
// tool は流し方の行（要るときだけ）
const head = (title, t, extra, tool) => {
  const look = extra && extra.startsWith("#look");
  const lines = [`# ${title}`];
  if (extra && !look) lines.push(extra);
  if (tool) lines.push(tool);
  if (look) lines.push(extra);
  return lines.join("\n") + `\n#db qa-load\n#timeout ${t}\nlogin 1 mihon\nwait-long FormMain2 60\nres\n`;
};
const files = {
"X06-kaiin": head("X06-kaiin 会員データの一覧と入力画面の開閉（負荷用）", 3600, "#look 量を測るだけ。USER・GDI・ハンドル・メモリーが増え続けないかは、res の並びを人が見る（決まった上限の値が無い）") + `click navKaiin
${rep(4, 25, "click btnKaiin | wait-long FormKaiin2 60 | key F12 | wait-long FormMain2 60")}
click btnKaiin
wait-long FormKaiin2 60
select-row grid 0
res
${rep(8, 25, "key F3 | wait-long FormKaiin2_DlgEntry 60 | key F12 | wait-long FormKaiin2 60")}
`,
"X06-hiki": head("X06-hiki 引落データの一覧の開閉、編集画面の開閉、作り直し（負荷用）", 3600, "#   期待値: 量は res の並びを人が見る。作り直しを 40 回くり返した後も、2026/11 は 4,066 行・35,405,048 円（INV-02、expected/load/hikiotoshi_month.csv）") + `click navHikiotoshi
${rep(4, 25, "click btnHikiotoshi | wait-long FormHikiotoshi2 60 | key F12 | wait-long FormMain2 60")}
click btnHikiotoshi
wait-long FormHikiotoshi2 60
set iDateYM 2026/11/01
wait-long FormHikiotoshi2 60
select-row grid 5
res
${rep(6, 25, "select-row grid 5 | key F8 | wait-long FormHikiotoshi2_DlgEntry 60 | key F12 | wait-long FormHikiotoshi2 60")}
${rep(4, 10, "key F6 | msgbox Yes | msgbox OK | wait-long FormHikiotoshi2 120")}
must expect-value iTotalCost.Value 35405048
must expect-sql 4066 SELECT COUNT(*) FROM t_hikiotoshi WHERE Hiki_DateYM = #2026/11/01#
must expect-sql 35405048 SELECT SUM(Hiki_Cost) FROM t_hikiotoshi WHERE Hiki_DateYM = #2026/11/01#
`,
"X06-rep": head("X06-rep 帳票の条件の画面の開閉と、プレビューの開閉（負荷用）", 5400, "#look 量を測るだけ。USER・GDI・ハンドル・メモリーが増え続けないかは、res の並びを人が見る（決まった上限の値が無い）") + `click navHikiotoshi
${rep(4, 25, "click btnRepHikiotoshiKakunin | wait FormOutHikiotoshiKakunin2 | key F12 | wait FormMain2")}
click btnRepHikiotoshiKakunin
wait FormOutHikiotoshiKakunin2
set rdoTangetsu checked:true
set iTaishoYM 2026/11/01
res
${rep(4, 25, "key F9 | wait-long FormReportPreview2 120 | close | wait FormOutHikiotoshiKakunin2")}
key F12
wait FormMain2
click btnRepHikiMeisai
wait FormOutHikiotoshiKaiinMeisai2
set rdoTangetsu checked:true
set iTaishoYM 2026/11/01
${rep(2, 25, "key F9 | wait-long FormReportPreview2 120 | close | wait FormOutHikiotoshiKaiinMeisai2")}
key F12
wait FormMain2
click btnRepHikiIkaiShukei
wait FormOutHikiotoshiIkaiShukei2
set rdoTangetsu checked:true
set iTaishoYM 2026/11/01
${rep(2, 25, "key F9 | wait-long FormReportPreview2 120 | close | wait FormOutHikiotoshiIkaiShukei2")}
key F12
wait FormMain2
click btnRepHikiKozaShukei
wait FormOutHikiotoshiKozaShukei2
set rdoTangetsu checked:true
set iTaishoYM 2026/11/01
${rep(2, 25, "key F9 | wait-long FormReportPreview2 120 | close | wait FormOutHikiotoshiKozaShukei2")}
key F12
wait FormMain2
click navKaiin
click btnRepKaiinList
wait FormOutKaiinList2
${rep(2, 25, "key F9 | wait-long FormReportPreview2 120 | close | wait FormOutKaiinList2")}
key F12
wait FormMain2
`,
"X06-out": head("X06-out 出力と保存の画面: Excel と PDF の、上書き保存と取り消しを同じ回数（負荷用）", 7200, "#   期待値: 量は res の並びを人が見る。Excel と PDF のファイルができる") + `click navHikiotoshi
click btnXlsFurikomi
wait FormOutExcelFurikomi2
set iDateYM 2026/11/01
wait FormOutExcelFurikomi2
key F11
filedialog out\\x06-furikomi.xlsx
sleep 3000
wait FormOutExcelFurikomi2
expect-file out\\x06-furikomi.xlsx exists
res
# Excel の保存の画面を開いて取り消すだけ
${rep(4, 25, "key F11 | filedialog cancel | sleep 800 | wait FormOutExcelFurikomi2")}
# Excel を上書きで出力
${rep(4, 25, "key F11 | filedialog-over out\\x06-furikomi.xlsx Yes | sleep 3000 | wait FormOutExcelFurikomi2")}
expect-file out\\x06-furikomi.xlsx exists
key F12
wait FormMain2
click btnRepHikiotoshiKakunin
wait FormOutHikiotoshiKakunin2
set rdoTangetsu checked:true
set iTaishoYM 2026/11/01
key F9
wait-long FormReportPreview2 120
click btnSave
filedialog out\\x06-r014.pdf
wait-long FormReportPreview2 300
expect-file out\\x06-r014.pdf exists
res
# PDF の保存の画面を開いて取り消すだけ
${rep(4, 25, "click btnSave | filedialog cancel | sleep 800 | wait FormReportPreview2")}
# PDF を上書きで保存
${rep(4, 25, "click btnSave | filedialog-over out\\x06-r014.pdf Yes | wait-long FormReportPreview2 300")}
close
wait FormOutHikiotoshiKakunin2
key F12
wait FormMain2
`,
};
for (const [name, body] of Object.entries(files)) {
  fs.writeFileSync(path.join(here, name + ".txt"), body.replace(/\r/g, ""), "utf8");
}
console.log(Object.keys(files).join(" "));
