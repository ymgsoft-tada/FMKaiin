// PDF の描画命令を、ページごとの一覧（文字・線・四角・画像）に直して出力する。
//
// 使い方:
//   node pdf-drawlist.js <PDF> [--pages 1-3] [--json] [--out <ファイル>]
//
// 出力（既定は、1 行に 1 つの命令。タブ区切り）:
//   P    <ページ番号> <幅pt> <高さpt>
//   T    <x> <y> <文字の大きさpt> <フォント名> <文字>          x・y は、文字の基線の左端
//   L    <x1> <y1> <x2> <y2> <線の太さpt> <破線> <色>
//   R    <x> <y> <幅> <高さ> <fill|stroke|both> <色>           四角。x・y は左上
//   C    <x> <y> <幅> <高さ> <fill|stroke|both> <色>           曲線を含む図形（外接する四角）
//   I    <x> <y> <幅> <高さ> <名前>                             画像
//   座標の単位はポイント（1/72 インチ）。原点はページの左上で、y は下向き。
//
// 対象は、C1FlexReport（PdfFilter）が作る PDF と、新しい帳票エンジンが SkiaSharp で書く PDF。次のものだけを読む:
//   オブジェクトがそのまま並んだ PDF（オブジェクト ストリームは読まない）、FlateDecode の内容ストリーム、
//   Type0 フォントの ToUnicode、線の太さ（w と、SkiaSharp が使う ExtGState の /LW）。読めない命令は無視する。
'use strict';
const fs = require('fs');
const zlib = require('zlib');

const args = process.argv.slice(2);
if (args.length === 0) { console.error('usage: node pdf-drawlist.js <pdf> [--pages a-b] [--json] [--out file]'); process.exit(2); }
const file = args[0];
let pageFrom = 1, pageTo = Infinity, asJson = false, outFile = null;
for (let i = 1; i < args.length; i++) {
  if (args[i] === '--pages') { const m = /^(\d+)(?:-(\d+))?$/.exec(args[++i]); pageFrom = +m[1]; pageTo = m[2] ? +m[2] : +m[1]; }
  else if (args[i] === '--json') asJson = true;
  else if (args[i] === '--out') outFile = args[++i];
}

const buf = fs.readFileSync(file);
const raw = buf.toString('latin1');

// ---- オブジェクトの位置を集める ----
const objs = new Map();   // 番号 → { start, end }（"n g obj" の直後から "endobj" の手前まで）
{
  const re = /(\d+)\s+(\d+)\s+obj\b/g;
  let m;
  while ((m = re.exec(raw)) !== null) {
    const start = m.index + m[0].length;
    // ストリームの中に "endobj" や "obj" の文字が現れることがあるので、ストリームは長さで飛ばす
    let end;
    const sIdx = raw.indexOf('stream', start);
    const eIdx = raw.indexOf('endobj', start);
    if (sIdx >= 0 && sIdx < eIdx) {
      const es = raw.indexOf('endstream', sIdx);
      end = raw.indexOf('endobj', es);
    } else {
      end = eIdx;
    }
    if (end < 0) break;
    objs.set(+m[1], { start, end });
    re.lastIndex = end + 6;
  }
}

function objText(num) {
  const o = objs.get(num);
  if (!o) return null;
  const sIdx = raw.indexOf('stream', o.start);
  const dictEnd = (sIdx >= 0 && sIdx < o.end) ? sIdx : o.end;
  return raw.slice(o.start, dictEnd);
}

function objStream(num) {
  const o = objs.get(num);
  if (!o) return null;
  const sIdx = raw.indexOf('stream', o.start);
  if (sIdx < 0 || sIdx >= o.end) return null;
  let b = sIdx + 6;
  if (buf[b] === 13) b++;
  if (buf[b] === 10) b++;
  const dict = raw.slice(o.start, sIdx);
  let len = null;
  const lm = /\/Length\s+(\d+)(\s+\d+\s+R)?/.exec(dict);
  if (lm) {
    len = +lm[1];
    if (lm[2]) { const t = objText(+lm[1]); len = t ? parseInt(t.trim(), 10) : null; }
  }
  let e = (len !== null && !isNaN(len)) ? b + len : raw.indexOf('endstream', b);
  let data = buf.slice(b, e);
  if (/\/FlateDecode/.test(dict)) {
    // C1 の ToUnicode のストリームは、圧縮の終わりの印が無い。途中までで終わっていても、読めた分を使う
    const opt = { finishFlush: zlib.constants.Z_SYNC_FLUSH };
    try { data = zlib.inflateSync(data, opt); }
    catch (x) { data = zlib.inflateSync(buf.slice(b, raw.indexOf('endstream', b)), opt); }
  }
  return data;
}

// "/Key 12 0 R" の参照先の番号。無ければ null
function refOf(dict, key) {
  const m = new RegExp('/' + key + '\\s+(\\d+)\\s+\\d+\\s+R').exec(dict);
  return m ? +m[1] : null;
}

// "/Key << ... >>" か "/Key n 0 R" の辞書の文字を返す
function dictOf(dict, key) {
  const r = refOf(dict, key);
  if (r !== null) return objText(r);
  const i = dict.indexOf('/' + key);
  if (i < 0) return null;
  const s = dict.indexOf('<<', i);
  if (s < 0) return null;
  let depth = 0;
  for (let p = s; p < dict.length - 1; p++) {
    if (dict[p] === '<' && dict[p + 1] === '<') { depth++; p++; }
    else if (dict[p] === '>' && dict[p + 1] === '>') { depth--; p++; if (depth === 0) return dict.slice(s, p + 1); }
  }
  return null;
}

// ---- ページの並び ----
const pages = [];
{
  let rootNum = null;
  const tm = /\/Root\s+(\d+)\s+\d+\s+R/.exec(raw.slice(Math.max(0, raw.length - 4096))) || /\/Root\s+(\d+)\s+\d+\s+R/.exec(raw);
  if (tm) rootNum = +tm[1];
  const walk = (num, inherited) => {
    const d = objText(num);
    if (!d) return;
    const mb = /\/MediaBox\s*\[\s*([-\d.]+)\s+([-\d.]+)\s+([-\d.]+)\s+([-\d.]+)\s*\]/.exec(d);
    const inh = Object.assign({}, inherited);
    if (mb) inh.box = [+mb[1], +mb[2], +mb[3], +mb[4]];
    if (/\/Resources/.test(d)) inh.res = dictOf(d, 'Resources');
    if (/\/Type\s*\/Pages\b/.test(d)) {
      const km = /\/Kids\s*\[([^\]]*)\]/.exec(d);
      if (km) { const re = /(\d+)\s+\d+\s+R/g; let m; while ((m = re.exec(km[1])) !== null) walk(+m[1], inh); }
    } else {
      const contents = [];
      const cm = /\/Contents\s*\[([^\]]*)\]/.exec(d);
      if (cm) { const re = /(\d+)\s+\d+\s+R/g; let m; while ((m = re.exec(cm[1])) !== null) contents.push(+m[1]); }
      else { const r = refOf(d, 'Contents'); if (r !== null) contents.push(r); }
      pages.push({ num, box: inh.box || [0, 0, 595.276, 841.89], res: inh.res || '', contents });
    }
  };
  const root = objText(rootNum);
  walk(refOf(root, 'Pages'), {});
}

// ---- フォント（ToUnicode）----
const fontCache = new Map();  // フォントのオブジェクト番号 → { name, map(Map<int,string>), twoByte }
function loadFont(num) {
  if (fontCache.has(num)) return fontCache.get(num);
  const d = objText(num) || '';
  const nm = /\/BaseFont\s*\/([^\s\/\[\]<>()]+)/.exec(d);
  const font = { name: nm ? nm[1].replace(/#([0-9A-Fa-f]{2})/g, (_, h) => String.fromCharCode(parseInt(h, 16))) : '?', map: null, twoByte: /\/Subtype\s*\/Type0\b/.test(d) };
  const tu = refOf(d, 'ToUnicode');
  if (tu !== null) {
    const cmap = objStream(tu).toString('latin1');
    const map = new Map();
    const hexToStr = (h) => { let s = ''; for (let i = 0; i + 3 < h.length + 1 && i < h.length; i += 4) s += String.fromCharCode(parseInt(h.substr(i, 4), 16)); return s; };
    let m;
    const reChar = /beginbfchar([\s\S]*?)endbfchar/g;
    while ((m = reChar.exec(cmap)) !== null) {
      const re = /<([0-9A-Fa-f]+)>\s*<([0-9A-Fa-f]+)>/g; let p;
      while ((p = re.exec(m[1])) !== null) map.set(parseInt(p[1], 16), hexToStr(p[2]));
    }
    const reRange = /beginbfrange([\s\S]*?)endbfrange/g;
    while ((m = reRange.exec(cmap)) !== null) {
      const re = /<([0-9A-Fa-f]+)>\s*<([0-9A-Fa-f]+)>\s*(?:<([0-9A-Fa-f]+)>|\[([^\]]*)\])/g; let p;
      while ((p = re.exec(m[1])) !== null) {
        const a = parseInt(p[1], 16), b = parseInt(p[2], 16);
        if (p[3] !== undefined) { const base = parseInt(p[3], 16); for (let c = a; c <= b; c++) map.set(c, String.fromCodePoint(base + (c - a))); }
        else { const items = p[4].match(/<([0-9A-Fa-f]+)>/g) || []; for (let c = a; c <= b && c - a < items.length; c++) map.set(c, hexToStr(items[c - a].slice(1, -1))); }
      }
    }
    font.map = map;
  }
  fontCache.set(num, font);
  return font;
}

function fontsOfPage(page) {
  const fonts = new Map();
  const fd = dictOf(page.res || '', 'Font') || '';
  const re = /\/([^\s\/]+)\s+(\d+)\s+\d+\s+R/g; let m;
  while ((m = re.exec(fd)) !== null) fonts.set(m[1], loadFont(+m[2]));
  return fonts;
}

// ---- 内容ストリームの字句解析 ----
function* tokens(s) {
  let i = 0; const n = s.length;
  const isWs = (c) => c === ' ' || c === '\n' || c === '\r' || c === '\t' || c === '\f' || c === '\0';
  const isDelim = (c) => '()<>[]{}/%'.indexOf(c) >= 0;
  while (i < n) {
    const c = s[i];
    if (isWs(c)) { i++; continue; }
    if (c === '%') { while (i < n && s[i] !== '\n' && s[i] !== '\r') i++; continue; }
    if (c === '(') {
      let depth = 1, out = ''; i++;
      while (i < n && depth > 0) {
        const ch = s[i];
        if (ch === '\\') {
          const nx = s[i + 1];
          if (nx === 'n') { out += '\n'; i += 2; }
          else if (nx === 'r') { out += '\r'; i += 2; }
          else if (nx === 't') { out += '\t'; i += 2; }
          else if (nx === 'b') { out += '\b'; i += 2; }
          else if (nx === 'f') { out += '\f'; i += 2; }
          else if (nx >= '0' && nx <= '7') { let o = ''; let k = i + 1; while (k < n && o.length < 3 && s[k] >= '0' && s[k] <= '7') o += s[k++]; out += String.fromCharCode(parseInt(o, 8) & 255); i = k; }
          else if (nx === '\r') { i += (s[i + 2] === '\n') ? 3 : 2; }
          else if (nx === '\n') { i += 2; }
          else { out += nx; i += 2; }
        } else if (ch === '(') { depth++; out += ch; i++; }
        else if (ch === ')') { depth--; if (depth > 0) out += ch; i++; }
        else { out += ch; i++; }
      }
      yield { t: 'str', v: out }; continue;
    }
    if (c === '<' && s[i + 1] !== '<') {
      const e = s.indexOf('>', i); const hex = s.slice(i + 1, e).replace(/\s+/g, '');
      let out = ''; for (let k = 0; k < hex.length; k += 2) out += String.fromCharCode(parseInt((hex.substr(k, 2) + '0').slice(0, 2), 16));
      i = e + 1; yield { t: 'str', v: out }; continue;
    }
    if (c === '<' || c === '>') { i += 2; yield { t: 'op', v: c + c }; continue; }
    if (c === '[') { i++; yield { t: '[' }; continue; }
    if (c === ']') { i++; yield { t: ']' }; continue; }
    if (c === '/') { let k = i + 1; while (k < n && !isWs(s[k]) && !isDelim(s[k])) k++; yield { t: 'name', v: s.slice(i + 1, k) }; i = k; continue; }
    let k = i; while (k < n && !isWs(s[k]) && !isDelim(s[k])) k++;
    if (k === i) { i++; continue; }
    const w = s.slice(i, k); i = k;
    if (/^[-+]?(\d+\.?\d*|\.\d+)$/.test(w)) yield { t: 'num', v: parseFloat(w) }; else yield { t: 'op', v: w };
  }
}

const mul = (a, b) => [a[0] * b[0] + a[1] * b[2], a[0] * b[1] + a[1] * b[3], a[2] * b[0] + a[3] * b[2], a[2] * b[1] + a[3] * b[3], a[4] * b[0] + a[5] * b[2] + b[4], a[4] * b[1] + a[5] * b[3] + b[5]];
const apply = (m, x, y) => [m[0] * x + m[2] * y + m[4], m[1] * x + m[3] * y + m[5]];
const r3 = (v) => Math.round(v * 1000) / 1000;
const colorText = (c) => c ? c.map((v) => Math.round(v * 255)).join(',') : '';

function decode(font, s) {
  if (!font) return s;
  let out = '';
  if (font.twoByte) {
    for (let i = 0; i + 1 < s.length; i += 2) {
      const code = (s.charCodeAt(i) << 8) | s.charCodeAt(i + 1);
      out += (font.map && font.map.has(code)) ? font.map.get(code) : '�';
    }
  } else {
    for (let i = 0; i < s.length; i++) {
      const code = s.charCodeAt(i);
      out += (font.map && font.map.has(code)) ? font.map.get(code) : s[i];
    }
  }
  return out;
}

// ページが使う描画の設定（ExtGState）のうち、線の太さ（/LW）を持つもの。名前 → 太さ。
// SkiaSharp の PDF は、線の太さを w ではなく、gs で設定を呼び出して指定する
function gstatesOfPage(page) {
  const out = new Map();
  const gd = dictOf(page.res || '', 'ExtGState') || '';
  const re = /\/([^\s\/]+)\s+(\d+)\s+\d+\s+R/g; let m;
  while ((m = re.exec(gd)) !== null) {
    const lw = /\/LW\s+([-+]?[\d.]+)/.exec(objText(+m[2]) || '');
    if (lw) out.set(m[1], parseFloat(lw[1]));
  }
  return out;
}

function drawList(page) {
  const H = page.box[3] - page.box[1];
  const fonts = fontsOfPage(page);
  const gstates = gstatesOfPage(page);
  let content = '';
  for (const c of page.contents) { const d = objStream(c); if (d) content += d.toString('latin1') + '\n'; }
  const items = [];
  const flip = (p) => [r3(p[0] - page.box[0]), r3(H - (p[1] - page.box[1]))];

  let gs = { ctm: [1, 0, 0, 1, 0, 0], fill: [0, 0, 0], stroke: [0, 0, 0], lw: 1, dash: '', font: null, fontName: '', size: 0, tc: 0, tz: 100, clip: null };
  const stack = [];
  let tm = [1, 0, 0, 1, 0, 0], tlm = [1, 0, 0, 1, 0, 0];
  let path = [];        // { k:'m'|'l'|'c'|'re'|'h', pts:[...] }
  let pendingClip = false;   // W・W* の後。次に道を終える命令で、いまの道を切り取りの範囲にする
  let ops = [];

  const scale = (m) => Math.sqrt(Math.abs(m[0] * m[3] - m[1] * m[2]));
  const flushPath = (mode) => {
    if (path.length === 0) return;
    const color = (mode === 'stroke') ? gs.stroke : gs.fill;
    const hasCurve = path.some((p) => p.k === 'c');
    const rects = path.filter((p) => p.k === 're');
    if (!hasCurve && rects.length === path.length) {
      for (const p of rects) {
        const a = apply(gs.ctm, p.pts[0], p.pts[1]), b = apply(gs.ctm, p.pts[0] + p.pts[2], p.pts[1] + p.pts[3]);
        const fa = flip(a), fb = flip(b);
        items.push({ t: 'R', x: Math.min(fa[0], fb[0]), y: Math.min(fa[1], fb[1]), w: r3(Math.abs(fb[0] - fa[0])), h: r3(Math.abs(fb[1] - fa[1])), mode, color: colorText(color), lw: mode === 'fill' ? 0 : r3(gs.lw * scale(gs.ctm)) });
      }
    } else if (!hasCurve && mode === 'stroke') {
      let cur = null, start = null;
      for (const p of path) {
        if (p.k === 'm') { cur = [p.pts[0], p.pts[1]]; start = cur; }
        else if (p.k === 'l' && cur) {
          const a = flip(apply(gs.ctm, cur[0], cur[1])), b = flip(apply(gs.ctm, p.pts[0], p.pts[1]));
          items.push({ t: 'L', x1: a[0], y1: a[1], x2: b[0], y2: b[1], lw: r3(gs.lw * scale(gs.ctm)), dash: gs.dash, color: colorText(gs.stroke) });
          cur = [p.pts[0], p.pts[1]];
        } else if (p.k === 'h' && cur && start) {
          const a = flip(apply(gs.ctm, cur[0], cur[1])), b = flip(apply(gs.ctm, start[0], start[1]));
          if (a[0] !== b[0] || a[1] !== b[1]) items.push({ t: 'L', x1: a[0], y1: a[1], x2: b[0], y2: b[1], lw: r3(gs.lw * scale(gs.ctm)), dash: gs.dash, color: colorText(gs.stroke) });
          cur = start;
        } else if (p.k === 're') {
          const a = flip(apply(gs.ctm, p.pts[0], p.pts[1])), b = flip(apply(gs.ctm, p.pts[0] + p.pts[2], p.pts[1] + p.pts[3]));
          items.push({ t: 'R', x: Math.min(a[0], b[0]), y: Math.min(a[1], b[1]), w: r3(Math.abs(b[0] - a[0])), h: r3(Math.abs(b[1] - a[1])), mode, color: colorText(color), lw: r3(gs.lw * scale(gs.ctm)) });
        }
      }
    } else {
      let x0 = Infinity, y0 = Infinity, x1 = -Infinity, y1 = -Infinity;
      const add = (x, y) => { const f = flip(apply(gs.ctm, x, y)); x0 = Math.min(x0, f[0]); y0 = Math.min(y0, f[1]); x1 = Math.max(x1, f[0]); y1 = Math.max(y1, f[1]); };
      for (const p of path) {
        if (p.k === 're') { add(p.pts[0], p.pts[1]); add(p.pts[0] + p.pts[2], p.pts[1] + p.pts[3]); }
        else for (let i = 0; i + 1 < p.pts.length; i += 2) add(p.pts[i], p.pts[i + 1]);
      }
      if (x0 !== Infinity) items.push({ t: 'C', x: r3(x0), y: r3(y0), w: r3(x1 - x0), h: r3(y1 - y0), mode, color: colorText(color), lw: mode === 'fill' ? 0 : r3(gs.lw * scale(gs.ctm)), curve: hasCurve });
    }
    path = [];
  };

  const showText = (str) => {
    const m = mul(tm, gs.ctm);
    const p = flip([m[4], m[5]]);
    const size = r3(gs.size * Math.sqrt(Math.abs(m[0] * m[3] - m[1] * m[2])));
    const angle = r3(Math.atan2(m[1], m[0]) * 180 / Math.PI);
    const it = { t: 'T', x: p[0], y: p[1], size, font: gs.fontName, text: decode(gs.font, str), color: colorText(gs.fill) };
    if (angle !== 0) it.angle = angle;
    if (gs.tc !== 0) it.tc = r3(gs.tc * scale(m));
    if (gs.tz !== 100) it.tz = gs.tz;
    if (gs.clip) it.clip = gs.clip;
    items.push(it);
  };

  const applyClip = () => {
    let x0 = Infinity, y0 = Infinity, x1 = -Infinity, y1 = -Infinity;
    const add = (x, y) => { const q = flip(apply(gs.ctm, x, y)); x0 = Math.min(x0, q[0]); y0 = Math.min(y0, q[1]); x1 = Math.max(x1, q[0]); y1 = Math.max(y1, q[1]); };
    for (const p of path) {
      if (p.k === 're') { add(p.pts[0], p.pts[1]); add(p.pts[0] + p.pts[2], p.pts[1] + p.pts[3]); }
      else for (let k = 0; k + 1 < p.pts.length; k += 2) add(p.pts[k], p.pts[k + 1]);
    }
    if (x0 === Infinity) return;
    if (gs.clip) { x0 = Math.max(x0, gs.clip[0]); y0 = Math.max(y0, gs.clip[1]); x1 = Math.min(x1, gs.clip[2]); y1 = Math.min(y1, gs.clip[3]); }
    gs.clip = [r3(x0), r3(y0), r3(x1), r3(y1)];
  };

  for (const tk of tokens(content)) {
    if (tk.t !== 'op') { ops.push(tk); continue; }
    // 道を終える命令の前に、切り取りの指定（W）が出ていたら、その道を切り取りの範囲にする
    if (pendingClip && ['S', 's', 'f', 'F', 'f*', 'B', 'B*', 'b', 'b*', 'n'].indexOf(tk.v) >= 0) { applyClip(); pendingClip = false; }
    const nums = ops.filter((o) => o.t === 'num').map((o) => o.v);
    switch (tk.v) {
      case 'q': stack.push(Object.assign({}, gs, { ctm: gs.ctm.slice() })); break;
      case 'Q': if (stack.length) gs = stack.pop(); break;
      case 'cm': if (nums.length >= 6) gs.ctm = mul(nums.slice(-6), gs.ctm); break;
      case 'w': gs.lw = nums[nums.length - 1]; break;
      case 'gs': { const nm = ops.filter((o) => o.t === 'name').pop(); if (nm && gstates.has(nm.v)) gs.lw = gstates.get(nm.v); break; }
      case 'd': {
        const s = ops.findIndex((o) => o.t === '['), e = ops.findIndex((o) => o.t === ']');
        const arr = (s >= 0 && e > s) ? ops.slice(s + 1, e).filter((o) => o.t === 'num').map((o) => r3(o.v * scale(gs.ctm))) : [];
        gs.dash = arr.join(' ');
        break;
      }
      case 'rg': case 'sc': case 'scn': if (nums.length >= 3) gs.fill = nums.slice(-3); else if (nums.length === 1) gs.fill = [nums[0], nums[0], nums[0]]; break;
      case 'RG': case 'SC': case 'SCN': if (nums.length >= 3) gs.stroke = nums.slice(-3); else if (nums.length === 1) gs.stroke = [nums[0], nums[0], nums[0]]; break;
      case 'g': gs.fill = [nums[0], nums[0], nums[0]]; break;
      case 'G': gs.stroke = [nums[0], nums[0], nums[0]]; break;
      case 'm': path.push({ k: 'm', pts: nums.slice(-2) }); break;
      case 'l': path.push({ k: 'l', pts: nums.slice(-2) }); break;
      case 'c': path.push({ k: 'c', pts: nums.slice(-6) }); break;
      case 'v': case 'y': path.push({ k: 'c', pts: nums.slice(-4) }); break;
      case 're': path.push({ k: 're', pts: nums.slice(-4) }); break;
      case 'h': path.push({ k: 'h', pts: [] }); break;
      case 'S': flushPath('stroke'); break;
      case 's': path.push({ k: 'h', pts: [] }); flushPath('stroke'); break;
      case 'f': case 'F': case 'f*': flushPath('fill'); break;
      case 'B': case 'B*': case 'b': case 'b*': flushPath('both'); break;
      case 'n': path = []; break;
      case 'W': case 'W*': pendingClip = true; break;
      case 'BT': tm = [1, 0, 0, 1, 0, 0]; tlm = [1, 0, 0, 1, 0, 0]; break;
      case 'ET': break;
      case 'Tf': {
        const nm = ops.find((o) => o.t === 'name');
        gs.size = nums[nums.length - 1];
        if (nm) { gs.font = fonts.get(nm.v) || null; gs.fontName = gs.font ? gs.font.name : nm.v; }
        break;
      }
      case 'Tc': gs.tc = nums[nums.length - 1]; break;
      case 'Tz': gs.tz = nums[nums.length - 1]; break;
      case 'Td': case 'TD': if (nums.length >= 2) { tlm = mul([1, 0, 0, 1, nums[nums.length - 2], nums[nums.length - 1]], tlm); tm = tlm.slice(); } break;
      case 'Tm': if (nums.length >= 6) { tlm = nums.slice(-6); tm = tlm.slice(); } break;
      case 'Tj': case "'": case '"': { const s = ops.filter((o) => o.t === 'str').pop(); if (s) showText(s.v); break; }
      case 'TJ': {
        // 文字と文字の間の送り（数値）は、字間の調整。最初の文字の位置と、つないだ文字だけを出す
        let s = ''; let adj = 0;
        for (const o of ops) { if (o.t === 'str') s += o.v; else if (o.t === 'num') adj++; }
        showText(s);
        if (adj > 0) items[items.length - 1].kern = adj;
        break;
      }
      case 'Do': {
        const nm = ops.find((o) => o.t === 'name');
        const a = flip(apply(gs.ctm, 0, 0)), b = flip(apply(gs.ctm, 1, 1));
        items.push({ t: 'I', x: Math.min(a[0], b[0]), y: Math.min(a[1], b[1]), w: r3(Math.abs(b[0] - a[0])), h: r3(Math.abs(b[1] - a[1])), name: nm ? nm.v : '' });
        break;
      }
      default: break;
    }
    ops = [];
  }
  return { width: r3(page.box[2] - page.box[0]), height: r3(H), items };
}

const out = [];
const last = Math.min(pageTo, pages.length);
for (let p = pageFrom; p <= last; p++) {
  const dl = drawList(pages[p - 1]);
  if (asJson) { out.push(JSON.stringify({ page: p, width: dl.width, height: dl.height, items: dl.items })); continue; }
  out.push(['P', p, dl.width, dl.height].join('\t'));
  for (const it of dl.items) {
    if (it.t === 'T') out.push(['T', it.x, it.y, it.size, it.font, it.text.replace(/\t/g, ' '), it.angle !== undefined ? 'angle=' + it.angle : '', it.tc !== undefined ? 'tc=' + it.tc : '', it.clip !== undefined ? 'clip=' + it.clip.join(',') : '', it.kern !== undefined ? 'kern=' + it.kern : '', it.color !== '0,0,0' ? 'color=' + it.color : ''].filter((v, i) => i < 6 || v !== '').join('\t'));
    else if (it.t === 'L') out.push(['L', it.x1, it.y1, it.x2, it.y2, it.lw, it.dash === '' ? '-' : it.dash, it.color].join('\t'));
    else if (it.t === 'R' || it.t === 'C') out.push([it.t, it.x, it.y, it.w, it.h, it.mode, it.color, it.lw].join('\t'));
    else if (it.t === 'I') out.push(['I', it.x, it.y, it.w, it.h, it.name].join('\t'));
  }
}
const text = out.join('\n') + '\n';
if (outFile) fs.writeFileSync(outFile, text, 'utf8'); else process.stdout.write(text);
if (pages.length === 0) { console.error('ページが見つかりません'); process.exit(1); }
