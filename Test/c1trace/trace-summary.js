// trace.log を短くして表示する。明細（Detail）の StartSection・PrintSection が続く所は、1 行にまとめる
const fs=require('fs');const lines=fs.readFileSync(process.argv[2],'utf8').split(/\r?\n/).filter(Boolean);
const out=[];let run=null;
const get=(p,k)=>{const x=p.find(v=>v.startsWith(k+'='));return x?x.slice(k.length+1):''};
const flush=()=>{ if(!run) return; out.push(`      Detail ×${run.rows} 行 [${run.pattern}]  c1page=${run.c1a}${run.c1a!==run.c1b?'→'+run.c1b:''}  repPage=${run.rpa}${run.rpa!==run.rpb?'→'+run.rpb:''}  line=${run.la}→${run.lb}  (seq ${run.sa}-${run.sb})`); run=null; };
for(const l of lines){ const p=l.split('\t');
  if(p[2]==='EV' && get(p,'sec')==='Detail' && (p[3]==='StartSection'||p[3]==='PrintSection')){
    const c1=get(p,'c1page'), rp=get(p,'repPage'), ln=get(p,'line');
    if(!run) run={rows:0,seqs:[],c1a:c1,rpa:rp,la:ln,sa:p[0],pattern:''};
    if(run.pattern.length<8) run.pattern+=(p[3]==='StartSection'?'S':'P');
    if(p[3]==='PrintSection') run.rows++;
    run.c1b=c1; run.rpb=rp; run.lb=ln; run.sb=p[0]; continue; }
  flush();
  if(p[2]==='EV') out.push(`${p[0].padStart(4)} t${p[1]} ${p[3].padEnd(12)} ${p[4]} c1page=${get(p,'c1page')} sec=${get(p,'sec')} repPage=${get(p,'repPage')} line=${get(p,'line')}${p[3]==='StartReport'?' '+p[5]:''}`);
  else out.push(`${p[0].padStart(4)} t${p[1]} ${p.slice(2).join(' ')}`);
}
flush(); console.log(out.join('\n'));
