// 残したシナリオを流した結果を、「今の版で失敗すると分かっているもの」の控え（known-ng.tsv）と比べる。
//
// 残したシナリオの期待値は、いつも「正しい動き」で書く。だから、失敗は「問題がある」、合格は「問題が無い」を表す。
// 未解決の問題のシナリオは失敗するので、その失敗を控えに持ち、流すたびに比べて、直ったものと新しく壊れたものを出す。
//
// 使い方:
//   node qa-baseline.js lint <シナリオのフォルダー>
//       流す前に分かる誤りを並べる。1 つでもあれば終了コード 1。
//         比べていない: 比べる命令（expect-…・must・check-db・msgbox-none）も、印の #exit-ok・#errlog-ok も、照らしの .check.py も無く、先頭に「#look 理由」も無い
//         この PC の絶対パス: シナリオ（説明の行を除く）と照らしの .py にある。作業フォルダーを消すか、ほかの PC で流すと動かない。目印（qa-prep.js の先頭）で書く
//         用意の仕方が分からない: 読ませるファイルの作り方が qa-prep.js の表に無い、知らない目印や印がある
//         今日の日付に頼る: 年を省いた日付（12/5）を打つか、SQL で Date()・Now() と比べるのに、fake-now が無い。
//           頼っていても結果が変わらないものは、先頭に「#today-ok 理由」と書く。今日と今日を比べる expect-value-sql は数えない。
//           欄の初めの値（今年・今月）に頼るものは、文からは分からない。fix-ws.js の run --today で、別の日付で流して見る
//   node qa-baseline.js uncovered <問題の台帳 issues.md> <known-ng.tsv>
//       未解決の不具合のうち、失敗するシナリオが控えに 1 本も無い番号を並べる。直っても壊れても、道具では気づけないもの。
//   node qa-baseline.js compare <known-ng.tsv> <結果のフォルダー> [<結果のフォルダー> …]
//       直ったもの・新しい失敗・中身の変わった失敗・変わらない失敗・流れていないものを表示する。新しい失敗があれば終了コード 1。
//   node qa-baseline.js update <known-ng.tsv> <結果のフォルダー> [<結果のフォルダー> …]
//       控えを、流した結果に合わせて書き直す。流したシナリオの行は、今の失敗に置き換える（同じ失敗の番号とメモは残す。
//       新しい失敗の番号は「?」にするので、人が問題の台帳の番号を書く）。流していないシナリオの行は、そのまま残す。
//
//   node qa-baseline.js fixes <直した動きのフォルダー> <シナリオのフォルダー> [<結果のフォルダー> …]
//       直した不具合を見張る検査があるかを見る。結果のフォルダーを付けなければ、書き方の誤り（シナリオや確かめが無い、など）だけを並べる。
//       付けると、番号ごとに次のどれかを出す。書き方の誤りか「また起きた」があれば終了コード 1。
//         再発なしにできる: 書いてある動きの確かめが、すべて流れて、失敗していない
//         また起きた: 確かめの 1 つ以上が失敗した
//         決められない: 流していない、前の所で止まって確かめまで進んでいない、検査なしの動きがある。わけを並べるので、人が見て決める
//
// 直した動きのファイル: 番号ごとに 1 つ（QA-012.tsv）。タブ区切りの UTF-8。1 行めは見出し「直した動き / シナリオ / 確かめ / メモ」。動き 1 つが 1 行。
//   シナリオ: <フォルダー>:<ID>。検査を残せない動きは「検査なし」と書き、メモにわけを書く（わけが無ければ誤り）
//   確かめ: シナリオの中の命令の文（1 行をそのまま）か、「照らし: 」と確かめの名前の初め（check.log に出るもの）か、「全体」（1 つも失敗しないこと）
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
const { needs } = require('./qa-prep.js');

const HEADER = 'シナリオ\t失敗する所\t番号\tメモ\t中身の印';
const FIX_HEADER = '直した動き\tシナリオ\t確かめ\tメモ';
const COMPARE = /^(expect-|must |check-db|msgbox-none)/;
// 印の #exit-ok（終わらなければ NG）と #errlog-ok（その文が err.log に無ければ NG）。これだけのシナリオも「比べている」に数える。
// #look のシナリオにも、流れを通すために付けることがあるので、「比べているのに #look がある」には数えない
const MARK = /^(#exit-ok(\s|$)|#errlog-ok\s+\S)/;

// 人のフォルダーや作業フォルダーの絶対パス。Windows の決まった場所（C:\Windows・C:\Program Files）は、どの PC にもあるので数えない
const HOME_PATH = /(^|[^A-Za-z\\])[A-Za-z]:[\\/]+(?!Windows\b|Program Files)[^\s"'\\/]+[\\/]/i;
const FOLDER = /[A-Za-z]:[\\/](?:[^\\/:*?"<>|\r\n]+[\\/])+/g;
/** 今日の日付で結果が変わりうる行か。年を省いた日付を打つ行（年月の欄 …YM の「8/11」は年/月なので除く）と、SQL で今日と比べる行 */
function usesToday(line) {
  return /^(try |must )*(type|type-add|paste|paste-at|set)\s+(?!\S*YM\s)\S+\s+\d{1,2}\/\d{1,2}$/.test(line)
    || (/\b(Date|Now)\(\)/i.test(line) && !/\bexpect-value-sql\b/.test(line));
}

function fail(message) { console.error(message); process.exit(2); }

/** シナリオのフォルダーの下の、拡張子が ext のファイルを、すべて返す。 */
function scenarioFiles(dir, ext = '.txt') {
  const found = [];
  for (const entry of fs.readdirSync(dir, { withFileTypes: true })) {
    const full = path.join(dir, entry.name);
    if (entry.isDirectory()) found.push(...scenarioFiles(full, ext));
    else if (entry.name.endsWith(ext)) found.push(full);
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
    const say = what => { console.log(what + ': ' + path.relative(dir, file)); bad++; };
    const body = lines.filter(l => l && !l.startsWith('#'));
    if (body.some(l => HOME_PATH.test(l))) say('この PC の絶対パス');
    needs(lines.join('\n')).unknown.forEach(why => say('用意の仕方が分からない（' + why + '）'));
    if (!body.some(l => l.startsWith('fake-now ')) && !lines.some(l => /^#today-ok\s+\S/.test(l)) && body.some(usesToday)) say('今日の日付に頼る');
  }
  for (const file of scenarioFiles(dir, '.py').sort()) {
    if (fs.readFileSync(file, 'utf8').split(/\r?\n/).some(l => !l.trim().startsWith('#') && HOME_PATH.test(l))) { console.log('この PC の絶対パス: ' + path.relative(dir, file)); bad++; }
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
    // 目印（<データのフォルダー> など）を置き換えた後のパスは、流す場所で変わるので、ファイルの名前だけにする
    add((cut >= 0 ? rest.slice(0, cut) : rest).trim().replace(FOLDER, '<…>\\'), cut >= 0 ? rest.slice(cut + 3).trim() : '');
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

/** 未解決の不具合のうち、控えに失敗の無いもの */
function uncovered(issues, file) {
  const covered = new Set();
  for (const known of readBaseline(file).values()) for (const info of known.values()) (info.no.match(/QA-\d+/g) || []).forEach(n => covered.add(n));
  const rows = fs.readFileSync(issues, 'utf8').split(/\r?\n/).map(l => l.split('|').map(c => c.trim())).filter(c => /^QA-\d+$/.test(c[1] || ''));
  const open = rows.filter(c => c[3] === '不具合' && c[5] === '未解決');
  if (open.length === 0) fail('未解決の不具合が 1 件も読めません（台帳の表の形が変わっていないかを見る）: ' + issues);
  const left = open.filter(c => !covered.has(c[1]));
  console.log('未解決の不具合 ' + open.length + ' 件のうち、失敗するシナリオの無いもの ' + left.length + ' 件');
  left.forEach(c => console.log(c[1] + '\t' + c[4] + '\t' + c[8]));
}

/** 直した動き 1 行の、書き方の誤り。無ければ null */
function fixError(row, dir) {
  const [what, scenario, where, memo] = row;
  if (!what) return '直した動きが空';
  if (scenario === '検査なし') return memo ? null : '検査なしのわけ（メモ）が空';
  const m = /^([^:\\/]+):([A-Za-z0-9_-]+)$/.exec(scenario || '');
  if (!m) return 'シナリオは「<フォルダー>:<ID>」か「検査なし」と書く: ' + scenario;
  const base = path.join(dir, m[1], m[2]);
  if (!fs.existsSync(base + '.txt')) return 'シナリオが無い: ' + scenario;
  const lines = fs.readFileSync(base + '.txt', 'utf8').split(/\r?\n/).map(l => l.trim());
  if (lines.some(l => /^#look(\s|$)/.test(l))) return '見るだけのシナリオ（#look）では、直ったことを確かめられない: ' + scenario;
  if (where === '全体') return null;
  if (/^照らし: \S/.test(where || '')) return fs.existsSync(base + '.check.py') ? null : '照らし（.check.py）が無い: ' + scenario;
  if (!COMPARE.test(where || '')) return '確かめは、比べる命令の文か「照らし: 名前」か「全体」と書く: ' + where;
  // 結果の文と 1 字でも違うと、失敗していても「出なかった」と読んでしまう。流すときに置き換わる文と、「 : 」で切れる文は使わせない
  if (/<[^<>\s]+>/.test(where) || where.includes(' : ')) return '目印（<…>）や「 : 」のある命令は、結果と突き合わせられない。別の命令か「全体」にする: ' + where;
  return lines.includes(where) ? null : 'シナリオに、この命令が無い: ' + where;
}

/** 直した動き 1 行が、流した結果でどうなったか。[良し悪し, わけ]。良し悪しは true=出なかった、false=また起きた、null=決められない */
function fixResult([, scenario, where, memo], results, roots) {
  if (scenario === '検査なし') return [null, '検査なし（' + memo + '）'];
  const id = scenario.split(':')[1], failures = results.get(id);
  if (!failures) return [null, '流していない: ' + scenario];
  const places = [...failures.keys()];
  if (where === '全体') return places.length ? [false, scenario + ' で失敗: ' + places[0]] : [true, ''];
  const check = where.startsWith('照らし: ');
  const hit = places.find(p => check ? p.startsWith(where) : p === where);
  if (hit) return [false, scenario + ' で失敗: ' + hit];
  // must と照らしのほかの失敗は、そこで止まる。後ろの確かめは流れていないかもしれない
  const stopped = places.find(p => !p.startsWith('must ') && !p.startsWith('照らし: '));
  if (stopped) return [null, scenario + ' が途中で止まった: ' + stopped];
  if (check && !roots.some(r => [path.join(r, id), path.join(r, id, id)].some(d => passedChecks(d).some(n => n.startsWith(where.slice(5)))))) return [null, scenario + ' の照らしに、この名前が出ていない: ' + where];
  return [true, ''];
}
function passedChecks(folder) {
  const file = path.join(folder, 'check.log');
  return fs.existsSync(file) ? fs.readFileSync(file, 'utf8').split(/\r?\n/).map(l => /^ok\s+(.*)$/i.exec(l)).filter(Boolean).map(m => m[1].trim()) : [];
}

function fixes(dir, scenarios, roots) {
  const groups = { '再発なしにできる': [], 'また起きた': [], '決められない': [] };
  const results = readResults(roots);
  let bad = 0;
  for (const file of fs.existsSync(dir) ? fs.readdirSync(dir).sort() : []) {
    const no = /^(QA-\d+)\.tsv$/.exec(file);
    const wrong = why => { console.log('書き方の誤り: ' + file + ': ' + why); bad++; };
    if (!no) { wrong('名前は QA-番号.tsv にする'); continue; }
    const lines = fs.readFileSync(path.join(dir, file), 'utf8').split(/\r?\n/).filter(l => l.trim());
    if (lines[0] !== FIX_HEADER) { wrong('1 行めの見出しが違う'); continue; }
    if (lines.length < 2) { wrong('動きが 1 つも無い'); continue; }
    const rows = lines.slice(1).map(l => l.split('\t').map(c => c.trim()));
    const errors = rows.map(r => fixError(r, scenarios)).filter(Boolean);
    errors.forEach(wrong);
    if (errors.length || roots.length === 0) continue;
    const found = rows.map(r => [r[0], ...fixResult(r, results, roots)]);
    const title = found.some(f => f[1] === false) ? 'また起きた' : found.some(f => f[1] === null) ? '決められない' : '再発なしにできる';
    groups[title].push([no[1], found.filter(f => f[1] !== true)]);
  }
  if (roots.length) for (const [title, list] of Object.entries(groups)) {
    console.log('## ' + title + '（' + list.length + '）');
    for (const [no, left] of list) { console.log(no); left.forEach(f => console.log('  ' + f[0] + ': ' + f[2])); }
  }
  else if (bad === 0) console.log('書き方の誤りなし');
  process.exit(bad || groups['また起きた'].length ? 1 : 0);
}

const [mode, first, ...rest] = process.argv.slice(2);
if (mode === 'lint' && first) lint(first);
else if (mode === 'compare' && first && rest.length > 0) compare(first, rest);
else if (mode === 'update' && first && rest.length > 0) update(first, rest);
else if (mode === 'uncovered' && first && rest.length === 1) uncovered(first, rest[0]);
else if (mode === 'fixes' && first && rest.length > 0) fixes(first, rest[0], rest.slice(1));
else fail('使い方: node qa-baseline.js lint <シナリオのフォルダー> | fixes <直した動きのフォルダー> <シナリオのフォルダー> [<結果…>] | uncovered <issues.md> <known-ng.tsv> | compare <known-ng.tsv> <結果…> | update <known-ng.tsv> <結果…>');
