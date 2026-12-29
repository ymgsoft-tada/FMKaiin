// X07 のシナリオを作る。node gen-x07.js <種> <手数> <qa-demo|qa-load> [...]  （3 つずつ並べる。このフォルダーに X07-<種>.txt を書く）
const fs = require("fs");
const path = require("path");
const here = __dirname;
const a = process.argv.slice(2);
if (a.length === 0 || a.length % 3 !== 0) { console.error("引数: <種> <手数> <db> ..."); process.exit(2); }
const inv = path.join(here, "X07-inv.sql").replace(/\//g, "\\");
for (let i = 0; i < a.length; i += 3) {
  const [seed, steps, db] = a.slice(i, i + 3);
  const body = `# X07-${seed} でたらめな入力（種 ${seed}、${steps} 手、${db}）。monkey の keys モードは X06 のドライバーの写しで足した
# 合否: 落ちない・固まらない・err.log に書かれない・DB の不変条件（db-check.sql と X07-inv.sql）が崩れない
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
check-db data\\monkey\\db-check.sql
check-db ${inv}
`;
  fs.writeFileSync(path.join(here, `X07-${seed}.txt`), body, "utf8");
  console.log(`X07-${seed}`);
}
