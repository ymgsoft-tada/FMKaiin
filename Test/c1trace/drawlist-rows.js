// 描画の一覧（1 ページ）から、明細の行ごとに、文字（x・大きさ・内容）を並べる
const fs=require('fs');const L=fs.readFileSync(process.argv[2],'utf8').split('\n').filter(l=>l.startsWith('T\t')).map(l=>{const p=l.split('\t');return{x:+p[1],y:+p[2],size:+p[3],text:p[5]}});
const top=+process.argv[3]||100, pitch=+process.argv[4]||13.75;
const rows=new Map();
for(const t of L){ if(t.y<top) continue; const r=Math.floor((t.y-top)/pitch); if(!rows.has(r)) rows.set(r,[]); rows.get(r).push(t); }
for(const [r,ts] of [...rows.entries()].sort((a,b)=>a[0]-b[0])){ console.log(String(r).padStart(2)+': '+ts.sort((a,b)=>a.x-b.x).filter(t=>t.x<330).map(t=>`[x${t.x.toFixed(1)} y${t.y.toFixed(1)} ${t.size}pt]${t.text}`).join(' ')); }
