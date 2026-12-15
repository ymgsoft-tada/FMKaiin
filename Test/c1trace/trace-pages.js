// trace.log を帳票ごとに分けて、C1 が実際に 1 ページに置いた明細の行数と、帳票クラスの 1 ページの行数（MaxLine）を比べる。
//
// 使い方: node pages.js <trace.log> [...]
// 見る所は、一括の描画（PDF・印刷。makeOutRep.Render.begin ～ end）。C1 のページ番号（c1page）ごとに、明細の PrintSection を数える。
'use strict';
const fs = require('fs');
const get = (p, k) => { const x = p.find((v) => v.startsWith(k + '=')); return x ? x.slice(k.length + 1) : ''; };

for (const file of process.argv.slice(2)) {
  const lines = fs.readFileSync(file, 'utf8').split(/\r?\n/).filter(Boolean).map((l) => l.split('\t'));
  let rep = null; const reps = [];
  for (const p of lines) {
    if (p[2] === 'CALL' && p[3] === 'LoadReport') {
      rep = { name: p[4], maxLine: +get(p, 'maxLine'), maxPage: +get(p, 'maxPage'), rows: +get(p, 'rows'), batch: null, sections: new Set(), previewPages: 0, previewRows: [], cur: null, loaded: '' };
      reps.push(rep); continue;
    }
    if (!rep) continue;
    if (p[2] === 'CALL' && p[3] === 'LoadReport.loaded') { rep.loaded = p.slice(4).join(' '); continue; }
    if (p[2] === 'CALL' && p[3] === 'makeOutRep.Render.begin') { rep.batch = { perPage: new Map(), pages: 0, startBeforePage: 0, events: 0, endPages: 0 }; rep.inBatch = true; rep.pendingStart = false; continue; }
    if (p[2] === 'CALL' && p[3] === 'makeOutRep.Render.end') { rep.batch.pages = +get(p, 'pages'); rep.inBatch = false; continue; }
    if (p[2] === 'CALL' && p[3] === 'SetCurrentPage') { rep.previewPages++; rep.cur = 0; rep.previewRows.push(0); continue; }
    if (p[2] !== 'EV') continue;
    const sec = get(p, 'sec');
    if (sec !== '' && sec !== 'Undefined') rep.sections.add(sec);
    if (rep.inBatch) {
      rep.batch.events++;
      const c1 = +get(p, 'c1page');
      if (p[3] === 'PrintSection' && sec === 'Detail') {
        rep.batch.perPage.set(c1, (rep.batch.perPage.get(c1) || 0) + 1);
        rep.pendingStart = false;
      }
      // 明細の StartSection の直後に EndPage が来たら、「次のページの最初の行の StartSection が、改ページより先」
      if (p[3] === 'StartSection' && sec === 'Detail') rep.pendingStart = true;
      else if (p[3] === 'EndPage') { rep.batch.endPages++; if (rep.pendingStart) rep.batch.startBeforePage++; rep.pendingStart = false; }
      else if (p[3] === 'StartSection' && sec !== 'Detail' && sec !== 'PageFooter') rep.pendingStart = rep.pendingStart;  // 見出しなどは挟まってよい
    } else if (p[3] === 'PrintSection' && sec === 'Detail' && rep.previewRows.length > 0) {
      rep.previewRows[rep.previewRows.length - 1]++;
    }
  }
  console.log('# ' + file);
  console.log(['帳票', 'MaxLine', '行数', 'MaxPage', 'C1のページ数', '1ページの明細(C1)', '判定', '区画', '先読み', '用紙'].join('\t'));
  for (const r of reps) {
    let per = '-', verdict = '-', pages = '-', ahead = '-';
    if (r.batch) {
      const counts = [...r.batch.perPage.entries()].sort((a, b) => a[0] - b[0]).map((e) => e[1]);
      const hist = new Map(); for (const c of counts) hist.set(c, (hist.get(c) || 0) + 1);
      per = [...hist.entries()].sort((a, b) => b[1] - a[1]).map((e) => e[0] + '行×' + e[1]).join(' ');
      pages = r.batch.pages;
      const bad = counts.filter((c, i) => c !== r.maxLine && !(i === counts.length - 1 && c < r.maxLine));
      verdict = (r.maxLine > 0 && bad.length === 0 && r.batch.pages === r.maxPage) ? '一致' : '★不一致';
      ahead = r.batch.startBeforePage + '/' + Math.max(0, r.batch.endPages - 1);
    }
    console.log([r.name, r.maxLine, r.rows, r.maxPage, pages, per, verdict, [...r.sections].join(','), ahead, r.loaded.replace(/^margin /, '')].join('\t'));
  }
}
