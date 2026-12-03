'use strict';
const abajo = $('abajo'), enviar = o => chrome.webview.postMessage(o);
let arriba = null, sel = null, rect = null;

const term = new Terminal({
  allowProposedApi: true, scrollback: 10000, fontFamily: 'Cascadia Mono, Consolas, monospace', fontSize: 16,
  windowsPty: { backend: 'conpty', buildNumber: 26200 }, theme: { foreground: FG, background: BG },
});
term.loadAddon(new Unicode11Addon.Unicode11Addon());
term.unicode.activeVersion = '11';
term.open($('motor')); // interpreta los códigos y recoge el teclado; lo que se ve lo pinta dibujar()


const alterna = () => term.buffer.active.type === 'alternate';
// Para programas a pantalla completa: el mayor rectángulo libre.
function rectangulo() {
  const H = filas();
  let mejor = { a: 0, n: columnas(), v: 0, h: H }, area = -1;
  for (let i = 0; i < H; i++) {
    let a = 0, b = Infinity;
    for (let j = i; j < H; j++) {
      const t = tramo(j);
      a = Math.max(a, t.a); b = Math.min(b, t.a + t.n);
      if (b - a < MIN_COLS) break;
      if ((b - a) * (j - i + 1) > area) { area = (b - a) * (j - i + 1); mejor = { a, n: b - a, v: i, h: j - i + 1 }; }
    }
  }
  return mejor;
}

let tRed = 0, ultTam = '';
function redimensionar() {
  clearTimeout(tRed);
  tRed = setTimeout(() => {
    rect = alterna() ? rectangulo() : null;
    const c = rect ? rect.n : columnas(), f = rect ? Math.max(3, rect.h) : filas();
    if (ultTam !== c + 'x' + f) { ultTam = c + 'x' + f; term.resize(c, f); enviar({ t: 'tamano', c, f }); }
    pedir();
  }, 120);
}

const hex = n => '#' + n.toString(16).padStart(6, '0');
function leer(f) {
  const l = term.buffer.active.getLine(f), cs = [];
  if (!l) return cs;
  const n = Math.min(l.length, term.cols);
  let q;
  for (let c = 0; c < n; c++) {
    q = l.getCell(c, q);
    const w = q.getWidth();
    if (!w) continue;
    const t = q.getChars() || ' ';
    let fg = q.isFgDefault() ? '' : q.isFgPalette() ? PALETA[q.getFgColor()] : hex(q.getFgColor());
    let bg = q.isBgDefault() ? '' : q.isBgPalette() ? PALETA[q.getBgColor()] : hex(q.getBgColor());
    if (q.isInverse()) [fg, bg] = [bg || BG, fg || FG];
    if (q.isInvisible()) fg = 'transparent';
    const k = fg + '|' + bg + '|' + (q.isBold() ? 'b' : '') + (q.isDim() ? 'd' : '') + (q.isItalic() ? 'i' : '') + (q.isUnderline() ? 'u' : '') + (q.isStrikethrough() ? 's' : '');
    cs.push({ f, c, t, w, k, b: t === ' ' && !q.isInverse(), fondo: !!bg });
  }
  return cs;
}
const envuelta = f => !!term.buffer.active.getLine(f)?.isWrapped;

const antes = (a, b) => a.f < b.f || (a.f === b.f && a.c < b.c);
const orden = () => antes(sel.b, sel.a) ? [sel.b, sel.a] : [sel.a, sel.b];
function elegida(c) {
  if (!sel || !sel.b) return false;
  const [x, y] = orden();
  return !antes(c, x) && !antes(y, c);
}

function dibujar() {
  pendiente = false;
  const B = term.buffer.active, H = filas(), cur = { f: B.baseY + B.cursorY, c: B.cursorX };
  let r;
  if (alterna()) {
    const q = rect || rectangulo();
    r = { vis: [] };
    for (let i = 0; i < term.rows; i++) r.vis.push({ v: q.v + i, a: q.a, cs: leer(B.baseY + i), p: { f: B.baseY + i } });
  } else if (arriba !== null) {
    arriba = Math.max(0, Math.min(arriba, B.baseY + B.cursorY));
    r = Flujo.colocar(Flujo.parrafos(leer, envuelta, arriba, Math.min(B.length - 1, arriba + H), term.cols, !!corte), 0, H, tramo, cur);
  } else {
    let fin = B.length - 1;
    while (fin > cur.f && !leer(fin).some(c => !c.b || c.fondo)) fin--;
    r = Flujo.alFinal(Flujo.parrafos(leer, envuelta, B.baseY, fin, term.cols, !!corte), H, tramo, cur);
  }
  mapa = r.vis;
  pintarTodo();
  pintarCursor(cur, term._core?.coreService?.isCursorHidden, document.hasFocus());
  const t = tramo(H - 1);
  abajo.style.display = arriba === null ? 'none' : 'block';
  abajo.style.left = MARGEN + (t.n ? t.a + t.n / 2 : columnas() / 2) * cw - 45 + 'px';
  abajo.style.top = innerHeight - 46 + 'px';
}

// ---- consola
chrome.webview.addEventListener('message', e => {
  const m = e.data;
  if (m.t === 'texto') term.write(m.s, pedir);
  else if (m.t === 'pegar') { term.paste(m.s); term.focus(); }
  else if (m.t === 'corte') {
    ponerCorte(m.r);
    if (alterna()) redimensionar();
    pedir();
  }
});
term.onData(s => { enviar({ t: 'teclas', s }); });
term.onKey(() => { if (arriba !== null || sel) { arriba = sel = null; pedir(); } });
term.onBinary(s => enviar({ t: 'teclas', s }));
term.onTitleChange(s => enviar({ t: 'titulo', s }));
term.buffer.onBufferChange(() => { arriba = sel = null; redimensionar(); });

function copiar() {
  let s = '';
  if (sel && sel.b) {
    const [x, y] = orden();
    s = Flujo.parrafos(leer, envuelta, x.f, y.f, term.cols, !!corte).map(p => p.cs.filter(elegida).map(c => c.t).join('').trimEnd()).join('\r\n');
  }
  if (s) enviar({ t: 'copiar', s });
  sel = null;
  pedir();
  return !!s;
}

term.attachCustomKeyEventHandler(e => {
  const k = e.key.toLowerCase(), ctrl = e.ctrlKey && !e.altKey;
  const hacer = f => { if (e.type === 'keydown') { e.preventDefault(); f(); } return false; };
  if (ctrl && k === 'c' && (e.shiftKey || (sel && sel.b))) return hacer(copiar);
  if (ctrl && k === 'v') return hacer(() => enviar({ t: 'pegar' }));
  if (k === 'enter' && e.shiftKey && !e.ctrlKey) { e.preventDefault(); return hacer(() => enviar({ t: 'teclas', s: '\x1b\r' })); }
  if (e.shiftKey && k === 'pageup') return hacer(() => rodar(-(filas() >> 1)));
  if (e.shiftKey && k === 'pagedown') return hacer(() => rodar(filas() >> 1));
  return true;
});

// ---- ratón
function celda(e) {
  if (!mapa.length) return null;
  const v = Math.floor((e.clientY - margenY) / ch), x = (e.clientX - MARGEN) / cw;
  const r = mapa.findLast(q => q.v <= v) || mapa[0];
  let w = r.a;
  for (const c of r.cs) { if (x < w + c.w) return c; w += c.w; }
  return r.cs.at(-1) || { f: r.p.f, c: 0 };
}
function ratonApp(e, boton, fin) {
  if (term.modes.mouseTrackingMode === 'none' || !alterna() || e.shiftKey) return false;
  const q = rect || rectangulo(), x = Math.floor((e.clientX - MARGEN) / cw) - q.a + 1, y = Math.floor((e.clientY - margenY) / ch) - q.v + 1;
  if (x >= 1 && y >= 1 && x <= term.cols && y <= term.rows) enviar({ t: 'teclas', s: `\x1b[<${boton};${x};${y}${fin}` });
  return true;
}
function rodar(n) {
  const B = term.buffer.active;
  if (arriba === null && n > 0) return;
  const desde = arriba ?? (mapa[0]?.cs[0]?.f ?? mapa[0]?.p.f ?? B.baseY);
  // Si ya se ve el final, bajar más es volver a seguir la salida.
  const ult = mapa.at(-1);
  if (n > 0 && ult && Math.max(ult.p.f, ult.cs[0]?.f ?? 0) >= B.baseY + B.cursorY) arriba = null;
  else arriba = Math.max(0, desde + n);
  pedir();
}
let arrastrando = false;
vista.addEventListener('mousedown', e => {
  e.preventDefault();
  term.focus();
  if (ratonApp(e, e.button, 'M')) return;
  if (e.button === 2) { if (!copiar()) enviar({ t: 'pegar' }); return; }
  if (e.button !== 0) return;
  const c = celda(e);
  sel = c && { a: c, b: null };
  arrastrando = !!c;
  const r = e.detail === 2 && mapa.find(q => q.cs.includes(c));
  if (r && !c.b) { // doble clic: palabra
    let i = r.cs.indexOf(c), j = i;
    while (i > 0 && !r.cs[i - 1].b) i--;
    while (j < r.cs.length - 1 && !r.cs[j + 1].b) j++;
    sel = { a: r.cs[i], b: r.cs[j] };
    arrastrando = false;
  }
  pedir();
});
addEventListener('mousemove', e => {
  if (!arrastrando || !sel) return;
  const c = celda(e);
  if (c && (sel.b || c.f !== sel.a.f || c.c !== sel.a.c)) { sel.b = c; pedir(); }
});
vista.addEventListener('mouseup', e => { if (!arrastrando) ratonApp(e, e.button, 'm'); });
addEventListener('mouseup', () => { arrastrando = false; });
addEventListener('contextmenu', e => e.preventDefault());
addEventListener('wheel', e => {
  const n = Math.sign(e.deltaY);
  if (!n || ratonApp(e, n < 0 ? 64 : 65, 'M')) return;
  if (alterna()) enviar({ t: 'teclas', s: (n < 0 ? '\x1b[A' : '\x1b[B').repeat(3) });
  else rodar(n * 3);
}, { passive: true });
abajo.addEventListener('mousedown', e => { e.preventDefault(); arriba = null; term.focus(); pedir(); });
addEventListener('focus', () => { term.focus(); pedir(); });
addEventListener('blur', pedir);
addEventListener('resize', redimensionar);

medir();
redimensionar();
term.focus();
