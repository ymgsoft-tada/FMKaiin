// 人が書く文書（チェックリスト.md・チェックリスト（済み）.md・手で確認して欲しいもの.md）の、人が書いた欄が、
// 検査の側の更新で消えたり変わったりしていないかを確かめる。
//
// 使い方:
//   node qa-human-fields.js snapshot <人が読む文書のフォルダー> <控えのファイル（JSON）>
//       文書を直す「前」に流す。人が書く欄のうち、中身のある欄を控える。控えは、リポジトリの外に置く。
//   node qa-human-fields.js verify <人が読む文書のフォルダー> <控えのファイル（JSON）>
//       文書を直した「後」に流す。控えた欄を 1 つずつ探して比べ、違いを並べる。
//
// 人が書く欄（表の見出しの名前で決める）:
//   変えてはいけない欄: 修正方針、決めたこと、結果、日付、メモ…、当たる人数
//       1 字でも変わるか、行ごと無くなると、終了コード 1 で終わる（空だった欄に書き足すのは、数えない）
//   検査の側も書く欄: 重大度、修正の記録
//       変わったものを「確かめる」として並べる（終了コードは 0）。直した人は、1 つずつ、決まりに合う直しかを見る
//       （修正の記録は、確認待ち → OK・NG、「再発なし」の書き足しだけ。重大度は、人が変えた値を検査の案に戻さない）
// 行の探し方:
//   番号の欄に QA-xxx のある行は、その番号で探す（3 つの文書のどこへ移っていてもよい。済みの文書へ移した行も見つかる）
//   それ以外の行は、表のすぐ上の見出しと、人が書く欄でない初めの欄の中身（無ければ、表の中の何行めか）で探す。
//   見出しや、その欄の中身を変えると「行が無い」になる。変えるときは、人が書いた欄をそのまま持って行き、返事でそう伝える
const fs = require('fs');
const path = require('path');

const FILES = ['チェックリスト.md', 'チェックリスト（済み）.md', '手で確認して欲しいもの.md'];
const STRICT = ['修正方針', '決めたこと', '結果', '日付', 'メモ', '当たる人数'];
const SOFT = ['重大度', '修正の記録'];

function kind(header) {
  if (STRICT.some(n => header.startsWith(n))) return 'strict';
  if (SOFT.some(n => header.startsWith(n))) return 'soft';
  return null;
}

function cells(line) {
  const parts = line.trim().replace(/\\\|/g, '\u0000').split('|').map(c => c.replace(/\u0000/g, '\\|').trim());
  return parts.slice(1, parts.length - 1);
}

// 文書の中の表を読み、人が書く欄を { 行の鍵, 欄の名前, 種類, 中身, 文書 } の形で返す
function read(dir) {
  const out = [];
  for (const name of FILES) {
    const file = path.join(dir, name);
    if (!fs.existsSync(file)) continue;
    const lines = fs.readFileSync(file, 'utf8').split('\n');
    let heading = '';
    for (let i = 0; i < lines.length; i++) {
      const line = lines[i].replace(/\r$/, '');
      const h = /^#{1,6}\s+(.*)$/.exec(line);
      if (h) { heading = h[1].trim(); continue; }
      // 表の始まり: 見出しの行と、その次の区切りの行
      if (!line.startsWith('|') || i + 1 >= lines.length || !/^\|\s*:?-{3,}/.test(lines[i + 1])) continue;
      const headers = cells(line);
      const kinds = headers.map(kind);
      const numCol = headers.indexOf('番号');
      const keyCol = kinds.findIndex(k => k === null);
      let row = 0;
      for (i += 2; i < lines.length && lines[i].startsWith('|'); i++) {
        row++;
        if (!kinds.some(k => k)) continue;
        const c = cells(lines[i].replace(/\r$/, ''));
        const qa = numCol >= 0 ? /QA-\d+/.exec(c[numCol] || '') : null;
        const key = qa ? qa[0] : heading + ' / ' + (keyCol >= 0 ? c[keyCol] : '行 ' + row);
        kinds.forEach((k, j) => {
          if (k && c[j]) out.push({ key, column: headers[j], kind: k, value: c[j], file: name, byNumber: !!qa });
        });
      }
      i--;
    }
  }
  return out;
}

const [mode, dir, snap] = process.argv.slice(2);
if (!['snapshot', 'verify'].includes(mode) || !dir || !snap) {
  console.error('使い方: node qa-human-fields.js snapshot|verify <人が読む文書のフォルダー> <控えのファイル>');
  process.exit(2);
}

if (mode === 'snapshot') {
  const now = read(dir);
  fs.writeFileSync(snap, JSON.stringify(now, null, 1));
  const strict = now.filter(e => e.kind === 'strict').length;
  console.log(`控えました: 変えてはいけない欄 ${strict}、検査の側も書く欄 ${now.length - strict}`);
  process.exit(0);
}

const before = JSON.parse(fs.readFileSync(snap, 'utf8'));
const now = read(dir);
// 番号で探す行は、どの文書にあってもよい。それ以外は、同じ文書の中で探す
const find = e => now.filter(n => n.key === e.key && n.column === e.column && (e.byNumber || n.file === e.file));
let bad = 0, soft = 0, same = 0;
for (const e of before) {
  const hit = find(e);
  const where = `${e.file} の ${e.key} の「${e.column}」`;
  if (hit.some(n => n.value === e.value)) { same++; continue; }
  if (e.kind === 'soft') {
    soft++;
    console.log(`確かめる: ${where}\n    前: ${e.value}\n    後: ${hit.length ? hit.map(n => n.value + '（' + n.file + '）').join(' ／ ') : '（行か欄が無い）'}`);
  } else {
    bad++;
    console.log(`誤り: ${where} が${hit.length ? '変わった' : '無い（行か欄が無い）'}\n    前: ${e.value}${hit.length ? '\n    後: ' + hit.map(n => n.value + '（' + n.file + '）').join(' ／ ') : ''}`);
  }
}
console.log(`同じ ${same}、確かめる ${soft}、誤り ${bad}`);
process.exit(bad ? 1 : 0);
