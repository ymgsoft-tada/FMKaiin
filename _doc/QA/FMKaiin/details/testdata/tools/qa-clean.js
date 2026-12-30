// 検査の作業フォルダーを、外へ出ない形で消す。
//
// 作業フォルダーの中に、外を指すリンク（ジャンクション・シンボリックリンク）があると、中身ごと消す命令は、
// リンクの先まで消すことがある。この道具は、リンクをたどらず、リンクそのものだけを外す。
// 根の外・リポジトリの中・リンクを通る道は、消さずに止まる。
//
// 使い方:
//   node qa-clean.js <作業の根> <消すもの> [<消すもの> …]
//       消さずに、消えるものを並べる（ファイルの数・大きさ・リンクとその先）。
//   node qa-clean.js <作業の根> --links <消すもの> [<消すもの> …]
//       リンクだけを外す。ファイルとフォルダーは残す。
//   node qa-clean.js <作業の根> --do <消すもの> [<消すもの> …]
//       消す。終わりに、残っていないことを確かめる。
// <消すもの> は、<作業の根> の中のファイルかフォルダー（根そのものは消せない）。
// 相対パスで書くと、<作業の根> からではなく、いまのフォルダーからの道として読む。取り違えないよう、絶対パスで渡す。
// 終了コード: 0 = できた、1 = 消し残りがある、2 = 使い方の誤りか、消してはいけない所。
const fs = require('fs');
const path = require('path');

const args = process.argv.slice(2);
const root = args.shift();
let mode = 'list';
if (args[0] === '--do') { mode = 'do'; args.shift(); }
else if (args[0] === '--links') { mode = 'links'; args.shift(); }
if (!root || args.length === 0) {
  console.error('使い方: node qa-clean.js <作業の根> [--links|--do] <消すもの> [<消すもの> …]');
  process.exit(2);
}

function stop(message) { console.error('止めました: ' + message); process.exit(2); }
function lstat(p) { try { return fs.lstatSync(p); } catch (e) { return null; } }
function linkTarget(p) { try { return fs.readlinkSync(p); } catch (e) { return '（先を読めない）'; } }
function same(a, b) { return a.toLowerCase() === b.toLowerCase(); }

const rootAbs = path.resolve(root);
const rootStat = lstat(rootAbs);
if (!rootStat || !rootStat.isDirectory() || rootStat.isSymbolicLink()) stop('作業の根が、ふつうのフォルダーではない: ' + rootAbs);
if (same(path.parse(rootAbs).root, rootAbs)) stop('ドライブの根は、作業の根にできない: ' + rootAbs);
// 根そのものが、リンクを通った先でないこと（通っていると、根の中のつもりで別の所を消す）
if (!same(fs.realpathSync.native(rootAbs), rootAbs)) stop('作業の根が、リンクを通っている: ' + rootAbs + ' → ' + fs.realpathSync.native(rootAbs));
// リポジトリの中は消さない
for (let d = rootAbs; ; d = path.dirname(d)) {
  if (lstat(path.join(d, '.git'))) stop('作業の根が、リポジトリの中にある: ' + d);
  if (same(path.dirname(d), d)) break;
}

// 消すものが、根の中にあり、根からそこまでの道にリンクが無いことを確かめる
const targets = args.map(a => {
  const abs = path.resolve(a);
  const rel = path.relative(rootAbs, abs);
  if (rel === '' || rel.startsWith('..') || path.isAbsolute(rel)) stop('作業の根の外か、根そのもの: ' + abs);
  const parts = rel.split(path.sep);
  let p = rootAbs;
  for (let i = 0; i < parts.length - 1; i++) {
    p = path.join(p, parts[i]);
    const s = lstat(p);
    if (s && s.isSymbolicLink()) stop('途中にリンクがある: ' + p + ' → ' + linkTarget(p));
  }
  return abs;
});

const found = { files: 0, dirs: 0, bytes: 0, links: [] };
const failed = [];

// リンクはたどらない。リンクは、その場で数えるだけにする
function walk(p, visit) {
  const s = lstat(p);
  if (!s) return;
  if (s.isSymbolicLink()) { visit(p, 'link', s); return; }
  if (s.isDirectory()) {
    for (const name of fs.readdirSync(p)) walk(path.join(p, name), visit);
    visit(p, 'dir', s);
    return;
  }
  visit(p, 'file', s);
}

function writable(p) { try { fs.chmodSync(p, 0o666); } catch (e) { /* 次の消す処理の失敗で分かる */ } }

function unlinkLink(p) {
  // ジャンクションとフォルダーのリンクは rmdir、ファイルのリンクは unlink。どちらも、先には触れない
  try { fs.rmdirSync(p); return; } catch (e) { /* ファイルのリンクのとき */ }
  fs.unlinkSync(p);
}

function remove(p, kind) {
  try {
    if (kind === 'link') unlinkLink(p);
    else if (kind === 'dir') fs.rmdirSync(p);
    else {
      try { fs.unlinkSync(p); } catch (e) { writable(p); fs.unlinkSync(p); }
    }
  } catch (e) {
    failed.push(p + '（' + e.code + '）');
  }
}

for (const t of targets) {
  if (!lstat(t)) { console.log('無い: ' + t); continue; }
  walk(t, (p, kind, s) => {
    if (kind === 'link') found.links.push(p + ' → ' + linkTarget(p));
    else if (kind === 'dir') found.dirs++;
    else { found.files++; found.bytes += s.size; }
    if (mode === 'do' || (mode === 'links' && kind === 'link')) remove(p, kind);
  });
}

const mb = (found.bytes / 1024 / 1024).toFixed(1);
console.log(`ファイル ${found.files}（${mb} MB）、フォルダー ${found.dirs}、リンク ${found.links.length}`);
for (const l of found.links) console.log('  リンク: ' + l);
if (mode === 'list') { console.log('消していません。消すときは --do を付けます。'); process.exit(0); }

for (const f of failed) console.error('消せなかった: ' + f);
const left = [];
for (const t of targets) {
  if (mode === 'do') { if (lstat(t)) left.push(t); }
  else walk(t, (p, kind) => { if (kind === 'link') left.push(p); });
}
for (const l of left) console.error('残っている: ' + l);
const incomplete = failed.length || left.length;
if (incomplete) console.log(mode === 'do' ? '消し残りがあります（上の「消せなかった」「残っている」）。' : '外せなかったリンクがあります（上の「消せなかった」「残っている」）。');
else console.log(mode === 'do' ? '消しました。' : 'リンクを外しました。');
process.exit(incomplete ? 1 : 0);
