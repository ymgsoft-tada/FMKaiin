// 本体は、共通の検査の道具（qa-common スキルの tools/winforms/qa-baseline.js）。ここは、このアプリの設定（../qa.config.json）を渡して、それを呼ぶだけ。使い方は、本体の先頭の説明
process.env.QA_CONFIG = require('path').join(__dirname, '../qa.config.json');
require('./qa-common.js').run('winforms/qa-baseline.js');
