// 本体は、共通の検査の道具（qa-common スキルの tools/winforms/qa-gallery.js）。ここは、このアプリの設定（../qa.config.json）を渡して、それを呼ぶだけ。使い方は、本体の先頭の説明
// このアプリでの決まりは decisions.md の D-26。撮るシナリオは scenarios/SHOT/ にある。SHOT-04 は管理者でしか開けない画面なので、<SUのパスワード> を埋めた写しを流す
process.env.QA_CONFIG = require('path').join(__dirname, '../qa.config.json');
require('./qa-common.js').run('winforms/qa-gallery.js');
