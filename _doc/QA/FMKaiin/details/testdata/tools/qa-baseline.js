// 残したシナリオを流した結果を、「今の版で失敗すると分かっているもの」の控え（known-ng.tsv）と比べる。
//
// 残したシナリオの期待値は、いつも「正しい動き」で書く。だから、失敗は「問題がある」、合格は「問題が無い」を表す。
// 未解決の問題のシナリオは失敗するので、その失敗を控えに持ち、流すたびに比べて、直ったものと新しく壊れたものを出す。
//
// 使い方:
//   node qa-baseline.js lint <シナリオのフォルダー>
//       比べる命令（expect-…・must・check-db・msgbox-none）も、印の #exit-ok・#errlog-ok も、照らしの .check.py も無く、先頭に「#look 理由」も無いシナリオを並べる。
//   node qa-baseline.js compare <known-ng.tsv> <結果のフォルダー> [<結果のフォルダー> …]
//       直ったもの・新しい失敗・中身の変わった失敗・変わらない失敗・流れていないものを表示する。新しい失敗があれば終了コード 1。
//   node qa-baseline.js update <known-ng.tsv> <結果のフォルダー> [<結果のフォルダー> …]
//       控えを、流した結果に合わせて書き直す。流したシナリオの行は、今の失敗に置き換える（同じ失敗の番号とメモは残す。
//       新しい失敗の番号は「?」にするので、人が問題の台帳の番号を書く）。流していないシナリオの行は、そのまま残す。
//
// 結果のフォルダー: シナリオの ID ごとのフォルダーに driver.log（と、照らしがあれば check.log）があるもの。
//   <結果>/<ID>/driver.log でも、流す道具の作業フォルダーの形 <結果>/<ID>/<ID>/driver.log でもよい。
// 控えの形: タブ区切りの UTF-8。1 行めは見出し「シナリオ / 失敗する所 / 番号 / メモ / 中身の印」。失敗 1 つが 1 行。
//   直さないと決まった番号は、メモの頭に「決定済み（修正せず）」と書く。結果を伝えるときは、まだ直していない NG と分ける（決めた中身は ../../../チェックリスト.md の修正方針）
// 失敗する所: 画面の操作は、NG になった命令の文（行番号は入れない。シナリオを直すと変わるため）。照らしは「照らし: 」と確かめの名前。
// 中身の印: 失敗の中身（「期待 … / 実際 …」の文）から作った短い印。同じ所の失敗でも、中身が変わると印が変わる。
//   もう失敗している確かめに、別の食い違いが足されたことを見つけるためのもの。compare は「中身の変わった失敗」として並べる。
'use strict';
const fs = require('fs');
const path = require('path');
const crypto = require('crypto');

const HEADER = 'シナリオ\t失敗する所\t番号\tメモ\t中身の印';
const COMPARE = /^(expect-|must |check-db|msgbox-none)/;
// 印の #exit-ok（終わらなければ NG）と #errlog-ok（その文が err.log に無ければ NG）。これだけのシナリオも「比べている」に数える。
// #look のシナリオにも、流れを通すために付けることがあるので、「比べているのに #look がある」には数えない
const MARK = /^(#exit-ok(\s|$)|#errlog-ok\s+\S)/;

function fail(message) { console.error(message); process.exit(2); }

/** シナリオのフォルダーの下の .txt を、すべて返す。 */
function scenarioFiles(dir) {
  const found = [];
  for (const entry of fs.readdirSync(dir, { withFileTypes: true })) {
    const full = path.join(dir, entry.name);
    if (entry.isDirectory()) found.push(...scenarioFiles(full));
    else if (entry.name.endsWith('.txt')) found.push(full);
  }
  return found;
}

function lint(dir) {
  let bad = 0;
  for (const file of scenarioFiles(dir).sort()) {
    const lines = fs.readFileSync(file, 'utf8').split(/\r?\n/).map(l => l.trim());
    const compares = lines.some(l => COMPARE.test(l)) || fs.existsSync(file.replace(/\.txt$/, '.check.py'));
    const look = lines.some(l => /^#look(\s|$)/.test(l));
    if (!compares && !look && !lines.some(l => MARK.test(l))) { console.log('比べていない: ' + path.relative(dir, file)); bad++; }
    if (compares && look) { console.log('比べているのに #look がある: ' + path.relative(dir, file)); bad++; }
  }
  console.log(bad === 0 ? '問題なし' : bad + ' 件');
  process.exit(bad === 0 ? 0 : 1);
}

/** 1 本のシナリオの結果から、失敗した所（所 → 中身の印）を取り出す。流れていなければ null。 */
function failuresOf(folder) {
  const driver = path.join(folder, 'driver.log');
  if (!fs.existsSync(driver)) return null;
  const items = new Map();
  const add = (where, detail) => { if (!items.has(where)) items.set(where, []); items.get(where).push(detail); };
  for (const line of fs.readFileSync(driver, 'utf8').split(/\r?\n/)) {
    const m = /^NG (\d+) (.*)$/.exec(line);
    if (!m) continue;
    // 「NG 行番号 命令の文 : 理由」から、命令の文だけを取る。行番号 0 は、全体・終了処理・エラーログなど
    const rest = m[2];
    const cut = rest.indexOf(' : ');
    add((cut >= 0 ? rest.slice(0, cut) : rest).trim(), cut >= 0 ? rest.slice(cut + 3).trim() : '');
  }
  const check = path.join(folder, 'check.log');
  if (fs.existsSync(check)) {
    for (const line of fs.readFileSync(check, 'utf8').split(/\r?\n/)) {
      const m = /^NG\s+(.*)$/.exec(line);
      if (!m) continue;
      // 件数のまとめの行（「NG の数: 0」「NG 3 件」）は、失敗 1 つではないので数えない
      if (/^(の数\s*[:：]\s*)?\d+(\s*件)?$/.test(m[1].trim())) continue;
      // 確かめの名前だけを取る（後ろの「期待 … / 実際 …」は、値が入るので落とす）
      let name = m[1], detail = '';
      const cut = name.search(/\s(期待|expected)[\s:：]/);
      if (cut >= 0) { detail = name.slice(cut).trim(); name = name.slice(0, cut); }
      add('照らし: ' + name.trim().slice(0, 120), detail);
    }
    if (items.size === 0 && /Traceback \(most recent call last\)/.test(fs.readFileSync(check, 'utf8'))) {
      add('照らし: (照らしのプログラムが止まった)', '');
    }
  }
  // 所 → 中身の印（中身の文をつないだものの SHA-1 の先頭 8 桁）
  const result = new Map();
  for (const [where, details] of items) result.set(where, crypto.createHash('sha1').update(details.join('\n')).digest('hex').slice(0, 8));
  return result;
}

/** 結果のフォルダーを読んで、シナリオの ID → Map(失敗した所 → 中身の印) を返す。 */
function readResults(roots) {
  const results = new Map();
  for (const root of roots) {
    if (!fs.existsSync(root)) fail('結果のフォルダーがありません: ' + root);
    for (const entry of fs.readdirSync(root, { withFileTypes: true })) {
      if (!entry.isDirectory()) continue;
      const id = entry.name;
      const failures = failuresOf(path.join(root, id)) || failuresOf(path.join(root, id, id));
      if (failures) results.set(id, failures);
    }
  }
  return results;
}

/** 控えを読んで、シナリオの ID → Map(失敗する所 → {no, memo, sig}) を返す。 */
function readBaseline(file) {
  const baseline = new Map();
  if (!fs.existsSync(file)) return baseline;
  const lines = fs.readFileSync(file, 'utf8').split(/\r?\n/);
  for (let i = 1; i < lines.length; i++) {
    if (lines[i].trim().length === 0) continue;
    const [id, where, no, memo, sig] = lines[i].split('\t');
    if (!baseline.has(id)) baseline.set(id, new Map());
    baseline.get(id).set(where, { no: no || '?', memo: memo || '', sig: sig || '' });
  }
  return baseline;
}

function compare(file, roots) {
  const baseline = readBaseline(file);
  const results = readResults(roots);
  const fixed = [], added = [], same = [], changed = [], notRun = [];
  for (const [id, known] of baseline) {
    if (!results.has(id)) { notRun.push(id); continue; }
    const now = results.get(id);
    for (const [where, info] of known) {
      if (!now.has(where)) fixed.push([id, where, info.no]);
      else if (info.sig && info.sig !== now.get(where)) changed.push([id, where, info.no]);
      else same.push([id, where, info.no]);
    }
  }
  for (const [id, failures] of results) {
    const known = baseline.get(id) || new Map();
    for (const where of failures.keys()) if (!known.has(where)) added.push([id, where, '']);
  }
  const show = (title, rows) => {
    console.log('## ' + title + '（' + rows.length + '）');
    for (const [id, where, no] of rows) console.log(id + '\t' + where + (no ? '\t' + no : ''));
  };
  console.log('流したシナリオ: ' + results.size + ' 本（失敗のあるもの ' + [...results.values()].filter(f => f.size > 0).length + ' 本）');
  show('直ったもの（控えにあるが、今は失敗しない）', fixed);
  show('新しい失敗（控えに無い）', added);
  show('中身の変わった失敗（同じ所で失敗するが、期待・実際の文が控えと違う。別の食い違いが足されていないかを見る）', changed);
  show('変わらない失敗', same);
  console.log('## 流れていないもの（控えにあるが、結果が無い。判断していない）（' + notRun.length + '）');
  for (const id of notRun) console.log(id);
  process.exit(added.length > 0 ? 1 : 0);
}

function update(file, roots) {
  const baseline = readBaseline(file);
  const results = readResults(roots);
  for (const [id, failures] of results) {
    const known = baseline.get(id) || new Map();
    const next = new Map();
    for (const [where, sig] of failures) { const old = known.get(where) || { no: '?', memo: '' }; next.set(where, { no: old.no, memo: old.memo, sig }); }
    if (next.size > 0) baseline.set(id, next); else baseline.delete(id);
  }
  const rows = [HEADER];
  for (const id of [...baseline.keys()].sort()) {
    for (const [where, info] of baseline.get(id)) rows.push([id, where, info.no, info.memo, info.sig || ''].join('\t'));
  }
  fs.writeFileSync(file, rows.join('\n') + '\n');
  console.log('書きました: ' + file + '（' + (rows.length - 1) + ' 行、' + baseline.size + ' 本）');
}

const [mode, first, ...rest] = process.argv.slice(2);
if (mode === 'lint' && first) lint(first);
else if (mode === 'compare' && first && rest.length > 0) compare(first, rest);
else if (mode === 'update' && first && rest.length > 0) update(first, rest);
else fail('使い方: node qa-baseline.js lint <シナリオのフォルダー> | compare <known-ng.tsv> <結果…> | update <known-ng.tsv> <結果…>');
