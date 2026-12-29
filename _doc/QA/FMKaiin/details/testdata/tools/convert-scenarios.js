// 足した命令の名前がそろう前に書いたシナリオを、QaCommands.cs の命令に直す（1 回だけ使う）。
//
// 使い方: node convert-scenarios.js <シナリオのフォルダー> [--write]
//   --write を付けないと、どれをどう直すかを表示するだけ。改行コードは変えない。
const fs = require('fs');
const path = require('path');
const [root, write] = [process.argv[2], process.argv[3] === '--write'];
if (!root) { console.error('使い方: node convert-scenarios.js <シナリオのフォルダー> [--write]'); process.exit(2); }

const note = '足した命令の一覧と動かし方は、testdata/tools/qa-commands.md';
const rules = [
  [/^vk (.+)$/, 'vkey $1'],
  [/^post (\S+) 1$/, 'vkey $1'],
  [/^post (\S+) (\d+)$/, 'vkey $1 $2'],
  [/^postgap (\S+) (\d+) (\d+)$/, 'vkey $1 $2 $3'],
  [/^typeadd /, 'type-add '],
  [/^pasteadd /, 'paste-add '],
  [/^taborder /, 'tab-order '],
  [/^top$/, 'show-top'],
  [/^show-mem$/, 'res'],
  [/^# 足した命令\(.*F004-1-driver\.patch の先頭$/, '# ' + note],
  [/^#   .*は、足した命令（F048 のフォルダーの F048-driver\.patch を参照）$/, '#   ' + note],
  [/^# 命令 .*add-driver-commands\.py で足したもの$/, '# ' + note],
  [/^(#.*)メモリーは show-mem の行/, '$1メモリーは res の行'],
];
let files = 0;
for (const dir of fs.readdirSync(root).sort()) {
  const full = path.join(root, dir);
  if (!fs.statSync(full).isDirectory()) continue;
  for (const name of fs.readdirSync(full).filter(n => n.endsWith('.txt')).sort()) {
    const file = path.join(full, name);
    const count = new Map();
    const before = fs.readFileSync(file, 'utf8');
    const after = before.split('\n').map(raw => {
      const cr = raw.endsWith('\r') ? '\r' : '';
      const line = cr ? raw.slice(0, -1) : raw;
      for (const [from, to] of rules) {
        if (!from.test(line)) continue;
        const fixed = line.replace(from, to);
        const key = line.startsWith('#') ? '先頭の説明' : line.split(' ')[0] + ' → ' + fixed.split(' ')[0];
        count.set(key, (count.get(key) || 0) + 1);
        return fixed + cr;
      }
      return raw;
    }).join('\n');
    if (after === before) continue;
    files++;
    console.log(dir + '/' + name + ': ' + [...count].map(([k, n]) => k + '（' + n + '）').join('、'));
    if (write) fs.writeFileSync(file, after);
  }
}
console.log((write ? '直しました: ' : '直す対象: ') + files + ' ファイル');
