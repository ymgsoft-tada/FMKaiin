// 2 つの描画の一覧（同じ帳票）を、命令の順に突き合わせて、位置の差（pt）を集計する
const fs=require('fs');const rd=f=>fs.readFileSync(f,'utf8').split('\n').filter(Boolean).map(l=>l.split('\t'));
const a=rd(process.argv[2]), b=rd(process.argv[3]);
console.log('lines', a.length, b.length, 'pages', a.filter(x=>x[0]==='P').length, b.filter(x=>x[0]==='P').length);
const hist=new Map(); let mism=0;
for(let i=0;i<Math.min(a.length,b.length);i++){ const x=a[i],y=b[i]; if(x[0]!==y[0]){mism++; continue;} if(x[0]==='P') continue;
  if(x[0]==='T' && /作成$/.test(x[5])) continue;
  const dx=(+y[1]-+x[1]).toFixed(2), dy=(+y[2]-+x[2]).toFixed(2); const k=x[0]+' dx='+dx+' dy='+dy; hist.set(k,(hist.get(k)||0)+1);
  if(x[0]==='T' && x[5]!==y[5]) mism++; }
console.log('type/text mismatches', mism);
for(const [k,v] of [...hist.entries()].sort((p,q)=>q[1]-p[1]).slice(0,8)) console.log('  '+String(v).padStart(5)+'  '+k);
