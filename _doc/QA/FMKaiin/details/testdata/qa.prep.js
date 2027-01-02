// FMKaiin の検査の、シナリオを流す前の用意の手順（読ませるファイルの作り方の表、SU のパスワードを埋める、表を書き出す など）。
// 共通の検査の道具（qa-common スキルの tools/winforms/qa-prep.js）が読み込む（qa.config.json の prep）。
// 用意の流れ（目印の置き換え、写しの作り方、#need の扱い）と、ここに書ける名前・受け取る道具箱（c）の約束は、その qa-prep.js の先頭。
//
// シナリオに書く目印のうち、このアプリでの中身
//   <データのフォルダー>\名前   読ませる CSV・xlsx。名前から、下の DATA の表で作る道具が決まる
//   <files>/名前                データ復旧に読ませるファイル。同じく FILES の表
//   <SUのパスワード>            tools/fill-su-password.ps1 が、検査用の DB から読んで埋める
// 先頭に書く印のうち、このアプリでの中身
//   #need tables <組>           照らしが読む DB の表の書き出し（R001/dump-tables.sh）。組は demo・boundary・load
// 道具で用意しないもの（流さずに、わけを出して止める）
//   鍵（シナリオの lockon の合図で分かる）。誤りを起こす仕掛けなので、利用者の許しのある対象だけで、人が用意する
//   前の版で作る DB（qa-demo-dbl など）
//
// 読ませるファイルを増やしたときは、作る道具を scenarios に置き、DATA か FILES に 1 行を足す。足し忘れは lint が見つける。
const fs = require('fs');
const path = require('path');

const PS = ['-NoProfile', '-NonInteractive', '-ExecutionPolicy', 'Bypass', '-File'];

/** F020/QaJet.cs をコンパイルしたもの（DB の表を書き出す道具） */
function jet(c) {
  const exe = path.join(c.made, 'QaJet.exe');
  if (!fs.existsSync(exe)) {
    fs.mkdirSync(c.made, { recursive: true });
    c.must('QaJet.cs のコンパイル', c.env.sh(c.env.csc, ['-nologo', '-nowarn:8012', '-platform:x86', '-target:exe', '-out:' + exe, '-r:System.Data.dll', path.join(c.env.scenarios, 'F020/QaJet.cs')]));
  }
  return exe;
}
/** 検査用の DB の写しから、SQL の結果を書き出して、そのファイルを返す */
function dump(c, dbName, sql) {
  const from = c.db(dbName), exe = jet(c);
  const copy = path.join(c.made, dbName + '-copy.db'), out = path.join(c.made, 'dump.tsv');
  const pw = (/AppDBPassword\s*=\s*"([^"]*)"/.exec(fs.readFileSync(path.join(c.tree, 'FMKaiin/AppConst.cs'), 'utf8')) || [])[1];
  if (!pw) throw new c.Stop('DB のパスワードを AppConst.cs から読めない');
  fs.copyFileSync(from, copy);
  const r = c.env.hidden(exe, ['dump', copy, pw, out, sql]);
  fs.rmSync(copy, { force: true });
  if (r.status !== 0) throw new c.Stop('表の書き出しに失敗した: ' + dbName);   // 引数にパスワードがあるので、出力は写さない
  return out;
}
/** データ復旧の誤りを試すための DB と dbz を、dir に作る */
function makeBadDbz(c, dir) {
  const good = c.db('qa-demo');
  c.must('make-bad-db.ps1', c.env.hidden(c.env.ps32, [...PS, path.join(c.env.scenarios, 'F002/make-bad-db.ps1'),
    '-Src', good, '-OutDir', dir, '-Tree', c.tree, '-Work', c.env.prep]));
  c.python('F002/make-bad-dbz.py', [dir, good, c.env.prep]);
}

const KAIHI = 'F050/redo-RE-mk-kaihi-xlsx.py', MAMIS = 'Test/data/mamis/d02.csv';
// 名前 → 作り方。作り方は関数で、c（共通の道具が作る道具箱）と、作るファイルの場所を受け取る
const kaihi = (...args) => (c, file) => c.python(KAIHI, [file, ...args]);
const csvSet = script => (c, file) => c.python(script, [path.join(c.tree, MAMIS), path.dirname(file)]);
const DATA = [
  [/^g12-.*\.csv$/, csvSet('F007/F007-gen.py')],
  [/^nagai-(kaiin|kikan)-.*\.csv$/, csvSet('F050/F050-nagai-gen.py')],
  [/^taikai-.*\.csv$/, csvSet('F050/F050-taikai-gen.py')],
  [/^re-kaihi1\.xlsx$/, kaihi('1', '99001', 'special')],
  [/^re-kaihi1-ng\.xlsx$/, kaihi('1', '99001', 'ng')],
  [/^re-kaihi1-noname\.xlsx$/, kaihi('1', '99021', 'noname')],
  [/^re-kaihi1b\.xlsx$/, kaihi('1', '99011')],
  [/^re-kaihi2\.xlsx$/, kaihi('2', '99101')],
  [/^re-kaihi2-many\.xlsx$/, kaihi('2', '70001', '-', '1100')],
  [/^nagai-kaihi-long\.xlsx$/, kaihi('1', '99201', 'long')],
  [/^nagai-kaihi-max\.xlsx$/, kaihi('1', '99211', 'max')],
  [/^fh-kaihi1\.xlsx$/, (c, file) => c.python('FH/mk-kaihi-xlsx.py', [file, '1'])],
  [/^fh-load-mamis\.csv$/, (c, file) => c.python('FH/gen-load-mamis.py', [path.join(c.tree, MAMIS),
    dump(c, 'qa-load', 'SELECT ID_Kaiin, Kaiin_Name, Kaiin_IsekiTorokuNo, Kaiin_DateBirth, Kaiin_Sex FROM t_kaiin ORDER BY ID_Kaiin'), file])],
  [/^g3-load700\.csv$/, (c, file) => c.python('F007/G3-gen-load.py', [path.join(c.tree, MAMIS),
    dump(c, 'qa-load', 'SELECT ID_Kaiin, Kaiin_IsekiTorokuNo, Kaiin_Name, Kaiin_Sex, Kaiin_DateBirth, Kaiin_TypeZaiseki, Kaiin_Mail1 FROM t_kaiin ORDER BY ID_Kaiin'), file])]
];
const badDbz = (c, file) => makeBadDbz(c, path.dirname(file));
const FILES = [
  [/^(good|upper|notkaiin|nodb|subdir|garbagedb|halfdb|notzip|empty|cut)\.dbz$/, badDbz],
  // 中身の違う、前の時点の Data.db なら何でもよい（F002-stale の先頭の説明）
  [/^stale-s2\.db$/, (c, file) => fs.copyFileSync(c.db('qa-boundary'), file)],
  [/^mark\.dbz$/, (c, file) => c.fromScenario('X05', 'X05-mkdbz', 'out/mark.dbz', file)],
  [/^load\.dbz$/, (c, file) => c.fromScenario('X05', 'X05-mkdbz-load', 'out/load.dbz', file)]
];
// 無いことを確かめるための名前。作らない
const ABSENT = ['no-such-file.csv', 'nothing.csv', '無いファイル.csv'];
// #db に書ける名前のうち、DB のフォルダーに無くてよいもの（流す道具が作る）と、ここで作れるもの
const RUNNER_DB = ['demo'];
const MAKE_DB = { 'qa-load': 'load' };
// 前の版で作る DB と、作るシナリオ（空は、その DB を使うシナリオ自身）。作り方は、シナリオの先頭の説明
const OLD_DB = { 'qa-demo-dbl': 'FB-mkend-b', 'qa-demo-end': 'FB-mkend-a', 'g12-mamis-after': '' };

const makeDb = {}, dbNotes = {};
for (const [name, set] of Object.entries(MAKE_DB)) {
  makeDb[name] = c => c.must('DB（' + name + '）の作成', c.env.hidden(c.env.ps32, [...PS, path.join(__dirname, 'make-qa-db.ps1'),
    '-Set', set, '-OutDir', c.env.dbDir, '-Tree', c.tree, '-ExpectedDir', path.join(c.env.dbDir, 'expected')]));
}
for (const [name, by] of Object.entries(OLD_DB)) dbNotes[name] = '前の版で作る DB。' + (by ? by + ' の先頭の説明' : 'このシナリオの先頭の説明');

/** SU のパスワードを、検査用の DB から読んで埋める。値は、ここでは読まない（fill-su-password.ps1 の先頭の説明） */
function fillSuPassword(c, from, outDir) {
  const r = c.env.hidden(c.env.ps32, [...PS, path.join(__dirname, 'tools/fill-su-password.ps1'),
    '-Scenario', from, '-OutDir', outDir, '-DbDir', c.env.dbDir, '-Tree', c.tree]);
  if (r.status !== 0) throw new c.Stop('SU のパスワードの埋め込みに失敗した: ' + ((r.stdout || '') + (r.stderr || '')).trim().slice(-300));
}

/** 照らしが読む DB の表を、dir の下の _tables/<組> に書き出す（R001/dump-tables.sh） */
function dumpTables(c, dir, sets) {
  sets.forEach(s => c.db('qa-' + s));
  fs.mkdirSync(path.join(dir, '_driver'), { recursive: true });
  fs.copyFileSync(c.env.hiddenExe, path.join(dir, '_driver/QaHidden.exe'));
  const slash = p => p.replace(/\\/g, '/');
  const r = c.env.sh('sh', [slash(path.join(c.env.scenarios, 'R001/dump-tables.sh')), slash(c.tree), slash(dir), slash(c.env.dbDir), ...sets],
    { env: Object.assign({}, process.env, { CSC: c.env.csc }) });
  if (r.status !== 0 || /書き出せません/.test(r.stderr || '')) throw new c.Stop('表の書き出しに失敗した: ' + sets.join('・'));
}

module.exports = {
  data: DATA,
  files: FILES,
  absent: ABSENT,
  marks: { '<SUのパスワード>': fillSuPassword },
  byHand: [[/\blockon(\.png)?\b/, '鍵の用意が要る。道具では用意しない（先頭の説明のとおりに、鍵の道具を待たせてから流す）']],
  tables: { sets: ['demo', 'boundary', 'load'], dump: dumpTables },
  runnerDb: RUNNER_DB,
  makeDb,
  dbNotes,
  reuseNote: 'X05 の README',
  firstCommands: ['login']
};
