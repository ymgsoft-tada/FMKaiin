// diff の回の範囲の案を作る。前の回からの変更を台帳（inventory.md）と突き合わせ、変わった画面・帳票と、流すシナリオを並べる。
//
// 使い方:
//   node qa-scope.js <details のフォルダー> <書き出すフォルダー> <前の版> <今の版> <_Library の前の版> <_Library の今の版>
//     版は、回の summary.md の「検査した版」に書いてあるコミット。作業中の未コミットの変更は見ない
//
// 書き出すもの（リポジトリの外のフォルダーに作る）:
//   scope.md        対象ごとの区分と、変わったファイルごとの影響先
//   run-qa.txt      直した番号と、未解決の不具合に関係するシナリオ
//   run-target.txt  自分のコードが変わった対象のシナリオ（上と重なるものは除く）
//     どちらも 1 行 1 本で、fix-ws.js の run にそのまま渡せる形（<フォルダー>:<ID>）。見るだけのもの（#look）は入れない
//
// 対象の区分:
//   自分が変わった      台帳の「クラス」「定義」に書いたクラスか、帳票の定義（.rep）・ひな形（.xlsx）のファイルが変わった。
//                       画面の配置（Designer.cs・resx）だけが変わったものは、分けて並べる
//   共通だけが変わった  自分は変わらず、使っている部品（間に別の部品をはさむものも）が変わった。
//                       どこからも使う部品（AppDb など）が変わると、ほぼ全件がここに入る。「直接」の列で、じかに使うものだけを見分ける
//   変わっていない      どちらでもない
//
// これは案である。範囲を決めるのは利用者なので、そのまま使わずに、次のものを人（親）が見てから示す。
//   - 「結び付けられないファイル」: どの対象に効くかを、道具では決められない。1 つずつ中身を見る
//   - クラスの名前を文字列で組み立てて使う所、DB の表を通した影響、設定とひな形の影響は、道具では分からない
//   - 部品の変更が、コメントや書き方だけで動きの変わらないものか（差分を読む）
// 終わりに、数と、結び付けられないファイルを表示する。
const fs = require('fs');
const path = require('path');
const { spawnSync } = require('child_process');

const args = process.argv.slice(2);
if (args.length !== 6) { console.error(fs.readFileSync(__filename, 'utf8').split('\n').slice(0, 5).join('\n')); process.exit(2); }
const details = path.resolve(args[0]), outDir = path.resolve(args[1]);
const git = (repo, list) => {
  const r = spawnSync('git', ['-C', repo, '-c', 'core.quotepath=false', ...list], { encoding: 'utf8', windowsHide: true, maxBuffer: 1 << 29 });
  if (r.status !== 0 && !(list[0] === 'grep' && r.status === 1)) { console.error('git に失敗しました: ' + list.join(' ') + '\n' + r.stderr); process.exit(1); }
  return r.stdout;
};
const appTop = git(details, ['rev-parse', '--show-toplevel']).trim(), libTop = path.resolve(appTop, '../../_Library');
if ((outDir + path.sep).toLowerCase().startsWith((path.resolve(appTop) + path.sep).toLowerCase())) { console.error('書き出すフォルダーは、リポジトリの外にしてください: ' + outDir); process.exit(2); }
// comset は scomset の元で、このアプリは使わない
const REPOS = [
  { name: '', top: appTop, from: args[2], to: args[3], dir: 'FMKaiin' },
  { name: '_Library/', top: libTop, from: args[4], to: args[5], dir: '_All/scomset/scomset' }
];

// ---- 変わったファイルと、型を使っている所
const changed = [], declares = new Map(), uses = new Map();              // declares: 型 → ファイル、uses: ファイル → 名前
for (const r of REPOS) {
  git(r.top, ['diff', '--name-only', '--no-renames', r.from, r.to, '--', r.dir]).split('\n').filter(Boolean).forEach(f => changed.push(r.name + f));
  // いちばん外側の型だけを見る。クラスの中の小さな型（Row など）は名前がありふれていて、関係の無いクラスまで結び付く
  for (const line of git(r.top, ['grep', '-oE', '^(\t| {4})?([a-z]+ +)*(class|struct|enum|interface) +[A-Z_][A-Za-z0-9_]*', r.to, '--', r.dir + '/*.cs']).split('\n')) {
    const m = /^[^:]+:(.+?\.cs):.*\s(\w+)$/.exec(line.trimEnd());
    if (m) { if (!declares.has(m[2])) declares.set(m[2], new Set()); declares.get(m[2]).add(r.name + m[1]); }
  }
  for (const line of git(r.top, ['grep', '-oE', '\\b[A-Z_][A-Za-z0-9_]{2,}', r.to, '--', r.dir + '/*.cs']).split('\n')) {
    const m = /^[^:]+:(.+?\.cs):(\w+)$/.exec(line.trim());
    if (!m) continue;
    const f = r.name + m[1];
    if (!uses.has(f)) uses.set(f, new Set());
    uses.get(f).add(m[2]);
  }
}
/** 同じ型の partial（Form1.cs と Form1.Designer.cs など）は、1 つの部品として扱う */
const typesOf = new Map();
for (const [type, files] of declares) for (const f of files) { if (!typesOf.has(f)) typesOf.set(f, new Set()); typesOf.get(f).add(type); }

// ---- 台帳
const targets = [];
let kind = '';
for (const line of fs.readFileSync(path.join(details, 'inventory.md'), 'utf8').split(/\r?\n/)) {
  if (/^## /.test(line)) kind = line.slice(3).trim();
  const c = line.split(/(?<!\\)\|/).map(s => s.trim());
  if (!/^[FR]\d+(-\d+)?$/.test(c[1] || '') || c[7] !== '対象') continue;
  const names = c[3].match(/[A-Za-z_]\w*(\.rep)?/g) || [];
  targets.push({ id: c[1], name: c[2], kind, types: names.filter(n => declares.has(n)), reps: names.filter(n => n.endsWith('.rep')), form: kind === '帳票' ? c[4] : '', own: new Set(), parts: new Set() });
}
const lost = targets.filter(t => t.types.length + t.reps.length === 0);
const targetTypes = new Set(targets.flatMap(t => t.types));

// ---- 変わったファイル → 影響する対象
const filesNaming = base => git(REPOS[0].top, ['grep', '-lF', '"' + base + '"', REPOS[0].to, '--', 'FMKaiin/*.cs']).split('\n').filter(Boolean).map(l => l.slice(l.indexOf(':') + 1).trim());
const impact = [], unknown = [];
for (const file of changed) {
  const base = path.basename(file), row = { file, own: [], direct: [], common: [] };
  const owned = new Set(typesOf.get(file) || []);
  if (file.endsWith('.resx')) owned.add(base.replace(/\.resx$/, ''));
  // ひな形などは、コードにファイル名が書いてあるクラスのもの
  if (!/\.(cs|resx|csproj|rep)$/.test(file)) filesNaming(base).forEach(f => (typesOf.get(f) || []).forEach(x => owned.add(x)));
  for (const t of targets) if (t.types.some(x => owned.has(x)) || t.reps.includes(base)) { t.own.add(file); row.own.push(t.id); }
  // 部品をたどる。画面・帳票のクラスに着いたら、その先へは進まない（メニューから全部の画面へ広がるのを防ぐ）
  const seen = new Set(owned), queue = [...owned].filter(x => !targetTypes.has(x));
  while (queue.length) {
    const type = queue.pop();
    for (const [f, names] of uses) {
      if (!names.has(type)) continue;
      for (const up of typesOf.get(f) || []) {
        if (seen.has(up)) continue;
        seen.add(up);
        if (!targetTypes.has(up)) queue.push(up);
      }
    }
  }
  for (const t of targets) if (!row.own.includes(t.id) && t.types.some(x => seen.has(x) && !owned.has(x))) { t.parts.add(file); row.common.push(t.id); }
  for (const t of targets) if (row.common.includes(t.id) && t.types.some(x => [...declares.get(x)].some(f => uses.has(f) && [...owned].some(o => uses.get(f).has(o))))) row.direct.push(t.id);
  if (row.own.length + row.common.length === 0) unknown.push(file); else impact.push(row);
}
const layoutOnly = t => t.own.size > 0 && [...t.own].every(f => /(\.Designer\.cs|\.resx)$/.test(f));
const own = targets.filter(t => t.own.size), common = targets.filter(t => !t.own.size && t.parts.size), rest = targets.filter(t => !t.own.size && !t.parts.size);

// ---- シナリオ
const scenDir = path.join(details, 'testdata/scenarios'), scenarios = [];
for (const d of fs.readdirSync(scenDir, { withFileTypes: true })) {
  if (!d.isDirectory()) continue;
  for (const f of fs.readdirSync(path.join(scenDir, d.name))) {
    if (!/^[A-Za-z0-9_-]+\.txt$/.test(f)) continue;
    const text = fs.readFileSync(path.join(scenDir, d.name, f), 'utf8');
    const qa = [...text.matchAll(/^#(?:qa|spec-open)\s+(.*)$/gm)].flatMap(m => m[1].match(/QA-\d+/g) || []);
    scenarios.push({ folder: d.name, key: path.join(scenDir, d.name).replace(/\\/g, '/') + ':' + f.slice(0, -4), qa: new Set(qa), look: /^#look(\s|$)/m.test(text) });
  }
}
// 確かめ直す番号: 未解決の不具合と、チェックリストに残っている「直した」行（OK・確認待ち）
const cells = f => fs.readFileSync(f, 'utf8').split(/\r?\n/).map(l => l.split(/(?<!\\)\|/).map(s => s.trim()));
const open = cells(path.join(details, 'issues.md')).filter(c => /^QA-\d+$/.test(c[1] || '') && c[3] === '不具合' && c[5] === '未解決').map(c => c[1]);
const done = cells(path.join(details, '../チェックリスト.md')).filter(c => /id="QA-\d+"/.test(c[2] || '') && /^(<[^>]*>)*(OK|確認待ち)/.test(c[9] || '')).map(c => /id="(QA-\d+)"/.exec(c[2])[1]);
const numbers = [...new Set([...done, ...open])];
const byQa = scenarios.filter(s => !s.look && numbers.some(n => s.qa.has(n)));
const ownIds = new Set(own.map(t => t.id));
const byTarget = scenarios.filter(s => !s.look && !byQa.includes(s) && ownIds.has(s.folder));
const lookOnly = numbers.filter(n => !byQa.some(s => s.qa.has(n)) && scenarios.some(s => s.qa.has(n)));
const noScenario = numbers.filter(n => !scenarios.some(s => s.qa.has(n)));

// ---- 書き出す
const ids = list => list.map(t => t.id).join('・') || 'なし';
const short = f => f.replace(/^FMKaiin\//, '');
const out = ['# diff の範囲の案', '', 'アプリ ' + args[2] + ' → ' + args[3] + '、`_Library` ' + args[4] + ' → ' + args[5] + '。道具（qa-scope.js）が作った案で、決まった範囲ではない。', '',
  '| 区分 | フォーム | 帳票 |', '|---|---|---|'];
for (const [name, list] of [['自分が変わった', own], ['共通だけが変わった', common], ['変わっていない', rest]])
  out.push('| ' + name + ' | ' + list.filter(t => t.kind === 'フォーム').length + ' | ' + list.filter(t => t.kind === '帳票').length + ' |');
out.push('', '- 自分が変わった: ' + ids(own.filter(t => !layoutOnly(t))), '- 自分が変わった（画面の配置だけ。中身を見て、外すかを決める）: ' + ids(own.filter(layoutOnly)), '- 共通だけが変わった: ' + ids(common), '- 変わっていない: ' + ids(rest),
  '- 帳票は変わらず、出力条件の画面だけが変わった: ' + ids(targets.filter(t => t.kind === '帳票' && !t.own.size && t.form.split(/[・、\s]+/).some(f => ownIds.has(f)))), '',
  '## 結び付けられないファイル（' + unknown.length + '）', '', 'どの対象に効くかを、道具では決められない。1 つずつ中身を見る。', '', ...unknown.map(f => '- ' + short(f)), '',
  '## 変わったファイルと、影響する対象', '', '「直接」は、対象のクラスがじかに使うもの。「間接も含む」は、間に別の部品をはさむものも数えた数。', '', '| ファイル | 自分 | 直接 | 直接の対象（15 件まで） | 間接も含む |', '|---|---|---|---|---|',
  ...impact.sort((a, b) => b.direct.length - a.direct.length || b.common.length - a.common.length).map(r => '| ' + short(r.file) + ' | ' + (r.own.join('・') || '—') + ' | ' + r.direct.length + ' | ' + (r.direct.slice(0, 15).join('・') || '—') + (r.direct.length > 15 ? ' ほか' : '') + ' | ' + r.common.length + ' |'), '',
  '## 対象ごとの、自分の変わったファイル', '', '| ID | 名前 | ファイル |', '|---|---|---|', ...own.map(t => '| ' + t.id + ' | ' + t.name + ' | ' + [...t.own].map(f => path.basename(f)).join('、') + ' |'), '',
  '## シナリオ', '', '- 直した番号 ' + done.length + ' 件と、未解決の不具合 ' + open.length + ' 件に関係するもの: ' + byQa.length + ' 本（run-qa.txt）', '- 自分が変わった対象のもの（上を除く）: ' + byTarget.length + ' 本（run-target.txt）',
  '- シナリオの無い番号: ' + (noScenario.join('・') || 'なし'), '- 見るだけのシナリオ（#look）しか無い番号（人が出力を見る。流す一覧には入れていない）: ' + (lookOnly.join('・') || 'なし'), '');
fs.mkdirSync(outDir, { recursive: true });
fs.writeFileSync(path.join(outDir, 'scope.md'), out.join('\n'));
fs.writeFileSync(path.join(outDir, 'run-qa.txt'), byQa.map(s => s.key + '\n').join(''));
fs.writeFileSync(path.join(outDir, 'run-target.txt'), byTarget.map(s => s.key + '\n').join(''));
console.log(out.slice(4, 15).join('\n'));
if (unknown.length) console.log('結び付けられないファイル ' + unknown.length + ' 件（scope.md）');
if (lost.length) console.log('台帳のクラスがコードに見つからない対象（区分は信じない）: ' + ids(lost));
console.log('シナリオ: 番号 ' + byQa.length + ' 本、対象 ' + byTarget.length + ' 本。シナリオの無い番号: ' + (noScenario.join('・') || 'なし') + '、見るだけの番号: ' + (lookOnly.join('・') || 'なし'));
console.log('書き出した: ' + outDir);
