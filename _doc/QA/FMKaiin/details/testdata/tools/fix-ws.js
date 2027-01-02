// 本体は、共通の検査の道具（qa-common スキルの tools/winforms/fix-ws.js）。ここは、このアプリの設定（../qa.config.json）を渡して、それを呼ぶだけ。
// 使い方は、本体の先頭の説明（命令を書かずに流すと出る）。appfix スキルから使う。
// このアプリのビルドと検査の用意（検査用のビルド、検査用の DB）の手順は ../qa.fix.js、写すリポジトリなどの値は ../qa.config.json の fix
process.env.QA_CONFIG = require('path').join(__dirname, '../qa.config.json');
require('./qa-common.js').run('winforms/fix-ws.js');
