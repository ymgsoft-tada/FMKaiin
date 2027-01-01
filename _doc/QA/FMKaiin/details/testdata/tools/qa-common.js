// 共通の検査の道具（qa-common スキルの tools）を、このアプリから使うための入口。
// このフォルダーの qa-clean.js・qa-load.sh などは、ここを通して共通の道具を呼ぶだけのもの。直すときは、共通の道具を直す。
// 共通の道具の決まりは、共通の道具のフォルダーの README.md。
//
// 使い方:
//   node qa-common.js path <道具>   共通の道具の場所を表示する（例: core/QaHidden.cs）
//   node qa-common.js check         共通の道具が、このアプリで確かめた時（../tools.lock）から変わっていないかを見る
//   node qa-common.js lock          いまの共通の道具を、このアプリで確かめ済みとして控える
//   node qa-common.js selftest      共通の道具自身のテストを流す
// 共通の道具の場所は、ホームの .claude/skills/qa-common/tools。環境変数 QA_COMMON_TOOLS で変えられる。
'use strict';
const fs = require('fs');
const os = require('os');
const path = require('path');
const { spawnSync } = require('child_process');

const ROOT = process.env.QA_COMMON_TOOLS || path.join(os.homedir(), '.claude/skills/qa-common/tools');
const LOCK = path.join(__dirname, '../tools.lock');

/** 共通の道具のファイルの場所。無ければ止まる */
function file(rel) {
  const found = path.join(ROOT, rel);
  if (!fs.existsSync(found)) {
    console.error('共通の検査の道具がありません: ' + found + '\nqa-common スキル（ホームの .claude のリポジトリ）を入れるか、環境変数 QA_COMMON_TOOLS に場所を書いてください。');
    process.exit(2);
  }
  return found;
}
function tools(args, options) {
  return spawnSync(process.execPath, [file('qa-tools.js'), ...args], Object.assign({ windowsHide: true }, options));
}
/** 共通の道具（node のもの）を、いまの引数のまま動かす。確かめた時から変わっていたら、1 行で知らせる（止めない） */
function run(rel) {
  const target = file(rel);
  if (tools(['check', LOCK, '--quiet'], { stdio: 'ignore' }).status !== 0) {
    console.error('注意: 共通の検査の道具が、このアプリで確かめた時から変わっています（違いは node ' + path.basename(__filename) + ' check）');
  }
  require(target);
}

module.exports = { file, run };

if (require.main === module) {
  const [command, rel] = process.argv.slice(2);
  if (command === 'path' && rel) console.log(file(rel).replace(/\\/g, '/'));
  else if (command === 'check' || command === 'lock') process.exit(tools([command, LOCK], { stdio: 'inherit' }).status);
  else if (command === 'selftest') process.exit(tools(['selftest'], { stdio: 'inherit' }).status);
  else {
    const lines = fs.readFileSync(__filename, 'utf8').split('\n');
    console.error(lines.slice(4, lines.indexOf("'use strict';")).join('\n'));
    process.exit(2);
  }
}
