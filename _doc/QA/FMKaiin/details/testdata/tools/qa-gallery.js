// 画面と帳票の代表（1 件に 1 つずつ）を、流した結果から集めて、details の隣の ScreenShot と PDF に置き、一覧を作る。
// 決まりは decisions.md の D-26。撮るシナリオは scenarios/SHOT/ にある。
//
// 使い方: node qa-gallery.js <details のフォルダー> <検査した版> <結果のフォルダー> [<結果のフォルダー> …]
//   例:   node qa-gallery.js _doc/QA/FMKaiin/details 853f390 <UITEST_WORK>
//   結果のフォルダーは、流す道具の作業フォルダー（UITEST_WORK）。その下の SHOT- で始まるシナリオだけを見る
//
// 流すとき:
//   - DB はデモ用（#db qa-demo）だけを使う。実データの写った画像・PDF を残さないため
//   - 題の帯の色も写すため、環境変数 QA_CAPTURE_DWM=1 を付け、ほかの検査と重ねずに流す
//   - SHOT-04 は管理者でしか開けない画面なので、fill-su-password.ps1 で作った写しを流す
//   - Excel の帳票は、流した後に xlsx-pages.ps1 で PDF にして、もとの Excel と同じ out/ に同じ名前で置いてから集める
//
// 集めるもの（流した結果の中では、台帳 inventory.md の番号の名前）:
//   - 画像: <ID>/result/<番号>.png。1 つの画面に 2 枚以上要るときは <番号>_<何の画面か>.png（例: F004-2_情報2.png）
//   - 帳票: <ID>/out/<番号>.<拡張子>。PDF のほか、Excel・CSV・テキストの出力も PDF に置く
//   - 失敗したシナリオのもの、台帳に無い番号のものは、集めずに知らせる
//
// 置くときの名前: 番号を、台帳の画面名・帳票名に替える（例: F051.png → 印刷プレビュー.png、F004-2_情報2.png → 会員データ：訂正_情報2.png）。
//   - 名前の末尾の（…）は、外しても同じ種類のほかの名前と区別できるときだけ外す
//   - ファイル名に使えない文字は、全角に替える
//
// 同じ名前のファイルは上書きする（最新の回の分だけを残す）。消すことはしない。今回撮らなかった古いファイルと、
// 台帳の「対象」のうちまだ無いものは、画面に出し、一覧（ScreenShot/一覧.md）にも書く。
// 台帳の名前を変えると、前の名前のファイルが残る。どの名前にも合わないファイルとして知らせる。
// どちらのフォルダーも .gitignore に入れてあり、git には入らない。
'use strict';
const fs = require('fs');
const path = require('path');

const [detailsDir, version, ...works] = process.argv.slice(2);
if (!detailsDir || !version || works.length === 0) {
  console.error('使い方: node qa-gallery.js <details のフォルダー> <検査した版> <結果のフォルダー> [<結果のフォルダー> …]');
  process.exit(2);
}
const appDir = path.resolve(detailsDir, '..');
const shotDir = path.join(appDir, 'ScreenShot');
const pdfDir = path.join(appDir, 'PDF');
const IMAGE = /^(F\d+(?:-\d+)?)(?:_(.+))?\.png$/;
const OUTPUT = /^(R\d+(?:-\d+)?)(?:_(.+))?\.(pdf|xlsx|csv|txt)$/i;

/** 台帳の「対象」の行から、番号 → 名前を作る（並びは台帳のまま）。 */
function readInventory() {
  const names = new Map();
  for (const line of fs.readFileSync(path.join(detailsDir, 'inventory.md'), 'utf8').split(/\r?\n/)) {
    const cells = line.split('|').map(c => c.trim());
    if (/^[FR]\d+(-\d+)?$/.test(cells[1] || '') && cells[cells.length - 2] === '対象') names.set(cells[1], cells[2]);
  }
  if (names.size === 0) { console.error('台帳から「対象」の行を読めません'); process.exit(1); }
  return names;
}

/** 番号 → 置くときの名前（拡張子なし）を作る。 */
function makeFileNames(names) {
  const strip = name => name.replace(/（[^（）]*）$/, '');
  const wide = name => name.replace(/[\\/:*?"<>|_]/g, c => String.fromCharCode(c.charCodeAt(0) + 0xFEE0));
  const result = new Map();
  for (const [id, name] of names) {
    const same = [...names].filter(([other, n]) => other[0] === id[0] && strip(n) === strip(name));
    result.set(id, wide(same.length === 1 ? strip(name) : name));
  }
  for (const [id, name] of result) {
    const twin = [...result].find(([other, n]) => other !== id && other[0] === id[0] && n.toLowerCase() === name.toLowerCase());
    if (twin) { console.error('台帳の名前が重なっていて、ファイル名を分けられません: ' + id + ' と ' + twin[0] + '（' + name + '）'); process.exit(1); }
  }
  return result;
}

const list = dir => fs.existsSync(dir) ? fs.readdirSync(dir).sort() : [];
const names = readInventory();
const fileNames = makeFileNames(names);
const taken = new Set();
let problems = 0;
const warn = text => { console.log('確かめること: ' + text); problems++; };

/** 写す。中身が同じなら何もしない。Excel などで開かれていて上書きできないときは、知らせて飛ばす。 */
function put(from, to) {
  if (fs.existsSync(to) && fs.readFileSync(from).equals(fs.readFileSync(to))) return true;
  try { fs.copyFileSync(from, to); return true; }
  catch (e) {
    if (e.code !== 'EBUSY' && e.code !== 'EPERM') throw e;
    warn('開かれているので上書きできない（閉じてから集め直す）: ' + to);
    return false;
  }
}

fs.mkdirSync(shotDir, { recursive: true });
fs.mkdirSync(pdfDir, { recursive: true });
for (const work of works) {
  const ids = list(work).filter(id => id.startsWith('SHOT-'));
  if (ids.length === 0) warn('SHOT- で始まるシナリオの結果が無い: ' + work);
  for (const id of ids) {
    const log = path.join(work, id, 'driver.log');
    if (!fs.existsSync(log) || !/^ALL PASSED/m.test(fs.readFileSync(log, 'utf8'))) { warn('合格していないので集めない: ' + id); continue; }
    for (const [sub, pattern, to] of [['result', IMAGE, shotDir], ['out', OUTPUT, pdfDir]]) {
      for (const file of list(path.join(work, id, sub))) {
        const m = file.match(pattern);
        if (!m) continue;
        if (!names.has(m[1])) { warn('台帳の「対象」に無い番号: ' + id + ' の ' + file); continue; }
        const name = fileNames.get(m[1]) + (m[2] ? '_' + m[2] : '') + path.extname(file).toLowerCase();
        const target = path.join(to, name);
        if (taken.has(target)) warn('2 回撮っている（後のもので上書きした）: ' + file + '（' + name + '）');
        if (put(path.join(work, id, sub, file), target)) taken.add(target);
      }
    }
  }
}

// 一覧
/** フォルダーのファイルを、番号ごとに分ける。note は、名前の後ろの _ から先（何の画面か）。 */
function readPlaced(dir, kind, extensions) {
  const ids = new Map([...fileNames].filter(([id]) => id[0] === kind).map(([id, name]) => [name, id]));
  const placed = [], others = [];
  for (const file of list(dir)) {
    if (!extensions.test(file) || file.startsWith('~$')) continue;
    const [name, ...note] = path.parse(file).name.split('_');
    if (ids.has(name)) placed.push({ id: ids.get(name), file, note: note.join('_'), old: !taken.has(path.join(dir, file)) });
    else others.push(file);
  }
  return { placed, others };
}
const shots = readPlaced(shotDir, 'F', /\.png$/i);
const outputs = readPlaced(pdfDir, 'R', /\.(pdf|xlsx|csv|txt)$/i);
const of = (files, id) => files.placed.filter(f => f.id === id);
const stale = [...shots.placed, ...outputs.placed].filter(f => f.old).map(f => f.file);
const others = [...shots.others, ...outputs.others];
const mark = f => f.old ? '（前の回のもの）' : '';
const link = (dir, f) => dir + encodeURIComponent(f.file).replace(/[()]/g, c => c === '(' ? '%28' : '%29');
const forms = [...names].filter(([id]) => id[0] === 'F');
const reports = [...names].filter(([id]) => id[0] === 'R');
const lackForms = forms.filter(([id]) => of(shots, id).length === 0);
const lackReports = reports.filter(([id]) => of(outputs, id).length === 0);
const now = new Date();
const today = [now.getFullYear(), now.getMonth() + 1, now.getDate()].map(n => String(n).padStart(2, '0')).join('-');

const out = ['# 画面と帳票の一覧', '',
  '検査した版: ' + version + '　集めた日: ' + today + '　データ: デモ用（架空の会員）。ひな形の文字は製品のまま', '',
  '道具（qa-gallery.js）が作る。手で直さない。', '',
  '| | 対象 | ある | まだ無い |', '|---|---|---|---|',
  '| 画面 | ' + forms.length + ' | ' + (forms.length - lackForms.length) + ' | ' + lackForms.length + ' |',
  '| 帳票 | ' + reports.length + ' | ' + (reports.length - lackReports.length) + ' | ' + lackReports.length + ' |', '',
  '## 帳票', '', '| 番号 | 名前 | ファイル |', '|---|---|---|'];
for (const [id, name] of reports) {
  const files = of(outputs, id);
  if (files.length) out.push('| ' + id + ' | ' + name + ' | ' + files.map(f => '[' + f.file + '](' + link('../PDF/', f) + ')' + mark(f)).join('、') + ' |');
}
out.push('', '## 画面', '');
for (const [id, name] of forms) {
  const files = of(shots, id);
  if (!files.length) continue;
  out.push('### ' + id + ' ' + name, '');
  for (const f of files) {
    if (f.note || f.old) out.push(f.note + mark(f), '');
    out.push('![' + id + ' ' + name + '](' + link('', f) + ')', '');
  }
}
out.push('## まだ無いもの', '');
const lack = [...lackForms, ...lackReports];
out.push(...(lack.length ? lack.map(([id, name]) => '- ' + id + ' ' + name) : ['ありません']), '');
fs.writeFileSync(path.join(shotDir, '一覧.md'), out.join('\n'));

console.log('集めた: ' + taken.size + ' 件。画面 ' + (forms.length - lackForms.length) + '/' + forms.length + '、帳票 ' + (reports.length - lackReports.length) + '/' + reports.length);
if (stale.length) console.log('今回は撮っていない、前の回のもの: ' + stale.join('、'));
if (others.length) console.log('台帳のどの名前にも合わないファイル（一覧に載せない）: ' + others.join('、'));
console.log('一覧: ' + path.join(shotDir, '一覧.md'));
process.exit(problems ? 1 : 0);
