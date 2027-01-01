// 未解決の番号ごとに、当たる画面と帳票の数を数える（チェックリストの「直すと多くの画面が直るもの」の表と、
// 「対象」の欄の頭に出す数のもと）。読むだけで、何も書き換えない。
//
// 使い方: node qa-spread.js <details のフォルダー> <回のフォルダーの名前> [上から何件（既定 8）]
//   例:   node qa-spread.js _doc/QA/FMKaiin/details 2026-12-30-2
//
// 数え方:
//   - 回の forms/ と reports/ の 1 件ごとのファイルを読む。判定は 1 行めの「— NG」など、
//     番号は「指摘」の表の行（| [QA-001](…) | 不具合 | … の形）から取る
//   - 種類（不具合・要確認）と重大度と状態は、問題の台帳（issues.md）の表を正とする。未解決の番号だけを数える
//   - 「指摘」の表は、1 行に番号を 1 つだけ書く。同じ画面に 2 つの番号が当たるときは、行を分ける
//     （番号の欄に 2 つ以上並んだ行は数えず、「確かめること」に出す）
//   - 種類の欄が「不具合」「要確認」だけの行を数える。その画面・帳票では数えない行（害が出ない、見込み、
//     ほかの画面で数える、直った）は、「不具合（見込み）」のように、種類の欄に添え書きを付けて書く。
//     添え書きのある行は数えず、その数を表の下に出す
//   - 通しの検査（cross/）は数えない（画面と帳票の数に入れると、同じ画面を 2 度数えるため）
//   - 「直すと OK になる数」は、判定が NG の画面・帳票のうち、未解決の不具合が、上から n 件の中だけにあるものの数
//
// 出力（標準出力。Markdown）:
//   1. 「直すと多くの画面が直るもの」の表（不具合だけ。当たる数の多い順。同じ数なら重大度の重い順、番号の順）
//      「修正の記録」の列は空で出す。チェックリストの同じ番号の行から、状態と日付だけを写す
//   2. 番号ごとの数の一覧（不具合と要確認。「対象」の欄の頭に出す「画面 n・帳票 m」のもと）
'use strict';
const fs = require('fs');
const path = require('path');

const [detailsDir, runName, topArg] = process.argv.slice(2);
if (!detailsDir || !runName) {
  console.error('使い方: node qa-spread.js <details のフォルダー> <回のフォルダーの名前> [上から何件]');
  process.exit(2);
}
const topN = topArg ? parseInt(topArg, 10) : 8;
if (!(topN > 0)) { console.error('上から何件は、1 以上の数で書く'); process.exit(2); }

const cells = line => line.split('|').slice(1, -1).map(c => c.trim());

// 台帳: 番号 → 種類・重大度・状態・見出し
const issuesPath = path.join(detailsDir, 'issues.md');
const issues = new Map();
{
  const lines = fs.readFileSync(issuesPath, 'utf8').split('\n');
  let cols = null;
  for (const line of lines) {
    if (!line.startsWith('|')) { cols = null; continue; }
    const c = cells(line);
    if (c[0] === '番号') { cols = c; continue; }
    if (!cols || !/^QA-\d+$/.test(c[0])) continue;
    const get = name => c[cols.indexOf(name)];
    issues.set(c[0], { kind: get('種類'), sev: get('重大度'), state: get('状態'), title: c[c.length - 1] });
  }
}
if (issues.size === 0) { console.error('台帳の表が読めない: ' + issuesPath); process.exit(2); }

// 1 件ごとのファイル: 判定と、指摘の表の番号
const items = [];
const manyInRow = [];   // 番号の欄に 2 つ以上並んだ行
let noted = 0;          // 種類の欄に添え書きのある行（数えない）
for (const [dir, label] of [['forms', '画面'], ['reports', '帳票']]) {
  const d = path.join(detailsDir, 'runs', runName, dir);
  if (!fs.existsSync(d)) { console.error('フォルダーが無い: ' + d); process.exit(2); }
  for (const f of fs.readdirSync(d).filter(n => n.endsWith('.md')).sort()) {
    const text = fs.readFileSync(path.join(d, f), 'utf8');
    const first = text.split('\n')[0];
    // 判定の後ろの添え書き（「OK（変更した所だけ）」「OK（開くだけ）」「NG（決定済み・修正せずの番号だけ）」など）は、判定に含めない
    const m = first.match(/— (NG|OK（一部未検査）|OK|未検査)(?:（[^）]*）)?\s*$/);
    if (!m) { console.error('判定が読めない: ' + path.join(d, f)); process.exit(2); }
    const ids = new Set();
    for (const line of text.split('\n')) {
      if (!/^\| \[?QA-\d+/.test(line)) continue;
      const c = cells(line);
      if (c.length < 2 || !/^(不具合|要確認)/.test(c[1])) continue;
      const nums = c[0].match(/QA-\d+/g);
      if (new Set(nums).size > 1) { manyInRow.push(f + ': ' + [...new Set(nums)].join('・')); continue; }
      if (c[1] === '不具合' || c[1] === '要確認') ids.add(nums[0]);
      else noted++;
    }
    const unknown = [...ids].filter(i => !issues.has(i));
    if (unknown.length) { console.error('台帳に無い番号: ' + unknown.join('・') + '（' + f + '）'); process.exit(2); }
    const open = [...ids].filter(i => issues.get(i).state === '未解決');
    items.push({
      id: f.replace(/\.md$/, ''), label, verdict: m[1],
      defects: open.filter(i => issues.get(i).kind === '不具合'),
      asks: open.filter(i => issues.get(i).kind === '要確認'),
    });
  }
}

// 番号ごとの数
const count = new Map();
for (const it of items) {
  for (const i of [...it.defects, ...it.asks]) {
    if (!count.has(i)) count.set(i, { 画面: 0, 帳票: 0 });
    count.get(i)[it.label]++;
  }
}
const sevRank = { 重大: 0, 中: 1, 軽微: 2 };
const num = i => parseInt(i.slice(3), 10);
const total = i => count.get(i).画面 + count.get(i).帳票;
const defects = [...count.keys()].filter(i => issues.get(i).kind === '不具合')
  .sort((a, b) => total(b) - total(a)
    || (sevRank[issues.get(a).sev] ?? 9) - (sevRank[issues.get(b).sev] ?? 9)
    || num(a) - num(b));

const ng = items.filter(it => it.verdict === 'NG');
const ngForms = ng.filter(it => it.label === '画面').length;
const ngReports = ng.length - ngForms;
const noDefect = ng.filter(it => it.defects.length === 0).map(it => it.id);

console.log('## 直すと多くの画面が直るもの');
console.log('');
console.log(`NG は、画面 ${ngForms}・帳票 ${ngReports}。未解決の不具合は ${defects.length} 件（1 件ごとの結果に出てくるもの）。`);
console.log('');
console.log('| 順 | 番号 | 重大度 | 当たる画面 | 当たる帳票 | ここまで直すと OK になる数（画面・帳票） | 何が起きるか | 修正の記録 |');
console.log('|---|---|---|---|---|---|---|---|');
defects.slice(0, topN).forEach((i, n) => {
  const done = new Set(defects.slice(0, n + 1));
  const ok = ng.filter(it => it.defects.length && it.defects.every(x => done.has(x)));
  const okForms = ok.filter(it => it.label === '画面').length;
  console.log(`| ${n + 1} | ${i} | ${issues.get(i).sev} | ${count.get(i).画面} | ${count.get(i).帳票} | ${okForms}・${ok.length - okForms} | ${issues.get(i).title} | |`);
});
if (noDefect.length) {
  console.log('');
  console.log('確かめること: 判定が NG なのに、未解決の不具合の行が無いもの → ' + noDefect.join('・'));
}
if (manyInRow.length) {
  console.log('');
  console.log('確かめること: 番号の欄に 2 つ以上の番号が並んだ行（数えていない。行を分ける） → ' + manyInRow.join('、'));
}
console.log('');
console.log('種類の欄に添え書きがあって数えなかった行: ' + noted);

console.log('');
console.log('## 番号ごとの数（「対象」の欄の頭に出すもの）');
console.log('');
console.log('| 番号 | 種類 | 重大度 | 画面 | 帳票 |');
console.log('|---|---|---|---|---|');
for (const i of [...count.keys()].sort((a, b) => num(a) - num(b))) {
  console.log(`| ${i} | ${issues.get(i).kind} | ${issues.get(i).sev} | ${count.get(i).画面} | ${count.get(i).帳票} |`);
}
const none = [...issues.keys()].filter(i => issues.get(i).state === '未解決' && !count.has(i));
if (none.length) {
  console.log('');
  console.log('1 件ごとの結果に出てこない未解決の番号（通しの検査だけに出るものなど）: ' + none.join('・'));
}
