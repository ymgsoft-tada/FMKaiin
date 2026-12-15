// 描画の一覧から、ページごとのページ番号（「1/3」の形の文字）と、明細の行の数を取り出して、番号の並びを確かめる。
//
// 使い方: node drawlist-pagenumbers.js <描画の一覧> <明細の上の端 pt> <明細の下の端 pt> [--list]
//   例: node drawlist-pagenumbers.js t2.dl 95 540 --list
// 確かめること: まとまりの中で 1 から順に増え、最後（n = m）の次のページが 1 に戻る。合わない所を bad に数える。
// rows は、明細の範囲にある文字の、縦の位置の種類の数（見出しの行を含む）。ページが行で埋まっているかの目安にする。
// --list を付けると、全ページの「ページ 番号 rows」を表示する。
'use strict';
const fs = require('fs');
const [, , file, top, bottom, opt] = process.argv;
if (!file || !top || !bottom) { console.error('usage: node drawlist-pagenumbers.js <drawlist> <top> <bottom> [--list]'); process.exit(2); }
const pages = []; let cur = null;
for (const l of fs.readFileSync(file, 'utf8').split('\n')) {
  const p = l.split('\t');
  if (p[0] === 'P') { cur = { no: +p[1], nm: null, ys: new Set() }; pages.push(cur); continue; }
  if (!cur || p[0] !== 'T') continue;
  const m = /^\s*(\d+)\s*\/\s*(\d+)\s*$/.exec(p[5] || '');
  if (m) cur.nm = [+m[1], +m[2]];
  const y = +p[2];
  if (y > +top && y < +bottom) cur.ys.add(Math.round(y));
}
let none = 0, groups = 0, prev = null; const bad = [];
for (const pg of pages) {
  if (!pg.nm) { none++; prev = null; continue; }
  const [n, m] = pg.nm;
  if (n > m || n < 1) bad.push(`p${pg.no}:${n}/${m}`);
  if (prev && prev[0] < prev[1]) { if (n !== prev[0] + 1 || m !== prev[1]) bad.push(`p${pg.no}:${prev[0]}/${prev[1]}→${n}/${m}`); }
  else if (n !== 1) bad.push(`p${pg.no}:${prev ? prev[0] + '/' + prev[1] + '→' : ''}${n}/${m}`);
  if (n === 1) groups++;
  prev = pg.nm;
}
console.log(`pages=${pages.length} noNumber=${none} groups=${groups} bad=${bad.length} ${bad.slice(0, 10).join(' ')}`);
if (opt === '--list') for (const pg of pages) console.log(`p${pg.no}\t${pg.nm ? pg.nm[0] + '/' + pg.nm[1] : '(番号なし)'}\trows=${pg.ys.size}`);
