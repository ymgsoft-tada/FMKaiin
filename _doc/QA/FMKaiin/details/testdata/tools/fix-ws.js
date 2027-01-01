// 不具合を直すための作業場所（写し）を作り、写しの中でビルド・検査・まとめを行う。appfix スキルから使う。
// 本物のツリーを変えるのは take だけ。ほかの命令は、作業の根の中にだけ書く。
//
// 使い方（Git Bash）: node fix-ws.js <命令> <作業の根> …
//   init <根>
//       本物の今の中身から <根>/old（直す前）を作り、ビルドし、検査の道具・DB（<根>/db）・Python（<根>/py）を用意する。
//       写すのは、git が無視していないファイルと packages だけ。開発用の Data.db と backup（実データ）は、無視されているので入らない。
//       Python の部品（pymupdf）は、ネットワークから取る。途中で失敗したら、根を消してからやり直す。
//   lane <根> <組> [<組> …]
//       組ごとに、直す用の写し <根>/<組>/new と、シナリオを置く <根>/<組>/sc を作る。直す前の old は、全部の組で共有する。
//   build <根> <組>
//       <組>/new をビルドする。記録は <組>/build.log。
//   tools <根> <組>
//       組の写しで検査の命令（*Commands.cs など）か Test/UiDriver/UiDriver.cs を直した後に、検査の道具を作り直す。
//   run <根> <組> <old|new> [-p <同時の数>] [--today <日付>] <シナリオのフォルダー>:<ID> […]
//       検査を並べて流す（同時の数は、書かなければ 4。10 まで）。結果は <組>/log-<old|new>/<ID>.txt と <組>/w-<old|new>/<ID>。
//       読ませるファイル・SU のパスワード・表の書き出しは、流す前に用意する（qa-prep.js。置き換えた写しは <組>/prep）。
//       用意できないものは流さずに、わけを「流せず」に出す。
//       --today 2028/03/15 のように書くと、fake-now の無いシナリオに、その日付の fake-now を足して流す（日付に頼っていないかを見る）。
//       PC 全体の上限は、これとは別に qa-load.sh の値が効く。
//   changed <根> [<組> …]
//       組ごとに変えたファイルを並べる。2 つ以上の組が変えたファイルと、写しの後で本物が変わったファイルも示す
//       （組が触っていないファイルも。確かめた組み合わせと、本物にできる組み合わせが違ってくるため）。
//   merge <根> <先の組> <元の組> [<元の組> …]
//       元の組が変えたファイルを、先の組へ写す。両方が変えたファイルは、同じ所を変えていなければ合わせる。
//       合わせられないファイルは、先の組を変えずに示すので、手で合わせる。直し直した組を、もう一度合わせてもよい。
//   take <根> <組> [--do]
//       本物へ移すファイルを並べる。--do を付けると、控えを <根>/before-<組>-<回> に取ってから移す。
//       先に --do なしで流し、「追加」に置き忘れが無いかを 1 つずつ見る。
//       次のものは移さずに示す: 写しの後で本物が変わったもの、検査用に書き換えてあるもの、改行か BOM が変わったもの、
//       git が無視するもの、comset と scomset の片方だけになるもの、チェックリストなどの記録の文書（RECORDS）。
//       移し先の 1 つにでも書けないとき（Excel で開いているなど）は、1 つも移さずに止まる。直してから、もう一度流せる。
// 片付けは qa-clean.js で行う。
// 終了コード: 0 = できた、1 = 失敗か、手で合わせるものが残っている、2 = 使い方の誤り。
const fs = require('fs');
const path = require('path');
const crypto = require('crypto');
const { spawn, spawnSync } = require('child_process');
const prep = require('./qa-prep.js');
const common = require('./qa-common.js');

const APP = 'Ishikai/FMKaiin';
const REPOS = [APP, '_Library', '_LibTools'];
const REAL = path.resolve(__dirname, '../../../../../../../..');      // Ishikai・_Library・_LibTools のある所
const QA = APP + '/_doc/QA/FMKaiin/';
const SKIP = [QA + 'details/runs/', QA + 'ScreenShot/', QA + 'PDF/'];  // 検査の記録と証拠。大きく、流すのに要らない
// 直す作業では書かない文書。チェックリストへの記録は、appfix の scripts/queue.js で本物の details/queue に置く
const RECORDS = ['チェックリスト.md', 'チェックリスト（済み）.md', 'details/issues.md', 'details/decisions.md', 'details/queue/'].map(p => QA + p);
const isRecord = rel => RECORDS.some(p => p.endsWith('/') ? rel.startsWith(p) : rel === p);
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
  const base = JSON.parse(fs.readFileSync(at(MARK), 'utf8'));
  base.taken = base.taken || {};                                        // take で本物へ移した中身。その後で本物が変わったかを見分ける
  return base;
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

function makeTools(app, from) {
  for (const js of ['make-qa-runner.js', 'add-qa-commands.js']) must(js, sh(process.execPath, [path.join(from, js), app]));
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
  for (const repo of REPOS) {
    const r = must('git ls-files ', sh('git', ['-C', path.join(REAL, repo), '-c', 'core.quotepath=false', 'ls-files', '-o', '--exclude-standard']));
    r.stdout.split('\n').filter(Boolean).forEach(f => console.log('git に入っていないファイルも写した: ' + repo + '/' + f));
  }
  copyTree(path.join(REAL, APP, 'packages'), at('old', APP, 'packages'));
  if (fs.existsSync(at('old', APP, 'FMKaiin/bin/Debug/Data.db'))) stop('開発用の Data.db が写っています。使わずに消してください: ' + at('old'));
  console.log('写した: ' + Object.keys(real).length + ' ファイル');

  fs.mkdirSync(at('bin'), { recursive: true });
  must('QaHidden.cs のコンパイル', sh(CSC, ['-nologo', '-langversion:7.3', '-target:exe', '-out:' + at('bin/QaHidden.exe'), common.file('core/QaHidden.cs')]));
  const app = at('old', APP);
  if (!build(at('old'), at('build-old.log'))) process.exit(1);
  // 以降の道具は、写しの中のものではなく、この道具と同じ所にあるものを使う
  const shell = must('sh の場所', sh('sh', ['-c', 'cygpath -w /usr/bin/sh'])).stdout.trim();
  must('検査用のビルド', hidden('build', 2, shell, [path.join(__dirname, 'make-qa-build.sh').replace(/\\/g, '/'), app.replace(/\\/g, '/')]));
  fs.rmSync(path.join(app, 'FMKaiin/bin/Debug-product'), { recursive: true, force: true });
  makeTools(app, __dirname);

  for (const set of ['demo', 'boundary']) {
    must('DB（' + set + '）の作成', hidden('build', 2, PS32, ['-NoProfile', '-NonInteractive', '-ExecutionPolicy', 'Bypass', '-File', path.join(__dirname, '../make-qa-db.ps1'),
      '-Set', set, '-OutDir', at('db'), '-Tree', app, '-ExpectedDir', at('db/expected')]));
  }
  must('Python の用意', sh('uv', ['venv', '--python', '3.13', at('py')]));
  must('pymupdf の用意', sh('uv', ['pip', 'install', '--python', at('py/Scripts/python.exe'), 'pymupdf']));

  const files = {};
  for (const rel of Object.keys(real)) if (!isMade(rel)) files[rel] = { real: real[rel], copy: hash(at('old', rel)) };
  const tools = walk(at('old'), '', []).filter(rel => !files[rel]);      // 検査の道具が作ったファイル
  fs.writeFileSync(at(MARK), JSON.stringify({ made: new Date().toISOString(), files, tools }));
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
  let parallel = 4, today = '';
  while (list[0] === '-p' || list[0] === '--today') { if (list[0] === '-p') parallel = Number(list[1]); else today = list[1]; list.splice(0, 2); }
  if (!(parallel >= 1 && parallel <= 10) || (today && !/^\d{4}\/\d{1,2}\/\d{1,2}$/.test(today)) || list.length === 0) usage();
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
  const slash = p => p.replace(/\\/g, '/');
  const runner = (work, dir, id) => [[slash(path.join(tree, 'Test/qa-run-ui.sh')), id], Object.assign({}, process.env, {
    UITEST_WORK: slash(work), QA_SCENARIOS: slash(dir), QA_DB_DIR: slash(at('db')),
    QA_PYTHON: at('py/Scripts/python.exe'), PYTHONDONTWRITEBYTECODE: '1' })];
  // 用意は 1 本ずつ、流す前に済ませる。照らしと部品は、シナリオのあるフォルダーの側のものを使う
  const env = {
    tree, prep: at(lane, 'prep'), dbDir: at('db'), scenarios: path.resolve(__dirname, '../scenarios'),
    python: at('py/Scripts/python.exe'), csc: CSC, ps32: PS32, hiddenExe: at('bin/QaHidden.exe'), sh,
    hidden: (file, list) => hidden('prep', 2, file, list),
    runSync(dir, id) {
      const work = at(lane, 'prep', 'w', id), [list, vars] = runner(work, dir, id);
      fs.mkdirSync(work, { recursive: true });
      sh('sh', list, { env: vars });
      return work;
    }
  };
  const ready = [];
  let next = 0, failed = 0;
  for (const job of jobs) {
    try {
      const p = prep.prepare(env, job.dir, job.id, today);
      ready.push(Object.assign(job, { dir: p.dir, tables: p.tables }));
    } catch (e) {
      if (!(e instanceof prep.Stop)) throw e;
      failed++;
      console.log('流せず  ' + job.id + '（用意できない）\n      ' + e.message);
    }
  }
  process.exitCode = failed ? 1 : 0;
  function start() {
    if (next >= ready.length) return;
    const job = ready[next++];
    const work = at(lane, 'w-' + version, job.id);
    fs.mkdirSync(work, { recursive: true });
    if (job.tables) fs.cpSync(job.tables, path.join(work, '_tables'), { recursive: true });
    const log = path.join(logs, job.id + '.txt');
    const out = fs.openSync(log, 'w');
    const [list, vars] = runner(work, job.dir, job.id);
    const child = spawn('sh', list, { stdio: ['ignore', out, out], windowsHide: true, env: vars });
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
  const top = at(lane, 'new'), result = [], tools = new Set(base.tools);
  const now = new Set(walk(top, '', []));
  for (const rel of now) {
    const b = base.files[rel];
    if (b) { if (hash(path.join(top, rel)) !== b.copy) result.push({ rel, kind: '変更' }); }
    else if (!tools.has(rel)) result.push({ rel, kind: '追加' });
  }
  for (const rel of Object.keys(base.files)) if (!now.has(rel)) result.push({ rel, kind: '削除' });
  return result.sort((a, b) => a.rel < b.rel ? -1 : 1);
}
/** 改行と BOM の形。文字のファイルでなければ空 */
function textForm(file) {
  let buf;
  try { buf = fs.readFileSync(file); } catch (e) { return ''; }
  if (buf.includes(0)) return '';
  const s = buf.toString('latin1');
  const all = s.split('\n').length - 1, crlf = s.split('\r\n').length - 1;
  return (s.startsWith('\xEF\xBB\xBF') ? 'BOM ' : '') + (all === 0 ? '改行なし' : crlf === all ? 'CRLF' : crlf === 0 ? 'LF' : '混在');
}
/** git が無視するファイル。git status に出ないので、移すと気づけない */
function ignored(list) {
  const result = new Set();
  for (const repo of REPOS) {
    const mine = list.filter(rel => rel.startsWith(repo + '/'));
    if (mine.length === 0) continue;
    const r = sh('git', ['-C', path.join(REAL, repo), 'check-ignore', '--no-index', '-z', '--stdin'], { input: mine.map(rel => rel.slice(repo.length + 1)).join('\0') });
    if (r.status > 1) stop('git check-ignore に失敗しました: ' + r.stderr);
    r.stdout.split('\0').filter(Boolean).forEach(f => result.add(repo + '/' + f));
  }
  return result;
}
const COMSET = '_Library/_All/comset/comset/', SCOMSET = '_Library/_All/scomset/scomset/';
function pair(rel) {
  if (rel.startsWith(COMSET)) return SCOMSET + rel.slice(COMSET.length);
  if (rel.startsWith(SCOMSET)) return COMSET + rel.slice(SCOMSET.length);
  return '';
}
/** 組が変えたファイルを、本物へどう移すかを付けて返す。why は移せない理由、done は移し済み */
function plan(base, lane) {
  const list = changes(base, lane), byRel = {};
  const skip = ignored(list.filter(c => c.kind === '追加').map(c => c.rel));
  for (const c of list) {
    byRel[c.rel] = c;
    const b = base.files[c.rel], real = path.join(REAL, c.rel), mine = at(lane, 'new', c.rel);
    c.done = c.kind === '削除' ? !fs.existsSync(real) : hash(real) === hash(mine);
    c.why = '';
    if (c.done) continue;
    if (isRecord(c.rel)) c.why = '直す作業では書かない文書。写しを元に戻し、書くことは親に報告する';
    else if (c.kind === '追加') c.why = skip.has(c.rel) ? 'git が無視するファイル。要らなければ、写しから消す' : fs.existsSync(real) && hash(real) !== base.taken[c.rel] ? '本物に同じ名前のファイルがある' : '';
    else if (hash(real) !== b.real && hash(real) !== base.taken[c.rel]) c.why = '写しの後で、本物が変わった';
    else if (c.kind === '削除') c.why = '本物から消すには、利用者の了解が要る';
    else if (b.real !== b.copy) c.why = '検査用に書き換えてある。直した所だけを手で移す';
    else if (textForm(real) !== textForm(mine)) c.why = '改行か BOM が変わった（' + textForm(real) + ' → ' + textForm(mine) + '）。元に戻す';
  }
  // comset と scomset の同じファイルは、同じ中身だったものを、片方だけ変えない
  for (const c of list) {
    const other = pair(c.rel);
    if (!other || c.done || c.why) continue;
    const b = base.files[c.rel], o = base.files[other];
    if (b && o && b.copy === o.copy && hash(at(lane, 'new', c.rel)) !== hash(at(lane, 'new', other))) c.why = 'comset と scomset の中身が違う。comset を直して、scomset へ写す';
    else if (byRel[other] && byRel[other].why) c.why = '対になるファイルを移せない: ' + other;
  }
  return list;
}
/** 写しの後で本物が変わったファイルのうち、組が移したものではないもの */
function drifted(base, names) {
  return Object.keys(base.files).filter(rel => {
    const h = hash(path.join(REAL, rel));
    return h !== base.files[rel].real && h !== base.taken[rel] && !names.some(n => hash(at(n, 'new', rel)) === h);
  });
}
function laneNames() { return fs.readdirSync(root).filter(n => fs.existsSync(at(n, 'new')) && !n.startsWith('before-')); }
function showDrift(base) {
  const list = drifted(base, laneNames());
  if (list.length) console.log('== 写しの後で本物が変わったファイル（' + list.length + '）。この組み合わせでは確かめていない');
  list.forEach(rel => console.log(rel));
}

function changed(names) {
  const base = readBase();
  if (names.length === 0) names = laneNames();
  const owners = {};
  for (const n of names) {
    const list = plan(base, n);
    console.log('== ' + n + '（' + list.length + '）');
    for (const c of list) {
      console.log(c.kind + '  ' + c.rel + (c.done ? '  ← 本物へ移し済み' : c.why ? '  ← ' + c.why : ''));
      (owners[c.rel] = owners[c.rel] || []).push(n);
    }
  }
  const shared = Object.keys(owners).filter(r => owners[r].length > 1);
  if (shared.length) console.log('== 2 つ以上の組が変えたファイル');
  shared.forEach(r => console.log(r + '  ← ' + owners[r].join('・')));
  showDrift(base);
}

function merge(names) {
  const base = readBase();
  const to = names.shift();
  if (names.length === 0) usage();
  let left = 0;
  const hand = (c, from) => { left++; console.log('手で合わせる  ' + c.rel + '  ← ' + from + '（' + c.kind + '）'); };
  needLane(to);
  for (const from of names) for (const c of changes(base, from)) {
    const mine = at(from, 'new', c.rel), dest = at(to, 'new', c.rel);
    const last = at(to, 'merged', from, c.rel);                         // 前に合わせたときの、元の組の中身
    if (c.kind === '削除') { if (fs.existsSync(dest)) hand(c, from); continue; }
    if (hash(mine) === hash(last)) continue;                             // 前に合わせた後、変わっていない
    const origin = fs.existsSync(last) ? last : at('old', c.rel);
    if (hash(dest) === hash(mine)) { copyFile(mine, last); continue; }
    if (hash(dest) === hash(origin)) { copyFile(mine, dest); copyFile(mine, last); console.log('写した        ' + c.rel + '  ← ' + from); continue; }
    if (!textForm(mine) || !textForm(dest) || !fs.existsSync(origin)) { hand(c, from); continue; }
    const r = spawnSync('git', ['merge-file', '-p', dest, origin, mine], { windowsHide: true, maxBuffer: 1 << 28 });
    if (r.status !== 0) { hand(c, from); continue; }                    // 0 でなければ、同じ所を変えている
    fs.writeFileSync(dest, r.stdout);
    copyFile(mine, last);
    console.log('合わせた      ' + c.rel + '  ← ' + from + '（どちらの直しも入っているかを見る）');
  }
  console.log('手で合わせるもの: ' + left + ' 件' + (left ? '。合わせた後は、元の組の中身を <先の組>/merged/<元の組> に写すと、次から数えない' : ''));
  process.exitCode = left ? 1 : 0;
}

function take(names) {
  const base = readBase();
  const lane = names[0], go = names[1] === '--do';
  const list = plan(base, lane);
  const ready = list.filter(c => !c.done && !c.why), left = list.filter(c => c.why), done = list.filter(c => c.done);
  let moved = 0, before = '';
  if (go && ready.length) {
    const locked = ready.filter(c => fs.existsSync(path.join(REAL, c.rel))).filter(c => {
      try { fs.closeSync(fs.openSync(path.join(REAL, c.rel), 'r+')); return false; } catch (e) { return true; }
    });
    if (locked.length) stop('書けないファイルがあるので、1 つも移していません（ほかのアプリが開いているか、読み取り専用）:\n' + locked.map(c => c.rel).join('\n'));
    let n = 1;
    while (fs.existsSync(at('before-' + lane + '-' + n))) n++;
    before = at('before-' + lane + '-' + n);
    fs.mkdirSync(before);
    for (const c of ready) if (fs.existsSync(path.join(REAL, c.rel))) copyFile(path.join(REAL, c.rel), path.join(before, c.rel));
    try {
      for (const c of ready) {
        copyFile(at(lane, 'new', c.rel), path.join(REAL, c.rel));
        if (hash(path.join(REAL, c.rel)) !== hash(at(lane, 'new', c.rel))) throw new Error('移した後の中身が合いません: ' + c.rel);
        base.taken[c.rel] = hash(path.join(REAL, c.rel));
        moved++;
      }
    } catch (e) {
      console.error('途中で止まりました: ' + e.message + '\n移したもの:\n' + ready.slice(0, moved).map(c => c.rel).join('\n')
        + '\nまだのもの:\n' + ready.slice(moved).map(c => c.rel).join('\n') + '\n控え: ' + before + '\n理由を取り除いて、もう一度流せば、続きから移します');
      process.exitCode = 1;
    }
    fs.writeFileSync(at(MARK), JSON.stringify(base));
    if (moved < ready.length) return;
  }
  done.forEach(c => console.log('移し済み  ' + c.kind + '  ' + c.rel));
  ready.forEach(c => console.log((go ? '移した    ' : '移せる    ') + c.kind + '  ' + c.rel));
  left.forEach(c => console.log('手で移す  ' + c.kind + '  ' + c.rel + '  ← ' + c.why));
  console.log((go ? '移した ' : '移せる ') + ready.length + ' 件、移し済み ' + done.length + ' 件、手で移す ' + left.length + ' 件' + (go ? (before ? '。控え: ' + before : '') : '。移すときは --do を付ける'));
  showDrift(base);
  process.exitCode = left.length ? 1 : 0;
}

switch (command) {
  case 'init': init(); break;
  case 'lane': lanes(args); break;
  case 'build': needLane(args[0]); readBase(); process.exitCode = build(at(args[0], 'new'), at(args[0], 'build.log')) ? 0 : 1; break;
  case 'tools': needLane(args[0]); readBase(); makeTools(at(args[0], 'new', APP), at(args[0], 'new', QA, 'details/testdata/tools')); console.log('検査の道具を作り直した: ' + args[0]); break;
  case 'run': readBase(); run(args); break;
  case 'changed': changed(args); break;
  case 'merge': merge(args); break;
  case 'take': take(args); break;
  default: usage();
}
