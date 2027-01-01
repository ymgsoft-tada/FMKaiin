// X07 のシナリオを作る。node gen-x07.js <種> <手数> <qa-demo|qa-load> [...]  （3 つずつ並べる。このフォルダーに X07-<種>.txt を書く）
const fs = require("fs");
const path = require("path");
const here = __dirname;
const a = process.argv.slice(2);
if (a.length === 0 || a.length % 3 !== 0) { console.error("引数: <種> <手数> <db> ..."); process.exit(2); }
const inv = "<シナリオのフォルダー>\\X07-inv.sql";   // 流す前に tools/qa-prep.js が置き換える
for (let i = 0; i < a.length; i += 3) {
  const [seed, steps, db] = a.slice(i, i + 3);
  const body = `# X07-${seed} でたらめな入力（種 ${seed}、${steps} 手、${db}）。monkey の keys モード
#   期待値: 落ちない・固まらない・err.log に書かれない（ドライバーが見る）・DB の不変条件（db-check.sql と X07-inv.sql）が崩れない（product-model の 4 章）
#   keys モードは、実際のキーの道（vkey と同じ）で、数字・英字・記号・Ctrl の組み合わせ・F キーなどを打つ。中身は tools/X07Commands.cs
#db ${db}
#timeout 5400
login 1 mihon
wait-long FormMain2 60
check-db data\\monkey\\db-check.sql
check-db ${inv}
show-sql SELECT COUNT(*) FROM t_kaiin
show-sql SELECT COUNT(*) FROM t_hikiotoshi
show-sql SELECT SUM(Hiki_Cost) FROM t_hikiotoshi
res
monkey ${seed} ${steps} keys
res
show-sql SELECT COUNT(*) FROM t_kaiin
show-sql SELECT COUNT(*) FROM t_hikiotoshi
show-sql SELECT SUM(Hiki_Cost) FROM t_hikiotoshi
must check-db data\\monkey\\db-check.sql
must check-db ${inv}
`;
  fs.writeFileSync(path.join(here, `X07-${seed}.txt`), body, "utf8");
  console.log(`X07-${seed}`);
}
