// 検査用のドライバーに、足した命令（QaCommands.cs）を組み込む。
//
// 使い方:
//   node add-qa-commands.js <検査する版を取り出したツリー>
//     先に make-qa-runner.js を同じツリーへ流しておく。何度流してもよい。作業中のリポジトリでは実行しない。
//
// すること:
//   1. QaCommands.cs を <ツリー>/Test/UiDriver へ写す
//   2. Test/UiDriver/QaUiDriver.cs が、知らない命令を QaCommands.cs へ渡すようにする
//   3. Test/qa-run-ui.sh が、2 つのファイルを一緒にコンパイルするようにする
// もとからある命令には手を入れない。直す先の行が見つからないときは、何も書かずに止まる。
const fs = require('fs');
const path = require('path');

const root = process.argv[2];
if (!root) { console.error('使い方: node add-qa-commands.js <ツリー>'); process.exit(2); }
if (fs.existsSync(path.join(root, '.git'))) { console.error('作業中のリポジトリでは実行しません: ' + root); process.exit(2); }

function patch(text, from, to) {
  if (text.includes(to)) return text;
  if (text.split(from).length !== 2) { console.error('直す先の行が 1 つに決まりません: ' + from); process.exit(1); }
  return text.replace(from, () => to);
}

const csFile = path.join(root, 'Test/UiDriver/QaUiDriver.cs');
const shFile = path.join(root, 'Test/qa-run-ui.sh');
let cs = fs.readFileSync(csFile, 'utf8');
const nl = cs.includes('\r\n') ? '\r\n' : '\n';
cs = cs.split('\r\n').join('\n');
cs = patch(cs, 'internal static class UiDriver\n', 'internal static partial class UiDriver\n');
cs = patch(cs, '\t\t\tdefault:\n\t\t\t\tthrow new ScenarioException("知らない命令です: " + cmd);\n',
  '\t\t\tdefault:\n\t\t\t\tstring qaNote;\n\t\t\t\tif (QaRun(cmd, arg, out qaNote) == true)\n\t\t\t\t{\n\t\t\t\t\treturn qaNote;\n\t\t\t\t}\n\t\t\t\tthrow new ScenarioException("知らない命令です: " + cmd);\n');
let sh = fs.readFileSync(shFile, 'utf8');
const compile = '"$(cygpath -w "$HERE/UiDriver/QaUiDriver.cs")"';
sh = patch(sh, compile + ' 2>&1', compile + ' "$(cygpath -w "$HERE/UiDriver/QaCommands.cs")" 2>&1');

fs.copyFileSync(path.join(__dirname, 'QaCommands.cs'), path.join(root, 'Test/UiDriver/QaCommands.cs'));
fs.writeFileSync(csFile, cs.split('\n').join(nl));
fs.writeFileSync(shFile, sh);
console.log('組み込みました: ' + root);
