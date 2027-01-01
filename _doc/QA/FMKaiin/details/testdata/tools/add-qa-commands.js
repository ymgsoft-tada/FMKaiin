// 検査用のドライバーに、足した命令（QaCommands.cs）を組み込む。
//
// 使い方:
//   node add-qa-commands.js <検査する版を取り出したツリー> [<道具のフォルダーの名前>]
//     先に make-qa-runner.js を同じツリーへ流しておく。何度流してもよい。作業中のリポジトリでは実行しない。
//     道具のフォルダーの名前は、書かなければ Test。流している最中の道具を変えずに試すときは、Test の写し（例: TestF）の名前を書く。
//
// すること:
//   1. 足した命令のファイル（下の commandFiles）を <ツリー>/Test/UiDriver へ写す
//   2. Test/UiDriver/QaUiDriver.cs が、知らない命令を QaCommands.cs へ渡すようにする
//   3. Test/qa-run-ui.sh が、足した命令のファイルを一緒にコンパイルするようにする（要る参照も足す）
//   4. 命令を流す所が、must の命令の違いを NG の行として書き、操作の対象の画面を撮るようにする（止めずに進む）
//   5. Test/qa-run-ui.sh が、must の違いだけで終わったときも、出力ファイルの照らしを流すようにする
//   6. シナリオの印 #errlog-ok・#exit-ok を、err.log の判定とアプリの終わりの判定に効かせる（Finish と Main）
//   7. シナリオの印 #dpi-aware のあるシナリオだけ、高 DPI の宣言を付けたドライバーで流し、流れた倍率を結果の先頭に書く（qa-run-ui.sh と StartAutomation）
//   8. もとからある monkey の命令に、keys モードを足し、err.log が増えた手を記録に書くようにする（中身は X07Commands.cs）
// もとからある命令には手を入れない。直す先の行が見つからないときは、何も書かずに止まる。
const fs = require('fs');
const path = require('path');

const root = process.argv[2];
const testDir = process.argv[3] || 'Test';
if (!root) { console.error('使い方: node add-qa-commands.js <ツリー> [<道具のフォルダーの名前>]'); process.exit(2); }
if (/^[A-Za-z0-9_-]+$/.test(testDir) === false) { console.error('道具のフォルダーの名前に使えない文字があります: ' + testDir); process.exit(2); }
if (fs.existsSync(path.join(root, '.git'))) { console.error('作業中のリポジトリでは実行しません: ' + root); process.exit(2); }

function patch(text, from, to) {
  if (text.includes(to)) return text;
  if (text.split(from).length !== 2) { console.error('直す先の行が 1 つに決まりません: ' + from); process.exit(1); }
  return text.replace(from, () => to);
}

// 足した命令のファイル。QaCommands.cs の QaRun が、残りのファイルの入口（QaRunFh など）を順に呼ぶ
const commandFiles = ['QaCommands.cs', 'FhCommands.cs', 'RaCommands.cs', 'RbCommands.cs', 'RcCommands.cs', 'RdCommands.cs', 'ReCommands.cs', 'RfCommands.cs', 'X01Commands.cs', 'X07Commands.cs', 'G2Commands.cs', 'FbCommands.cs', 'FbSnapCommands.cs', 'GridCommands.cs'];
// 足した命令が使う参照（RcCommands.cs が Microsoft.VisualBasic、RdCommands.cs が UI オートメーション。UI オートメーションは WPF のフォルダーにある）
const references = '"-lib:$(cygpath -w "${WINDIR:-/c/Windows}/Microsoft.NET/Framework/v4.0.30319/WPF")" -r:Microsoft.VisualBasic.dll -r:UIAutomationClient.dll -r:UIAutomationTypes.dll -r:WindowsBase.dll';

const csFile = path.join(root, testDir, 'UiDriver/QaUiDriver.cs');
const shFile = path.join(root, testDir, 'qa-run-ui.sh');
let cs = fs.readFileSync(csFile, 'utf8');
const nl = cs.includes('\r\n') ? '\r\n' : '\n';
cs = cs.split('\r\n').join('\n');
cs = patch(cs, 'internal static class UiDriver\n', 'internal static partial class UiDriver\n');
cs = patch(cs, '\t\t\tdefault:\n\t\t\t\tthrow new ScenarioException("知らない命令です: " + cmd);\n',
  '\t\t\tdefault:\n\t\t\t\tstring qaNote;\n\t\t\t\tif (QaRun(cmd, arg, out qaNote) == true)\n\t\t\t\t{\n\t\t\t\t\treturn qaNote;\n\t\t\t\t}\n\t\t\t\tthrow new ScenarioException("知らない命令です: " + cmd);\n');
// must の命令が違っていたときは、止めずに進むが、結果の行は NG と書き、操作の対象の画面を撮る（QaCaptureMust）
// 前の版で組み込んだツリー（全部の画面を撮る CaptureAll を呼ぶもの）は、その所を置き換える
const mustWrite = '\t\t\t\tif (QaMustFailed(cmd, note) == true)\n\t\t\t\t{\n\t\t\t\t\tWrite("NG " + (i + 1) + " " + line + " : " + note);\n\t\t\t\t\ttry\n\t\t\t\t\t{\n\t\t\t\t\t\t';
const mustCaptureOld = 'CaptureAll("NG-" + (i + 1));\n';
const mustCapture = 'QaCaptureMust("NG-" + (i + 1));\n';
if (cs.includes(mustWrite + mustCaptureOld)) {
  cs = cs.replace(mustWrite + mustCaptureOld, () => mustWrite + mustCapture);
}
cs = patch(cs, '\t\t\t\tWrite("ok " + (i + 1) + " " + line + (note != null ? "  [" + note + "]" : ""));\n',
  mustWrite + mustCapture + '\t\t\t\t\t}\n\t\t\t\t\tcatch (Exception)\n\t\t\t\t\t{\n\t\t\t\t\t\t// 画像が撮れなくても、結果は出す\n\t\t\t\t\t}\n\t\t\t\t}\n\t\t\t\telse\n\t\t\t\t{\n\t\t\t\t\tWrite("ok " + (i + 1) + " " + line + (note != null ? "  [" + note + "]" : ""));\n\t\t\t\t}\n');
// シナリオの印 #errlog-ok: err.log の書き込みのうち、書いた文を含むものは NG に数えない（QaErrLogHasError）
cs = patch(cs, '\t\t\t\tbool error = false;\n\t\t\t\tforeach (string logLine in added.Replace("\\r\\n", "\\n").Split(\'\\n\'))\n\t\t\t\t{\n\t\t\t\t\tif (logLine.Trim().Length > 0 && logLine.IndexOf("[Error Log System]", StringComparison.Ordinal) < 0)\n\t\t\t\t\t{\n\t\t\t\t\t\terror = true;\n\t\t\t\t\t\tbreak;\n\t\t\t\t\t}\n\t\t\t\t}\n',
  '\t\t\t\tbool error = QaErrLogHasError(added);\n');
// シナリオの終わりに、印（#errlog-ok・#exit-ok）どおりだったかを確かめる（QaFinishMarks）
cs = patch(cs, '\t\tif (_ng == 0)\n\t\t{\n\t\t\tWrite("ALL PASSED");\n',
  '\t\tQaFinishMarks();\n\n\t\tif (_ng == 0)\n\t\t{\n\t\t\tWrite("ALL PASSED");\n');
// シナリオの印 #exit-ok: アプリが終わっても NG 0 (起動) にせず、残りの命令を流し終えるのを待つ（QaExitOk）
cs = patch(cs, '\t\tdomain.ExecuteAssembly(app);\n',
  '\t\tdomain.ExecuteAssembly(app);\n\t\tif (QaExitOk(domain, args[0]) == true)\n\t\t{\n\t\t\tThread.Sleep(Timeout.Infinite);\n\t\t}\n');
// シナリオの印 #dpi-aware: 流れた倍率を結果の先頭に書く（QaDpiReport）
cs = patch(cs, '\t\t_log.AutoFlush = true;\n', '\t\t_log.AutoFlush = true;\n\t\tQaDpiReport();\n');
// monkey の keys モード（X07Commands.cs の QaMonkeyKeysStep）と、err.log が増えた手の記録（QaMonkeyErrLog）
cs = patch(cs, '\t\tif (mode != "open" && mode != "fkey" && mode != "input" && mode != "burst")\n\t\t{\n\t\t\tthrow new ScenarioException("モードは open・fkey・input・burst のどれかです: " + mode);\n',
  '\t\tif (mode != "open" && mode != "fkey" && mode != "input" && mode != "burst" && mode != "keys")\n\t\t{\n\t\t\tthrow new ScenarioException("モードは open・fkey・input・burst・keys のどれかです: " + mode);\n');
cs = patch(cs, '\t\t\tWriteResource(rlog, 0);\n\n\t\t\tfor (int step = 1; step <= steps; step++)\n',
  '\t\t\tWriteResource(rlog, 0);\n\n\t\t\tQaMonkeyErrLogStart();\n\t\t\tfor (int step = 1; step <= steps; step++)\n');
cs = patch(cs, '\t\t\t\tstring line = step + "\\t" + action;\n\t\t\t\tmlog.WriteLine(line);\n',
  '\t\t\t\tstring line = step + "\\t" + action;\n\t\t\t\tline += QaMonkeyErrLog(step, action);\n\t\t\t\tmlog.WriteLine(line);\n');
cs = patch(cs, '\t\t\tdefault: // burst\n',
  '\t\t\tcase "keys":\n\t\t\t\treturn QaMonkeyKeysStep(rnd, top, dice, keys, type);\n\n\t\t\tdefault: // burst\n');
let sh = fs.readFileSync(shFile, 'utf8');
// シナリオの印 #dpi-aware: 前に流したときに足したドライバーの作り方は、いったん外す（下で、いまのコンパイルの行から作り直す）
const dpiBegin = '# QA: 印 #dpi-aware のあるシナリオを流すときだけ、高 DPI の宣言（FMKaiin の app.manifest）を付けたドライバーも作る\n';
const dpiEnd = '# QA: #dpi-aware のドライバーの作り方ここまで\n';
if (sh.includes(dpiBegin)) {
  const s = sh.indexOf(dpiBegin);
  const e = sh.indexOf(dpiEnd, s);
  if (e < 0) { console.error('#dpi-aware のドライバーの作り方の終わりが見つかりません'); process.exit(1); }
  sh = sh.slice(0, s) + sh.slice(e + dpiEnd.length);
}
// must の違いだけで終わったとき（途中で止まっていないとき）は、出力ファイルの照らしも流す
sh = patch(sh, '  if [ $RESULT -eq 0 ] && [ -f "$SCENARIOS/$id.check.py" ]; then\n',
  '  SOFT=0\n  if [ $RESULT -eq 1 ] && grep -q "^NG " "$WORK/driver.log" && ! grep "^NG " "$WORK/driver.log" | grep -qv "（止めずに続けた）$"; then\n    SOFT=1\n  fi\n  if { [ $RESULT -eq 0 ] || [ $SOFT -eq 1 ]; } && [ -f "$SCENARIOS/$id.check.py" ]; then\n');
// コンパイルの行の、QaUiDriver.cs の後ろ（前に流したときに足したものを含む）を、いまの一覧に置き換える
const compile = '"$(cygpath -w "$HERE/UiDriver/QaUiDriver.cs")"';
const compileLine = compile + commandFiles.map(f => ' "$(cygpath -w "$HERE/UiDriver/' + f + '")"').join('') + ' ' + references + ' 2>&1';
const compileAt = sh.split('\n').filter(l => l.includes(compile + ' ') && l.includes(' 2>&1'));
if (compileAt.length !== 1) { console.error('直す先の行が 1 つに決まりません: ' + compile); process.exit(1); }
const oldTail = compileAt[0].substring(compileAt[0].indexOf(compile), compileAt[0].indexOf(' 2>&1') + 5);
sh = sh.replace(oldTail, () => compileLine);
// シナリオの印 #dpi-aware: 印のあるシナリオを流すときだけ、同じコンパイルの行に高 DPI の宣言を足して _driver/dpi/UiDriver.exe を作り、
// 印のあるシナリオにはそちらを写す。印の無いシナリオの流し方は変えない
// 宣言付きのものも名前は UiDriver.exe にして、別のフォルダーに置く（ドライバーは、アプリの AppDomain の中で自分のアセンブリを名前で読み直すので、名前を変えると読めない）
const compileStart = 'rm -f "$WORKROOT/_driver/UiDriver.exe"\n';
const compileCheck = 'if [ ! -f "$WORKROOT/_driver/UiDriver.exe" ]; then\n  echo "UiDriver.cs のコンパイルに失敗しました。" >&2\n  exit 1\nfi\n';
if (sh.split(compileStart).length !== 2 || sh.split(compileCheck).length !== 2) { console.error('ドライバーのコンパイルの所が 1 つに決まりません'); process.exit(1); }
const compileCmd = sh.substring(sh.indexOf(compileStart) + compileStart.length, sh.indexOf(compileCheck));
const outExe = '"-out:$(cygpath -w "$WORKROOT/_driver/UiDriver.exe")"';
if (compileCmd.split(outExe).length !== 2) { console.error('直す先の行が 1 つに決まりません: ' + outExe); process.exit(1); }
const dpiCompile = compileCmd.replace(outExe, () => '"-out:$(cygpath -w "$WORKROOT/_driver/dpi/UiDriver.exe")" "-win32manifest:$(cygpath -w "$ROOT/FMKaiin/app.manifest")"');
const dpiMark = "grep -qE '^[[:space:]]*#dpi-aware([[:space:]]|$)' \"$SCENARIOS/$id.txt\"";
sh = sh.replace(compileCheck, () => compileCheck + dpiBegin +
  'rm -f "$WORKROOT/_driver/dpi/UiDriver.exe"\n' +
  'QA_DPI=0\n' +
  'for id in $IDS; do\n' +
  '  case "$id" in\n' +
  '    *[!A-Za-z0-9_-]*) continue ;;\n' +
  '  esac\n' +
  '  if [ -f "$SCENARIOS/$id.txt" ] && ' + dpiMark + '; then\n' +
  '    QA_DPI=1\n' +
  '  fi\n' +
  'done\n' +
  'if [ $QA_DPI -eq 1 ]; then\n' +
  'mkdir -p "$WORKROOT/_driver/dpi"\n' +
  'if [ ! -f "$ROOT/FMKaiin/app.manifest" ]; then\n' +
  '  echo "#dpi-aware のシナリオに要る FMKaiin/app.manifest がありません。" >&2\n' +
  '  exit 1\n' +
  'fi\n' +
  dpiCompile +
  'if [ ! -f "$WORKROOT/_driver/dpi/UiDriver.exe" ]; then\n' +
  '  echo "UiDriver.cs のコンパイル（#dpi-aware 用）に失敗しました。" >&2\n' +
  '  exit 1\n' +
  'fi\n' +
  'fi\n' +
  dpiEnd);
// 写す所も、前に流したときに足したものは、いったん元の 1 行に戻してから足し直す
const copyLine = '  cp "$WORKROOT/_driver/UiDriver.exe" "$WORK/"\n';
const copyBegin = '  # QA: 印 #dpi-aware のあるシナリオは、高 DPI の宣言を付けたドライバーで流す\n';
const copyEnd = '  # QA: #dpi-aware の写し分けここまで\n';
if (sh.includes(copyBegin)) {
  const s = sh.indexOf(copyBegin);
  const e = sh.indexOf(copyEnd, s);
  if (e < 0) { console.error('#dpi-aware の写し分けの終わりが見つかりません'); process.exit(1); }
  sh = sh.slice(0, s) + copyLine + sh.slice(e + copyEnd.length);
}
sh = patch(sh, copyLine,
  copyBegin + '  if ' + dpiMark + '; then\n    cp "$WORKROOT/_driver/dpi/UiDriver.exe" "$WORK/UiDriver.exe"\n  else\n    cp "$WORKROOT/_driver/UiDriver.exe" "$WORK/"\n  fi\n' + copyEnd);

for (const f of commandFiles) {
  fs.copyFileSync(path.join(__dirname, f), path.join(root, testDir, 'UiDriver', f));
}
fs.writeFileSync(csFile, cs.split('\n').join(nl));
fs.writeFileSync(shFile, sh);
console.log('組み込みました: ' + root);
