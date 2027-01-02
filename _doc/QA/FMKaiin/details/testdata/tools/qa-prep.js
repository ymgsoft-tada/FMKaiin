// 本体は、共通の検査の道具（qa-common スキルの tools/winforms/qa-prep.js）。ここは、このアプリの設定（../qa.config.json）を渡して、それを読み込むだけ。
// fix-ws.js の run が使う（needs・prepare・Stop）。使い方と、流す側が渡すものは、本体の先頭の説明。
// このアプリの用意の手順（読ませるファイルの作り方の表、SU のパスワード、表の書き出し など）は ../qa.prep.js
const common = require('./qa-common.js');
process.env.QA_CONFIG = require('path').join(__dirname, '../qa.config.json');
common.run('winforms/qa-prep.js');
module.exports = require(common.file('winforms/qa-prep.js'));
