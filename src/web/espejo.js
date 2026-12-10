'use strict';
// Copia en L de una Windows Terminal: recibe las celdas de su consola y las recoloca.
let marco = null;
margenY = 8;
const elegida = () => false;
// Colores de la consola clásica (BGR) pasados al orden de la paleta.
const ORDEN = [0, 4, 2, 6, 1, 5, 3, 7, 8, 12, 10, 14, 9, 13, 11, 15];

function leer(f) {
  const cs = [], w = marco.w;
  for (let c = 0; c < w; c++) {
    const col = c, i = f * w + c, a = marco.a[i];
    if (a & 0x200) continue; // segunda mitad de un carácter ancho
    let t = marco.s[i] || ' ', ancho = a & 0x100 ? 2 : 1;
    const cod = t.charCodeAt(0);
    if (cod >= 0xD800 && cod <= 0xDBFF) { t += marco.s[i + 1] || ''; ancho = 2; if (!(marco.a[i + 1] & 0x200)) c++; } // emoji o icono: dos celdas
    let fg = a & 15, bg = (a >> 4) & 15;
    if (a & 0x4000) [fg, bg] = [bg, fg];
    // El gris de los mensajes llega redondeado a uno demasiado claro para ser fondo.
    const cb = bg === 0 ? '' : bg === 8 ? '#373737' : PALETA[ORDEN[bg]];
    const cf = fg === 7 && !bg ? '' : PALETA[ORDEN[fg]];
    cs.push({ f, c: col, t, w: ancho, k: cf + '|' + cb + '|' + (a & 0x8000 ? 'u' : ''), b: t === ' ', fondo: !!cb });
  }
  return cs;
}

function dibujar() {
  pendiente = false;
  if (!marco) return;
  const H = filas(), cur = { f: marco.cy, c: marco.cx };
  let fin = marco.h - 1;
  while (fin > cur.f && !leer(fin).some(c => !c.b || c.fondo)) fin--;
  let ps = Flujo.parrafos(leer, () => false, 0, fin, marco.w, !!corte);
  let r = Flujo.alFinal(ps, H, tramo, cur);
  // Si no cabe todo, primero se sacrifican los huecos vacíos largos y no el texto.
  for (let n = 0; n < H && r.vis.length && r.vis[0].p !== ps[0]; n++) {
    let mejor = null;
    for (let i = 0; i < ps.length;) {
      let j = i;
      while (j < ps.length && !Flujo.finTexto(ps[j].cs) && ps[j].f !== cur.f) j++;
      if (j - i > 1 && (!mejor || j - i > mejor.n)) mejor = { i, n: j - i };
      i = Math.max(j, i + 1);
    }
    if (!mejor) break;
    ps = ps.filter((_, i) => i !== mejor.i);
    r = Flujo.alFinal(ps, H, tramo, cur);
  }
  mapa = r.vis;
  pintarTodo();
  pintarCursor(cur, !marco.foco, true); // la consola ajena dice siempre que el cursor está oculto: no sirve de guía
}

chrome.webview.addEventListener('message', e => {
  const m = e.data;
  if (m.t === 'marco') marco = m; else if (m.t === 'corte') ponerCorte(m.r);
  pedir();
});
addEventListener('resize', pedir);
medir();
// Windows Terminal redondea el ancho de celda: con el mismo, caben las mismas columnas.
vista.style.letterSpacing = Math.round(cw) - cw + 'px';
cw = Math.round(cw);
chrome.webview.postMessage({ t: 'lista' });
