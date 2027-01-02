// 本体は、共通の検査の道具（qa-common スキルの tools/winforms/qa-versions.js）。ここは、このアプリの設定（../qa.config.json）を渡して、それを呼ぶだけ。
// 使い方は、本体の先頭の説明（命令を書かずに流すと出る）。2 つの版（ブランチ・タグ・コミット）で同じシナリオを流して比べる、前の版からの更新を確かめる、に使う。
// 版の名前・比べるフォルダー・DB の書き出し方などの値は ../qa.config.json の compare、版ごとのビルドと用意の違いは ../qa.fix.js。
//
// 流した後の DB を書き出すのに、DB のパスワードが要る。値は、設定にも引数にも書かない。ほかの道具（../qa.prep.js、fill-su-password.ps1）と同じく、
// 検査する版のツリー（設定の root）の FMKaiin/AppConst.cs から、流すときに読んで、設定の compare.db.passwordEnv の名前の環境変数で渡す
// （もう渡されていれば、その値を使う）。読めなくても止めない（DB を比べる命令のときに、本体が、渡されていないと知らせる）。
const fs = require('fs');
const path = require('path');

const config = path.join(__dirname, '../qa.config.json');
process.env.QA_CONFIG = config;
const value = JSON.parse(fs.readFileSync(config, 'utf8'));
const name = ((value.compare || {}).db || {}).passwordEnv;
if (name && !process.env[name]) {
  try {
    const source = fs.readFileSync(path.resolve(path.dirname(config), value.root || '.', 'FMKaiin/AppConst.cs'), 'utf8');
    const found = /AppDBPassword\s*=\s*"([^"]*)"/.exec(source);
    if (found) process.env[name] = found[1];
  } catch (e) { /* 読めないときは、渡さない */ }
}
require('./qa-common.js').run('winforms/qa-versions.js');
