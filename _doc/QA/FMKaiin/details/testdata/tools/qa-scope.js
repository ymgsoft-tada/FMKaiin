// 本体は、共通の検査の道具（qa-common スキルの tools/winforms/qa-scope.js）。ここは、このアプリの設定（../qa.config.json）を渡して、それを呼ぶだけ。使い方は、本体の先頭の説明
// このアプリでは、部品のリポジトリ（_Library）があるので、版を 4 つ書く: <前の版> <今の版> <_Library の前の版> <_Library の今の版>
process.env.QA_CONFIG = require('path').join(__dirname, '../qa.config.json');
require('./qa-common.js').run('winforms/qa-scope.js');
