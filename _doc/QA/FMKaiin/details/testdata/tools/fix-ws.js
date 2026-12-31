// 不具合を直すための作業場所（写し）を作り、写しの中でビルド・検査・まとめを行う。appfix スキルから使う。
// 本物のツリーを変えるのは take だけ。ほかの命令は、作業の根の中にだけ書く。
//
// 使い方（Git Bash）: node fix-ws.js <命令> <作業の根> …
//   init <根>
//       本物の今の中身から <根>/old（直す前）を作り、ビルドし、検査の道具・DB（<根>/db）・Python（<根>/py）を用意する。
//       写すのは git が管理しているファイルと packages だけなので、開発用の Data.db と backup（実データ）は入らない。
//   lane <根> <組> [<組> …]
//       組ごとに、直す用の写し <根>/<組>/new と、シナリオを置く <根>/<組>/sc を作る。直す前の old は、全部の組で共有する。
//   build <根> <組>
//       <組>/new をビルドする。記録は <組>/build.log。
//   run <根> <組> <old|new> [-p <同時の数>] <シナリオのフォルダー>:<ID> […]
//       検査を並べて流す（同時の数は、書かなければ 4）。結果は <組>/log-<old|new>/<ID>.txt と <組>/w-<old|new>/<ID>。
//       PC 全体の上限は、これとは別に qa-load.sh の値が効く。
//   changed <根> [<組> …]
//       組ごとに変えたファイルを並べる。2 つ以上の組が変えたファイルと、写しの後で本物が変わったファイルも示す。
//   merge <根> <先の組> <元の組> [<元の組> …]
//       元の組が変えたファイルを、先の組へ写す。重なったファイルは写さずに示すので、手で合わせる。
//   take <根> <組> [--do]
//       本物へ移すファイルを並べる。--do を付けると、控えを <根>/before-<組> に取ってから移す。
//       写しの後で本物が変わったファイルと、検査用に書き換えてあるファイルは、移さずに示す。
// 片付けは qa-clean.js で行う。
// 終了コード: 0 = できた、1 = 失敗か、手で合わせるものが残っている、2 = 使い方の誤り。
const fs = require('fs');
const path = require('path');
const crypto = require('crypto');
const { spawn, spawnSync } = require('child_process');

const APP = 'Ishikai/FMKaiin';
const REPOS = [APP, '_Library', '_LibTools'];
const REAL = path.resolve(__dirname, '../../../../../../../..');      // Ishikai・_Library・_LibTools のある所
const QA = APP + '/_doc/QA/FMKaiin/';
const SKIP = [QA + 'details/runs/', QA + 'ScreenShot/', QA + 'PDF/'];  // 検査の記録と証拠。大きく、流すのに要らない
const MSBUILD = process.env.MSBUILD ? toWin(process.env.MSBUILD) : 'C:/Program Files/Microsoft Visual Studio/2022/Community/MSBuild/Current/Bin/MSBuild.exe';
const CSC = process.env.CSC ? toWin(process.env.CSC) : path.join(path.dirname(MSBUILD), 'Roslyn/csc.exe');
const PS32 = 'C:/Windows/SysWOW64/WindowsPowerShell/v1.0/powershell.exe';
const MARK = 'fix-ws.json';

function toWin(p) { return p.replace(/^\/([a-zA-Z])\//, '$1:/'); }
function stop(message, code) { console.error('止めました: ' + message); process.exit(code || 1); }
function usage() {
  const lines = fs.readFileSync(__filename, 'utf8').split('\n');
  console.error(lines.slice(3, lines.findIndex(l => l.startsWith('const '))).join('\n'));
  process.exit(2);
}
function hash(file) {
  try { return crypto.createHash('sha1').update(fs.readFileSync(file)).digest('hex'); } catch (e) { return ''; }
}
function sh(file, args, options) {
  const r = spawnSync(file, args, Object.assign({ encoding: 'utf8', windowsHide: true, maxBuffer: 1 << 28 }, options));
  if (r.error) stop(file + ': ' + r.error.message);
  return r;
}
function must(what, r) {
  if (r.status !== 0) stop(what + 'に失敗しました（' + r.status + '）\n' + ((r.stdout || '') + (r.stderr || '')).slice(-2000));
  return r;
}

const command = process.argv[2];
const args = process.argv.slice(4);
if (!process.argv[3]) usage();
const root = path.resolve(toWin(process.argv[3]));
const at = (...p) => path.join(root, ...p);
if ((root + path.sep).toLowerCase().startsWith((REAL + path.sep).toLowerCase())) stop('作業の根は、リポジトリの外にしてください: ' + root, 2);

function readBase() {
  if (!fs.existsSync(at(MARK))) stop('先に init を流してください: ' + root, 2);
  return JSON.parse(fs.readFileSync(at(MARK), 'utf8'));
}
function checkLane(lane) {
  if (!lane || /^[A-Za-z0-9_-]+$/.test(lane) === false || ['old', 'db', 'py', 'bin'].includes(lane) || lane.startsWith('before-')) stop('組の名前に使えません: ' + lane, 2);
}
function needLane(lane) {
  checkLane(lane);
  if (!fs.existsSync(at(lane, 'new'))) stop('組がありません。先に lane を流してください: ' + lane, 2);
}

// ビルドや検査の道具が作るファイル。直したファイルには数えない
function isMade(rel) {
  return /(^|\/)(obj|packages|\.vs)\//.test(rel)
    || (/\/bin\//.test(rel) && !rel.startsWith(APP + '/FMKaiin/bin/Debug/system/') && !rel.startsWith('_LibTools/bin/'))
    || /\/Properties\/AssemblyInfo\.cs$/.test(rel)                       // ビルドのたびに版の数が変わる
    || /\/Test\/(qa-run-ui\.sh$|UiDriver\/)/.test(rel)
    || /\/__pycache__\//.test(rel);
}
function walk(top, rel, out) {
  for (const e of fs.readdirSync(path.join(top, rel), { withFileTypes: true })) {
    const r = rel ? rel + '/' + e.name : e.name;
    if (e.isSymbolicLink()) continue;
    if (e.isDirectory()) { if (!/^(obj|packages|\.vs|\.git|__pycache__)$/.test(e.name)) walk(top, r, out); }
    else if (!isMade(r)) out.push(r);
  }
  return out;
}
function copyTree(from, to) {
  // robocopy は 8 以上が失敗
  const r = sh('robocopy', [from, to, '/E', '/MT:8', '/XJ', '/NFL', '/NDL', '/NJH', '/NJS', '/NP']);
  if (r.status >= 8) stop('写せませんでした: ' + from + '\n' + r.stdout);
}
function copyFile(from, to) { fs.mkdirSync(path.dirname(to), { recursive: true }); fs.copyFileSync(from, to); }

// 見えないデスクトップで、優先度と CPU の数を抑えて動かす。同じ名前のものは、PC 全体で limit 個まで
function hidden(limitName, limit, file, list) { return sh(at('bin/QaHidden.exe'), ['--limit', limitName, String(limit), file].concat(list)); }

function build(tree, log) {
  const app = path.join(tree, APP);
  const r = hidden('build', 2, MSBUILD, [path.join(app, 'FMKaiin/FMKaiin.csproj'), '-t:Rebuild', '-p:Configuration=Debug', '-p:Platform=AnyCPU',
    '-p:SolutionDir=' + app.replace(/\\/g, '/') + '/', '-v:m', '-nologo', '-nr:false']);
  const text = (r.stdout || '') + (r.stderr || '');
  fs.writeFileSync(log, text);
  const bad = [...new Set(text.split(/\r?\n/).filter(l => /\b(error|warning) [A-Z]+\d+/.test(l)))];
  bad.slice(0, 20).forEach(l => console.log(l.trim().slice(0, 300)));
  console.log('ビルド: ' + (r.status === 0 ? 'できた' : '失敗（' + r.status + '）') + '。警告とエラー ' + bad.length + ' 件。記録: ' + log);
  return r.status === 0;
}

function init() {
  if (fs.existsSync(root) && fs.readdirSync(root).length > 0) stop('空のフォルダーを指定してください: ' + root, 2);
  const real = {};
  for (const repo of REPOS) {
    const r = must('git ls-files ', sh('git', ['-C', path.join(REAL, repo), 'ls-files', '-z', '-co', '--exclude-standard']));
    for (const f of r.stdout.split('\0')) {
      const rel = repo + '/' + f;
      if (!f || SKIP.some(s => rel.startsWith(s)) || !fs.existsSync(path.join(REAL, rel))) continue;
      copyFile(path.join(REAL, rel), at('old', rel));
      real[rel] = hash(path.join(REAL, rel));
    }
  }
  copyTree(path.join(REAL, APP, 'packages'), at('old', APP, 'packages'));
  if (fs.existsSync(at('old', APP, 'FMKaiin/bin/Debug/Data.db'))) stop('開発用の Data.db が写っています。使わずに消してください: ' + at('old'));
  console.log('写した: ' + Object.keys(real).length + ' ファイル');

  fs.mkdirSync(at('bin'), { recursive: true });
  must('QaHidden.cs のコンパイル', sh(CSC, ['-nologo', '-langversion:7.3', '-target:exe', '-out:' + at('bin/QaHidden.exe'), path.join(__dirname, 'QaHidden.cs')]));
  const app = at('old', APP);
  if (!build(at('old'), at('build-old.log'))) process.exit(1);
  // 以降の道具は、写しの中のものではなく、この道具と同じ所にあるものを使う
  must('検査用のビルド', sh('sh', [path.join(__dirname, 'make-qa-build.sh').replace(/\\/g, '/'), app.replace(/\\/g, '/')]));
  fs.rmSync(path.join(app, 'FMKaiin/bin/Debug-product'), { recursive: true, force: true });
  for (const js of ['make-qa-runner.js', 'add-qa-commands.js']) must(js, sh(process.execPath, [path.join(__dirname, js), app]));

  for (const set of ['demo', 'boundary']) {
    must('DB（' + set + '）の作成', hidden('build', 2, PS32, ['-NoProfile', '-NonInteractive', '-ExecutionPolicy', 'Bypass', '-File', path.join(__dirname, '../make-qa-db.ps1'),
      '-Set', set, '-OutDir', at('db'), '-Tree', app, '-ExpectedDir', at('db/expected')]));
  }
  must('Python の用意', sh('uv', ['venv', '--python', '3.13', at('py')]));
  must('pymupdf の用意', sh('uv', ['pip', 'install', '--python', at('py/Scripts/python.exe'), 'pymupdf']));

  const files = {};
  for (const rel of Object.keys(real)) if (!isMade(rel)) files[rel] = { real: real[rel], copy: hash(at('old', rel)) };
  fs.writeFileSync(at(MARK), JSON.stringify({ made: new Date().toISOString(), files }));
  console.log('用意できた: ' + root);
}

function lanes(names) {
  readBase();
  if (names.length === 0) usage();
  names.forEach(checkLane);
  names.forEach(n => { if (fs.existsSync(at(n))) stop('もうあります: ' + at(n), 2); });
  for (const n of names) {
    copyTree(at('old'), at(n, 'new'));
    fs.mkdirSync(at(n, 'sc'), { recursive: true });
    console.log('組を作った: ' + at(n));
  }
}

function run(list) {
  const lane = list.shift();
  needLane(lane);
  const version = list.shift();
  if (version !== 'old' && version !== 'new') usage();
  let parallel = 4;
  if (list[0] === '-p') { parallel = Number(list[1]); list.splice(0, 2); }
  if (!(parallel >= 1) || list.length === 0) usage();
  const jobs = list.map(s => {
    const i = s.lastIndexOf(':');
    const job = { dir: path.resolve(toWin(s.slice(0, i))), id: s.slice(i + 1) };
    if (i < 2 || !fs.existsSync(path.join(job.dir, job.id + '.txt'))) stop('シナリオがありません: ' + s, 2);
    return job;
  });
  if (new Set(jobs.map(j => j.id.toLowerCase())).size !== jobs.length) stop('同じ ID が 2 つあります（作業フォルダーが重なる）', 2);
  const tree = version === 'old' ? at('old', APP) : at(lane, 'new', APP);
  const logs = at(lane, 'log-' + version);
  fs.mkdirSync(logs, { recursive: true });
  let next = 0, failed = 0;
  function start() {
    if (next >= jobs.length) return;
    const job = jobs[next++];
    const work = at(lane, 'w-' + version, job.id);
    fs.mkdirSync(work, { recursive: true });
    const log = path.join(logs, job.id + '.txt');
    const out = fs.openSync(log, 'w');
    const child = spawn('sh', [path.join(tree, 'Test/qa-run-ui.sh').replace(/\\/g, '/'), job.id], {
      stdio: ['ignore', out, out], windowsHide: true,
      env: Object.assign({}, process.env, {
        UITEST_WORK: work.replace(/\\/g, '/'), QA_SCENARIOS: job.dir.replace(/\\/g, '/'), QA_DB_DIR: at('db').replace(/\\/g, '/'),
        QA_PYTHON: at('py/Scripts/python.exe'), PYTHONDONTWRITEBYTECODE: '1' })
    });
    let ended = false;
    const end = code => {
      if (ended) return;
      ended = true;
      fs.closeSync(out);
      if (code !== 0) failed++;
      const lines = fs.readFileSync(log, 'utf8').split(/\r?\n/).filter(Boolean);
      const ng = lines.filter(l => /^\s*NG/.test(l));
      console.log((code === 0 ? '合格  ' : '失敗  ') + job.id + (code === 0 ? '' : '（終了コード ' + code + '、NG の行 ' + ng.length + '）'));
      (code === 0 ? [] : ng.length ? ng.slice(0, 5) : lines.slice(-3)).forEach(l => console.log('      ' + l.slice(0, 240)));
      process.exitCode = failed ? 1 : 0;
      start();
    };
    child.on('error', e => { fs.appendFileSync(log, String(e)); end(-1); });
    child.on('exit', end);
  }
  for (let i = 0; i < parallel; i++) start();
}

/** 組が変えたファイル。kind は 変更・追加・削除 */
function changes(base, lane) {
  needLane(lane);
  const top = at(lane, 'new'), result = [];
  const now = new Set(walk(top, '', []));
  for (const rel of now) {
    const b = base.files[rel];
    if (!b) result.push({ rel, kind: '追加' });
    else if (hash(path.join(top, rel)) !== b.copy) result.push({ rel, kind: '変更' });
  }
  for (const rel of Object.keys(base.files)) if (!now.has(rel)) result.push({ rel, kind: '削除' });
  return result.sort((a, b) => a.rel < b.rel ? -1 : 1);
}
/** そのまま本物へ写せない理由。写せるときは空 */
function blocked(base, change) {
  const b = base.files[change.rel], real = path.join(REAL, change.rel);
  if (change.kind === '追加') return fs.existsSync(real) ? '本物に同じ名前のファイルがある' : '';
  if (hash(real) !== b.real) return '写しの後で、本物が変わった';
  if (change.kind === '削除') return '本物から消すには、利用者の了解が要る';
  return b.real !== b.copy ? '検査用に書き換えてある。直した所だけを手で移す' : '';
}

function changed(names) {
  const base = readBase();
  if (names.length === 0) names = fs.readdirSync(root).filter(n => fs.existsSync(at(n, 'new')) && !n.startsWith('before-'));
  const owners = {};
  for (const n of names) {
    const list = changes(base, n);
    console.log('== ' + n + '（' + list.length + '）');
    for (const c of list) {
      const why = blocked(base, c);
      console.log(c.kind + '  ' + c.rel + (why ? '  ← ' + why : ''));
      (owners[c.rel] = owners[c.rel] || []).push(n);
    }
  }
  const shared = Object.keys(owners).filter(r => owners[r].length > 1);
  if (shared.length) console.log('== 2 つ以上の組が変えたファイル（手で合わせる）');
  shared.forEach(r => console.log(r + '  ← ' + owners[r].join('・')));
}

function merge(names) {
  const base = readBase();
  const to = names.shift();
  if (names.length === 0) usage();
  const owners = {};
  for (const n of [to].concat(names)) for (const c of changes(base, n)) (owners[c.rel] = owners[c.rel] || []).push({ lane: n, kind: c.kind });
  let left = 0;
  for (const rel of Object.keys(owners).sort()) {
    const o = owners[rel];
    if (o.length === 1 && o[0].lane === to) continue;
    const same = new Set(o.map(x => hash(at(x.lane, 'new', rel)))).size === 1;
    if (same && o.some(x => x.lane === to)) continue;
    if ((o.length > 1 && !same) || o[0].kind === '削除') {
      left++;
      console.log('手で合わせる  ' + rel + '  ← ' + o.map(x => x.lane + '（' + x.kind + '）').join('・'));
      continue;
    }
    copyFile(at(o[0].lane, 'new', rel), at(to, 'new', rel));
    console.log('写した        ' + rel + '  ← ' + o[0].lane);
  }
  console.log('手で合わせるもの: ' + left + ' 件');
  process.exitCode = left ? 1 : 0;
}

function take(names) {
  const base = readBase();
  const lane = names[0], go = names[1] === '--do';
  const list = changes(base, lane);
  const ready = list.filter(c => !blocked(base, c)), left = list.filter(c => blocked(base, c));
  const before = at('before-' + lane);
  if (go && fs.existsSync(before)) stop('前の控えがあります。中を確かめてからやり直してください: ' + before, 2);
  if (go) {
    fs.mkdirSync(before);
    for (const c of ready) if (c.kind === '変更') copyFile(path.join(REAL, c.rel), path.join(before, c.rel));
    for (const c of ready) copyFile(at(lane, 'new', c.rel), path.join(REAL, c.rel));
    const bad = ready.filter(c => hash(path.join(REAL, c.rel)) !== hash(at(lane, 'new', c.rel)));
    if (bad.length) stop('移した後の中身が合いません: ' + bad.map(c => c.rel).join('、'));
  }
  ready.forEach(c => console.log((go ? '移した  ' : '移せる  ') + c.kind + '  ' + c.rel));
  left.forEach(c => console.log('手で移す  ' + c.kind + '  ' + c.rel + '  ← ' + blocked(base, c)));
  console.log((go ? '移した ' : '移せる ') + ready.length + ' 件、手で移す ' + left.length + ' 件' + (go ? '。控え: ' + before : '。移すときは --do を付ける'));
  process.exitCode = left.length ? 1 : 0;
}

switch (command) {
  case 'init': init(); break;
  case 'lane': lanes(args); break;
  case 'build': needLane(args[0]); readBase(); process.exitCode = build(at(args[0], 'new'), at(args[0], 'build.log')) ? 0 : 1; break;
  case 'run': readBase(); run(args); break;
  case 'changed': changed(args); break;
  case 'merge': merge(args); break;
  case 'take': take(args); break;
  default: usage();
}
