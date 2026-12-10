'use strict';
// Pintado común a la terminal propia y al espejo de Windows Terminal. Cada una define leer(), elegida() y dibujar().
const $ = id => document.getElementById(id), vista = $('vista'), elCursor = $('cursor');
const MARGEN = 8, MIN_COLS = 14, FG = '#cccccc', BG = '#0c0c0c';
const PALETA = ['#0c0c0c', '#c50f1f', '#13a10e', '#c19c00', '#0037da', '#881798', '#3a96dd', '#cccccc',
  '#767676', '#e74856', '#16c60c', '#f9f1a5', '#3b78ff', '#b4009e', '#61d6d6', '#f2f2f2'];
for (let i = 0; i < 216; i++) { const n = x => x ? 55 + x * 40 : 0; PALETA.push(`rgb(${n(i / 36 | 0)},${n((i / 6 | 0) % 6)},${n(i % 6)})`); }
for (let i = 0; i < 24; i++) PALETA.push(`rgb(${8 + i * 10},${8 + i * 10},${8 + i * 10})`);

let cw = 8, ch = 19, margenY = MARGEN / 2, corte = null, mapa = [], filasDom = [], pendiente = false;

function medir() {
  const s = document.createElement('span');
  s.textContent = 'M'.repeat(100);
  s.style.cssText = 'position:absolute;visibility:hidden;white-space:pre';
  vista.append(s);
  cw = s.getBoundingClientRect().width / 100;
  s.remove();
}
const columnas = () => Math.max(10, Math.floor((innerWidth - 2 * MARGEN) / cw));
const filas = () => Math.max(3, Math.floor((innerHeight - 2 * margenY) / ch));

// Parte libre de cada fila visual: el lado más ancho que deja la central.
function tramo(v) {
  const C = columnas();
  if (!corte) return { a: 0, n: C };
  const y = margenY + v * ch;
  if (y + ch <= corte.y1 - 5 || y >= corte.y2 + 5) return { a: 0, n: C };
  const ni = Math.max(0, Math.min(C, Math.floor((corte.x1 - 2 * MARGEN) / cw)));
  const der = Math.max(0, Math.ceil(corte.x2 / cw)), nd = Math.max(0, C - der);
  const r = ni >= nd ? { a: 0, n: ni } : { a: der, n: nd };
  return r.n < MIN_COLS ? { a: 0, n: 0 } : r;
}
function ponerCorte(r) {
  const z = devicePixelRatio;
  corte = r && { x1: r.x1 / z, y1: r.y1 / z, x2: r.x2 / z, y2: r.y2 / z }; // ya incluye la separación
}

function pintarFila(i, r) {
  let d = filasDom[i];
  if (!d) { d = filasDom[i] = { el: document.createElement('div'), k: '' }; d.el.className = 'f'; vista.append(d.el); }
  const grupos = [];
  let g = null;
  for (const c of r.cs) {
    const k = c.k + (elegida(c) ? '#' : '');
    // Lo que pueda venir de otra fuente va en su propia celda para no descuadrar la fila.
    const raro = c.w > 1 || c.t.length > 1 || (c.t > 'ɏ' && !(c.t >= '─' && c.t <= '▟'));
    if (g && g.k === k && !raro && !g.raro) { g.t += c.t; g.w += c.w; } else grupos.push(g = { k, t: c.t, w: c.w, raro });
  }
  const clave = r.v + '/' + r.a + '/' + grupos.map(x => x.k + x.w + x.t).join('\u0001');
  if (d.k === clave) return;
  d.k = clave;
  d.el.style.cssText = `top:${margenY + r.v * ch}px;left:${MARGEN + r.a * cw}px;height:${ch}px`;
  d.el.replaceChildren(...grupos.map(x => {
    const s = document.createElement('span'), [fg, bg, a] = x.k.split('|');
    s.textContent = x.t;
    s.style.width = x.w * cw + 'px';
    if (fg) s.style.color = fg;
    if (bg) s.style.background = bg;
    if (a.includes('b')) s.style.fontWeight = 700;
    if (a.includes('d')) s.style.opacity = .6;
    if (a.includes('i')) s.style.fontStyle = 'italic';
    if (a.includes('u') || a.includes('s')) s.style.textDecoration = (a.includes('u') ? 'underline ' : '') + (a.includes('s') ? 'line-through' : '');
    if (a.includes('#')) { s.style.background = '#264f78'; s.style.color = '#fff'; }
    return s;
  }));
}

function pintarTodo() {
  mapa.forEach((x, i) => pintarFila(i, x));
  for (let i = mapa.length; i < filasDom.length; i++) filasDom[i].el.remove();
  filasDom.length = mapa.length;
}

function pintarCursor(cur, escondido, foco) {
  // Cursor: en su celda o, si cayó más allá del texto o en un espacio absorbido por el corte, tras la anterior.
  let pos = null;
  for (const x of mapa) {
    if (!x.cs.length && x.p.f === cur.f) pos = { v: x.v, x: x.a };
    let w = 0;
    for (const c of x.cs) {
      if (c.f === cur.f && c.c <= cur.c) pos = { v: x.v, x: x.a + w + (c.c === cur.c ? 0 : c.w) };
      w += c.w;
    }
  }
  const oculto = !pos || escondido;
  elCursor.className = foco ? 'si' : 'no';
  elCursor.style.cssText = oculto ? 'display:none' : `left:${MARGEN + pos.x * cw}px;top:${margenY + pos.v * ch}px;width:${cw}px;height:${ch}px`;
}
function pedir() { if (!pendiente) { pendiente = true; requestAnimationFrame(dibujar); } }
