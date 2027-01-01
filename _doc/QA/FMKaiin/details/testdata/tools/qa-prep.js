// シナリオを流す前の用意（読ませるファイルを作る、目印を置き換える、SU のパスワードを埋める、表を書き出す）。
// fix-ws.js の run が使う。qa-baseline.js の lint も、用意の仕方が分からないシナリオを見つけるために使う。
//
// 元のシナリオは変えない。置き換えた写しを <組>/prep/<ID> に作り、それを流す。用意の要らないシナリオは、元のまま流す。
//
// シナリオに書く目印（ほとんどの用意は、これだけで決まる）
//   <データのフォルダー>\名前   読ませる CSV・xlsx。名前から、下の DATA の表で作る道具が決まる
//   <files>/名前                データ復旧に読ませるファイル。同じく FILES の表
//   <SUのパスワード>            fill-su-password.ps1 が、検査用の DB から読んで埋める
//   <シナリオのフォルダー>\名前  シナリオの横にあるファイル（不変条件の SQL など）
// 目印から分からない用意は、先頭に印を書く
//   #need tables <組>           照らしが読む DB の表の書き出し（R001/dump-tables.sh）。組は demo・boundary・load
//   #need reuse <ID>            前のシナリオの作業フォルダーの続きで流す
// 道具で用意しないもの（流さずに、わけを出して止める）
//   鍵（シナリオの lockon の合図で分かる）。誤りを起こす仕掛けなので、利用者の許しのある対象だけで、人が用意する
//   #need reuse。前のシナリオを先に流すこと
//   前の版で作る DB（qa-demo-dbl など）
//
// 読ませるファイルを増やしたときは、作る道具を scenarios に置き、DATA か FILES に 1 行を足す。足し忘れは lint が見つける。
const fs = require('fs');
const path = require('path');

const KAIHI = 'F050/redo-RE-mk-kaihi-xlsx.py', MAMIS = 'Test/data/mamis/d02.csv';
// 名前 → 作り方。作り方は関数で、c（prepare が作る道具箱）と、作るファイルの場所を受け取る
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
    c.dump('qa-load', 'SELECT ID_Kaiin, Kaiin_Name, Kaiin_IsekiTorokuNo, Kaiin_DateBirth, Kaiin_Sex FROM t_kaiin ORDER BY ID_Kaiin'), file])],
  [/^g3-load700\.csv$/, (c, file) => c.python('F007/G3-gen-load.py', [path.join(c.tree, MAMIS),
    c.dump('qa-load', 'SELECT ID_Kaiin, Kaiin_IsekiTorokuNo, Kaiin_Name, Kaiin_Sex, Kaiin_DateBirth, Kaiin_TypeZaiseki, Kaiin_Mail1 FROM t_kaiin ORDER BY ID_Kaiin'), file])]
];
const badDbz = (c, file) => c.badDbz(path.dirname(file));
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
const OLD_DB = { 'qa-demo-dbl': 'FB-mkend-b', 'qa-demo-end': 'FB-mkend-a', 'g12-mamis-after': '' };

const DATA_DIR = '<データのフォルダー>', FILES_DIR = '<files>', HERE_DIR = '<シナリオのフォルダー>', SU = '<SUのパスワード>';

class Stop extends Error {}

/** シナリオの文から、要る用意を読み取る。unknown は、用意の仕方が分からないもの */
function needs(text) {
  const lines = text.split(/\r?\n/).map(l => l.trim());
  const body = lines.filter(l => l && !l.startsWith('#'));
  const need = { data: new Set(), files: new Set(), su: false, here: false, lock: false, tables: [], reuse: '', db: '', unknown: [] };
  for (const l of lines) {
    const m = /^#(need|db)\s+(\S+)(?:\s+(\S+))?/.exec(l);
    if (!m) continue;
    if (m[1] === 'db') { if (!need.db) need.db = m[2]; }
    else if (m[2] === 'tables' && /^(demo|boundary|load)$/.test(m[3] || '')) need.tables.push(m[3]);
    else if (m[2] === 'reuse' && m[3]) need.reuse = m[3];
    else need.unknown.push('読めない印: ' + l);
  }
  for (const l of body) {
    if (/\blockon(\.png)?\b/.test(l)) need.lock = true;
    if (l.includes(SU)) need.su = true;
    if (l.includes(HERE_DIR)) need.here = true;
    for (const [dir, table, set] of [[DATA_DIR, DATA, need.data], [FILES_DIR, FILES, need.files]]) {
      for (const part of l.split(dir).slice(1)) {
        const name = (/^[\\/]([^\s"|\\/]+)/.exec(part) || [])[1];
        // シナリオの中の lock は、無いファイルを作ってからつかむ
        if (!name) { set.add(''); continue; }
        if (ABSENT.includes(name) || body.some(b => b.startsWith('lock ') && b.includes(dir) && b.endsWith(name))) { set.add(''); continue; }
        set.add(name);
        if (!table.some(([re]) => re.test(name))) need.unknown.push('作り方の分からないファイル: ' + dir + '\\' + name);
      }
    }
    for (const m of l.matchAll(/<[^<>=\s][^<>=]*>/g)) {
      if (![DATA_DIR, FILES_DIR, HERE_DIR, SU].includes(m[0])) need.unknown.push('知らない目印: ' + m[0]);
    }
  }
  need.unknown = [...new Set(need.unknown)];
  return need;
}

/** 表に照らして、まだ無いファイルを作る */
function makeFiles(c, dir, table, names) {
  fs.mkdirSync(dir, { recursive: true });
  for (const name of names) {
    const file = path.join(dir, name);
    if (!name || fs.existsSync(file)) continue;
    const found = table.find(([re]) => re.test(name));
    if (!found) throw new Stop('作り方の分からないファイル: ' + name);
    found[1](c, file);
    if (!fs.existsSync(file)) throw new Stop('道具を流しても、ファイルができない: ' + name);
  }
}

/** 流す道具の側（fix-ws.js）から渡されるもの（env）に、作り方が使う手を足す */
function toolbox(env) {
  const must = (what, r) => {
    if (r.status !== 0) throw new Stop(what + 'に失敗した: ' + ((r.stdout || '') + (r.stderr || '')).trim().slice(-400));
    return r;
  };
  const made = path.join(env.prep, 'tool');
  const c = {
    tree: env.tree,
    db(name) {
      const file = path.join(env.dbDir, name + '.db');
      if (!fs.existsSync(file) && MAKE_DB[name]) {
        // ほかの組と同時に作らない
        const busy = path.join(env.dbDir, '.making-' + name);
        try { fs.mkdirSync(busy); } catch (e) { throw new Stop('ほかの組が DB を作っている: ' + name + '。終わってから流し直す（' + busy + ' が残っているだけなら、そのフォルダーを消す）'); }
        try {
          console.log('DB を作る: ' + name);
          must('DB（' + name + '）の作成', env.hidden(env.ps32, ['-NoProfile', '-NonInteractive', '-ExecutionPolicy', 'Bypass', '-File', path.join(__dirname, '../make-qa-db.ps1'),
            '-Set', MAKE_DB[name], '-OutDir', env.dbDir, '-Tree', env.tree, '-ExpectedDir', path.join(env.dbDir, 'expected')]));
        } finally { fs.rmdirSync(busy); }
      }
      if (!fs.existsSync(file)) throw new Stop('DB が無い: ' + name + (name in OLD_DB ? '（前の版で作る DB。' + (OLD_DB[name] ? OLD_DB[name] + ' の先頭の説明' : 'このシナリオの先頭の説明') + '）' : ''));
      return file;
    },
    python(script, args) { must(script, env.hidden(env.python, ['-B', path.join(env.scenarios, script), ...args])); },
    jet() {
      const exe = path.join(made, 'QaJet.exe');
      if (!fs.existsSync(exe)) {
        fs.mkdirSync(made, { recursive: true });
        must('QaJet.cs のコンパイル', env.sh(env.csc, ['-nologo', '-nowarn:8012', '-platform:x86', '-target:exe', '-out:' + exe, '-r:System.Data.dll', path.join(env.scenarios, 'F020/QaJet.cs')]));
      }
      return exe;
    },
    dump(dbName, sql) {
      const from = c.db(dbName), exe = c.jet();
      const copy = path.join(made, dbName + '-copy.db'), out = path.join(made, 'dump.tsv');
      const pw = (/AppDBPassword\s*=\s*"([^"]*)"/.exec(fs.readFileSync(path.join(env.tree, 'FMKaiin/AppConst.cs'), 'utf8')) || [])[1];
      if (!pw) throw new Stop('DB のパスワードを AppConst.cs から読めない');
      fs.copyFileSync(from, copy);
      const r = env.hidden(exe, ['dump', copy, pw, out, sql]);
      fs.rmSync(copy, { force: true });
      if (r.status !== 0) throw new Stop('表の書き出しに失敗した: ' + dbName);   // 引数にパスワードがあるので、出力は写さない
      return out;
    },
    badDbz(dir) {
      const good = c.db('qa-demo');
      must('make-bad-db.ps1', env.hidden(env.ps32, ['-NoProfile', '-NonInteractive', '-ExecutionPolicy', 'Bypass', '-File', path.join(env.scenarios, 'F002/make-bad-db.ps1'),
        '-Src', good, '-OutDir', dir, '-Tree', env.tree, '-Work', env.prep]));
      c.python('F002/make-bad-dbz.py', [dir, good, env.prep]);
    },
    fromScenario(folder, id, made, file) {
      console.log('用意のために流す: ' + id);
      const work = env.runSync(prepare(env, path.join(env.scenarios, folder), id).dir, id);
      const out = path.join(work, id, made);
      if (!fs.existsSync(out)) throw new Stop(id + ' を流しても、' + made + ' ができない（記録は ' + work + '）');
      fs.copyFileSync(out, file);
    }
  };
  return c;
}

/**
 * 1 本の用意をする。用意できなければ Stop を投げる（流さない）。
 * 戻り値の dir は、流すシナリオのフォルダー（用意が要らなければ、元のまま）。tables は、作業フォルダーの _tables へ写すフォルダー
 * today を書くと、fake-now の無いシナリオに、その日付の fake-now を足した写しを作る
 */
function prepare(env, dir, id, today) {
  const source = path.join(dir, id + '.txt');
  let text = fs.readFileSync(source, 'utf8');
  const need = needs(text), c = toolbox(env);
  if (need.unknown.length) throw new Stop(need.unknown.join('、'));
  if (need.lock) throw new Stop('鍵の用意が要る。道具では用意しない（先頭の説明のとおりに、鍵の道具を待たせてから流す）');
  if (need.reuse) throw new Stop(need.reuse + ' の作業フォルダーの続きで流すもの（X05 の README）');
  if (need.db && !RUNNER_DB.includes(need.db)) c.db(need.db);

  const dataDir = path.join(env.prep, 'data'), filesDir = path.join(env.prep, 'files');
  if (need.data.size) makeFiles(c, dataDir, DATA, need.data);
  if (need.files.size) makeFiles(c, filesDir, FILES, need.files);
  let tables = '';
  if (need.tables.length) {
    tables = path.join(env.prep, 'tables/_tables');
    const left = need.tables.filter(s => !fs.existsSync(path.join(tables, s, 'done')));
    if (left.length) {
      left.forEach(s => c.db('qa-' + s));
      fs.mkdirSync(path.join(env.prep, 'tables/_driver'), { recursive: true });
      fs.copyFileSync(env.hiddenExe, path.join(env.prep, 'tables/_driver/QaHidden.exe'));
      const slash = p => p.replace(/\\/g, '/');
      const r = env.sh('sh', [slash(path.join(env.scenarios, 'R001/dump-tables.sh')), slash(env.tree), slash(path.join(env.prep, 'tables')), slash(env.dbDir), ...left],
        { env: Object.assign({}, process.env, { CSC: env.csc }) });
      if (r.status !== 0 || /書き出せません/.test(r.stderr || '')) throw new Stop('表の書き出しに失敗した: ' + left.join('・'));
      left.forEach(s => fs.writeFileSync(path.join(tables, s, 'done'), ''));
    }
  }

  const shift = today && !/^fake-now\s/m.test(text);
  if (!need.data.size && !need.files.size && !need.su && !need.here && !shift) return { dir, tables };

  const win = p => path.resolve(p).replace(/\//g, '\\');
  text = text.split(DATA_DIR).join(win(dataDir)).split(FILES_DIR).join(win(filesDir)).split(HERE_DIR).join(win(dir));
  if (shift) {
    const at = text.search(/^(login|wait)/m);
    if (at < 0) throw new Stop('日付をずらす行を入れる所（login か wait）が無い');
    text = text.slice(0, at) + 'fake-now ' + today + ' 10:00:00' + (text.includes('\r\n') ? '\r\n' : '\n') + text.slice(at);
  }
  const out = path.join(env.prep, id);
  fs.mkdirSync(out, { recursive: true });
  const file = path.join(out, id + '.txt');
  if (need.su) {
    const raw = path.join(out, 'raw');
    fs.mkdirSync(raw, { recursive: true });
    fs.writeFileSync(path.join(raw, id + '.txt'), text);
    must0('SU のパスワードの埋め込み', env.hidden(env.ps32, ['-NoProfile', '-NonInteractive', '-ExecutionPolicy', 'Bypass', '-File', path.join(__dirname, 'fill-su-password.ps1'),
      '-Scenario', path.join(raw, id + '.txt'), '-OutDir', out, '-DbDir', env.dbDir, '-Tree', env.tree]));
  } else fs.writeFileSync(file, text);
  // 照らしは元の場所のものを動かす（横の部品や testdata/expected を、元の場所から読むため）
  const check = path.join(dir, id + '.check.py');
  if (fs.existsSync(check)) {
    fs.writeFileSync(path.join(out, id + '.check.py'), '# -*- coding: utf-8 -*-\nimport os, runpy, sys\nreal = ' + JSON.stringify(path.resolve(check))
      + '\nsys.path[0] = os.path.dirname(real)\nsys.argv[0] = real\nrunpy.run_path(real, run_name="__main__")\n');
  }
  return { dir: out, tables };
}
function must0(what, r) { if (r.status !== 0) throw new Stop(what + 'に失敗した: ' + ((r.stdout || '') + (r.stderr || '')).trim().slice(-300)); }

module.exports = { needs, prepare, Stop };
