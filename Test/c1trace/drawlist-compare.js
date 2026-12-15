// 2 つの「描くものの一覧」を比べる。新しい帳票エンジンの出力が、C1 の出力と同じ位置になるかを、数値で確かめるために使う。
//
// 使い方:
//   node drawlist-compare.js <C1 の一覧> <新しいエンジンの一覧> [--tol <許す差 pt>] [--show <表示する件数>] [--mask-created] [--head <n>] [--tail <n>]
//
//   C1 の一覧は、pdf-drawlist.js が PDF から作ったもの。新しいエンジンの一覧は、RepReplay（RepDrawList）が書いたもの。
//   終了コードは、すべて合えば 0、合わないものがあれば 1。
//
// 比べ方:
//   線（L）・四角（R）: 位置・大きさ・太さ・色が、許す差の中で同じものを、1 対 1 で対応させる。
//   文字（T）: C1 は、1 つの項目の文字を、字の種類の変わり目で分けて出す（「医会」「コード」）。
//     そこで、エンジンの文字 1 つに対して、同じ基準線・同じ大きさで、左端が合う C1 の文字を探し、
//     その右に続く C1 の文字をつないで、全体が同じ文字になるかを見る。左端を比べるのは、先頭の 1 つだけ。
//     空白だけの違い（C1 が出さない空白）は、同じとみなす。
//     文字を見せる範囲（clip。枠からはみ出した分を切り取る四角）も、あるか無いかと位置を比べる。
//     ただし、大きさを枠に合わせた文字（エンジンの一覧の fit=1）は、枠にちょうど一杯で、はみ出す分が無い。
//     C1 は、その一部にだけ切り取りを付ける（内部の丸めしだい）ので、エンジンが切り取らないときは、C1 の有無を見ない（件数だけ表示する）。
//   フォントの名前は比べない（C1 の PDF では、埋め込み用の別の名前になるため）。
//   --mask-created を付けると、作った日時の文字（「2026/12/15 13:57 作成」の形）は、数字の違いを見ない
//   （別の時刻に実行した出力どうしを比べるとき）。位置と、数字のほかの文字は比べる。
//   --head・--tail を付けると、先頭の n ページと末尾の n ページだけを比べる（ページの多い帳票を、手早く確かめるとき）。
//   ページ数が同じかどうかは、いつも比べる。片方だけを付けたときは、付けなかったほうを 0 とする。
'use strict';
const fs = require('fs');

const args = process.argv.slice(2);
if (args.length < 2) { console.error('usage: node drawlist-compare.js <c1.dl> <engine.dl> [--tol 0.02] [--show 20]'); process.exit(2); }
let tol = 0.02, show = 20, maskCreated = false, head = -1, tail = -1;
for (let i = 2; i < args.length; i++) {
  if (args[i] === '--tol') tol = +args[++i];
  else if (args[i] === '--show') show = +args[++i];
  else if (args[i] === '--mask-created') maskCreated = true;
  else if (args[i] === '--head') head = +args[++i];
  else if (args[i] === '--tail') tail = +args[++i];
  else { console.error('分からない指定です: ' + args[i]); process.exit(2); }
}

function read(file) {
  const pages = [];
  let page = null;
  for (const line of fs.readFileSync(file, 'utf8').split('\n')) {
    if (line === '') continue;
    const c = line.replace(/\r$/, '').split('\t');
    if (c[0] === 'P') { page = { no: +c[1], w: +c[2], h: +c[3], T: [], L: [], R: [] }; pages.push(page); }
    else if (c[0] === 'T') {
      const color = (c.slice(6).find(v => v.startsWith('color=')) || 'color=0,0,0').slice(6);
      const clipText = c.slice(6).find(v => v.startsWith('clip='));
      const clip = clipText ? clipText.slice(5).split(',').map(Number) : null;
      const fit = c.slice(6).includes('fit=1');
      page.T.push({ x: +c[1], y: +c[2], size: +c[3], text: c[5], color, clip, fit, used: false, src: line });
    }
    else if (c[0] === 'L') {
      // 向きをそろえる（左上の端を先に）
      let x1 = +c[1], y1 = +c[2], x2 = +c[3], y2 = +c[4];
      if (x1 > x2 || (x1 === x2 && y1 > y2)) { [x1, x2] = [x2, x1]; [y1, y2] = [y2, y1]; }
      page.L.push({ v: [x1, y1, x2, y2, +c[5]], s: c[6] + ' ' + c[7], used: false, src: line });
    }
    else if (c[0] === 'R') page.R.push({ v: [+c[1], +c[2], +c[3], +c[4]], s: c[5] + ' ' + c[6], used: false, src: line });
    else if (page !== null) (page.other = page.other || []).push(line);
  }
  return pages;
}

const a = read(args[0]);   // C1
const b = read(args[1]);   // 新しいエンジン
const problems = [];
let maxDx = 0, maxDy = 0, nText = 0, nLine = 0, nRect = 0, nFitClip = 0;

function near(u, v) { return Math.abs(u - v) <= tol; }
function squash(s) { return s.replace(/[ 　]/g, ''); }
// 作った日時の文字かどうか
const createdRe = /^\d{4}\/\d{1,2}\/\d{1,2} \d{1,2}:\d{2} *作成$/;

if (a.length !== b.length) problems.push(`ページ数が違う: C1 = ${a.length}、エンジン = ${b.length}`);

// 比べるページ（--head・--tail が無ければ、すべて）
const pageCount = Math.min(a.length, b.length);
const limited = head >= 0 || tail >= 0;
const headN = Math.max(0, head), tailN = Math.max(0, tail);
function isTarget(p) { return !limited || p < headN || p >= pageCount - tailN; }
let nPage = 0;

for (let p = 0; p < pageCount; p++) {
  if (!isTarget(p)) continue;
  nPage++;
  const pa = a[p], pb = b[p];
  const at = (s) => `p${pa.no}: ${s}`;
  if (!near(pa.w, pb.w) || !near(pa.h, pb.h)) problems.push(at(`用紙の大きさが違う: C1 = ${pa.w}×${pa.h}、エンジン = ${pb.w}×${pb.h}`));
  if (pa.other) problems.push(at(`C1 の一覧に、比べられない行が ${pa.other.length} 行ある（${pa.other[0].slice(0, 40)} …）`));

  // 線・四角
  for (const kind of ['L', 'R']) {
    for (const e of pb[kind]) {
      const m = pa[kind].find(c => !c.used && c.s === e.s && c.v.every((v, i) => near(v, e.v[i])));
      if (m) { m.used = true; e.used = true; if (kind === 'L') nLine++; else nRect++; }
    }
    for (const e of pb[kind]) if (!e.used) problems.push(at('エンジンだけにある: ' + e.src));
    for (const c of pa[kind]) if (!c.used) problems.push(at('C1 だけにある: ' + c.src));
  }

  // 文字
  for (const e of pb.T) {
    // 作った日時の文字は、数字を同じ字に置き換えてから比べる（--mask-created のとき）
    const masked = maskCreated && createdRe.test(e.text.trim());
    const squash = masked ? (s) => s.replace(/[ 　]/g, '').replace(/\d/g, '#') : (s) => s.replace(/[ 　]/g, '');
    const want = squash(e.text);
    if (want === '') { e.used = true; continue; }
    // 同じ基準線・同じ大きさの C1 の文字を、左から順に
    const row = pa.T.filter(c => !c.used && near(c.y, e.y) && near(c.size, e.size) && c.color === e.color).sort((u, v) => u.x - v.x);
    const first = row.find(c => near(c.x, e.x) && want.startsWith(squash(c.text)) && squash(c.text) !== '');
    if (!first) continue;
    const chain = [first];
    let rest = want.slice(squash(first.text).length);
    let x = first.x;
    while (rest !== '') {
      const next = row.find(c => c.x > x && !chain.includes(c) && squash(c.text) !== '' && rest.startsWith(squash(c.text)));
      if (!next) break;
      chain.push(next);
      rest = rest.slice(squash(next.text).length);
      x = next.x;
    }
    if (rest !== '') continue;
    for (const c of chain) c.used = true;
    e.used = true;
    nText++;
    // 文字を見せる範囲（切り取り）。あるか無いかと、四角の位置を比べる
    for (const c of chain) {
      if (e.fit && e.clip === null) { if (c.clip !== null) nFitClip++; continue; }
      const same = (c.clip === null && e.clip === null) || (c.clip !== null && e.clip !== null && c.clip.every((v, i) => near(v, e.clip[i])));
      if (!same) { problems.push(at('切り取りが違う: ' + e.src + '\n      C1 の文字: ' + c.src)); break; }
    }
    maxDx = Math.max(maxDx, Math.abs(first.x - e.x));
    maxDy = Math.max(maxDy, Math.abs(first.y - e.y));
  }
  for (const e of pb.T) {
    if (e.used) continue;
    // 近くにある C1 の文字を添える（どれだけずれているかが分かるように）
    const want = squash(e.text);
    const cand = pa.T.filter(c => !c.used && squash(c.text) !== '' && want.startsWith(squash(c.text)))
      .sort((u, v) => (Math.abs(u.x - e.x) + Math.abs(u.y - e.y)) - (Math.abs(v.x - e.x) + Math.abs(v.y - e.y)))[0];
    problems.push(at('エンジンの文字が合わない: ' + e.src + (cand ? `\n      近い C1 の文字: ${cand.src}   (dx ${(e.x - cand.x).toFixed(3)}, dy ${(e.y - cand.y).toFixed(3)}, 大きさ ${e.size} / ${cand.size})` : '')));
  }
  for (const c of pa.T) if (!c.used && squash(c.text) !== '') problems.push(at('C1 だけにある文字: ' + c.src));
}

console.log(`比べたページ: ${nPage}${nPage < pageCount ? `（全 ${pageCount} ページのうち、先頭 ${headN}・末尾 ${tailN}）` : ''}   合ったもの: 文字 ${nText}、線 ${nLine}、四角 ${nRect}   許す差: ${tol} pt`);
if (nFitClip > 0) console.log(`大きさを枠に合わせた文字（ちょうど一杯で、はみ出す分が無い）に、C1 だけが切り取りを付けている所: ${nFitClip}（違いとして数えない）`);
console.log(`合った文字の、位置の差の最大: 横 ${maxDx.toFixed(4)} pt、縦 ${maxDy.toFixed(4)} pt`);
if (problems.length === 0) {
  console.log('結果: すべて合った');
  process.exit(0);
}
console.log(`結果: 合わないものが ${problems.length} 件`);
for (const s of problems.slice(0, show)) console.log('  ' + s);
if (problems.length > show) console.log(`  … ほか ${problems.length - show} 件（--show で件数を変えられる）`);
process.exit(1);
