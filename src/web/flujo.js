'use strict';
// Reparte las filas del terminal (rectangulares) en una ventana a la que le falta un trozo.
// Celda: {f, c, t, w, k, b, fondo}  fila y columna de origen, texto, ancho, estilo, ¿en blanco?, ¿con fondo de color?
const Flujo = (() => {
  const CAJA = /[─-▟]/;
  const VINETA = /^(?:[-*+•●○◦⎿└❯>✻✽✶✳✢·※☐☒✔✓✗]|\d+[.)])\s+/;

  const finTexto = cs => { let n = cs.length; while (n && cs[n - 1].b) n--; return n; };
  const texto = cs => cs.slice(0, finTexto(cs)).map(c => c.t).join('');
  const sangria = t => t.length - t.trimStart().length;
  // Dónde empieza el texto tras la viñeta: ahí se alinean las líneas siguientes.
  function colgante(t) { const s = sangria(t), m = VINETA.exec(t.slice(s)); return s + (m ? m[0].length : 0); }

  // ¿La fila siguiente es la misma frase, partida por el programa al llegar al borde?
  // Señal: la primera palabra de la siguiente no habría cabido en esta.
  function sigue(a, b, colg, cols) {
    const ta = texto(a), tb = texto(b);
    if (!ta || !tb || CAJA.test(ta) || CAJA.test(tb)) return false;
    const s = sangria(tb), resto = tb.slice(s);
    if (s !== colg || VINETA.test(resto)) return false;
    return ta.length > cols * 0.6 && ta.length + 1 + resto.split(' ')[0].length > cols - 6;
  }

  // Agrupa las filas [ini, fin] en párrafos. Sin corte (unir = false) cada fila va por su cuenta.
  function parrafos(leer, envuelta, ini, fin, cols, unir) {
    const ps = [];
    let p = null, ult = null;
    for (let f = ini; f <= fin; f++) {
      const cs = leer(f);
      if (p && unir && envuelta(f)) { p.cs = p.cs.concat(cs); p.filas++; ult = cs; continue; }
      if (p && unir && sigue(ult, cs, p.colg, cols)) {
        const n = finTexto(p.cs), esp = p.cs[n] || { ...p.cs[n - 1], t: ' ', w: 1, b: true };
        p.cs = p.cs.slice(0, n).concat([esp], cs.slice(p.colg));
        p.filas++; ult = cs; continue;
      }
      p = { f, filas: 1, cs, colg: colgante(texto(cs)) };
      ult = cs;
      ps.push(p);
    }
    return ps;
  }

  const ancho = cs => cs.reduce((s, c) => s + c.w, 0);

  // Las rayas y los huecos largos son elásticos: se encogen en vez de partir la línea.
  function encoger(cs, hueco, cur) {
    let sobra = ancho(cs) - hueco;
    while (sobra > 0) {
      let mejor = null;
      for (let i = 0; i < cs.length;) {
        let j = i + 1;
        while (j < cs.length && cs[j].t === cs[i].t && cs[j].k === cs[i].k) j++;
        const dentro = cur && cs[i].f === cur.f && cur.c >= cs[i].c && cur.c <= cs[j - 1].c;
        const ini = dentro ? i + cur.c - cs[i].c + 1 : i;
        if ((cs[i].b || CAJA.test(cs[i].t)) && j - ini > 4 && (!mejor || j - ini > mejor.n)) mejor = { ini, n: j - ini };
        i = j;
      }
      if (!mejor) break;
      const quita = Math.min(sobra, mejor.n - 2);
      cs = cs.slice(0, mejor.ini + 2).concat(cs.slice(mejor.ini + 2 + quita));
      sobra -= quita;
    }
    return cs;
  }

  // Coloca párrafos desde la fila visual v0 (puede ser negativa). tramo(v) -> {a, n}; n = 0 si ahí no cabe texto.
  function colocar(ps, v0, alto, tramo, cur) {
    const vis = [];
    let v = v0;
    for (const p of ps) {
      let cs = p.cs, n = finTexto(cs);
      // Se conservan los blancos con fondo de color y los que haya hasta el cursor.
      for (let i = cs.length - 1; i >= n; i--) if (cs[i].fondo || (cur && cs[i].f === cur.f && cs[i].c < cur.c)) { n = i + 1; break; }
      cs = cs.slice(0, n);
      let primera = true;
      do {
        while (v >= 0 && v < alto && !tramo(v).n) v++;
        if (v >= alto) return { vis, fin: alto + 1 };
        const t = tramo(Math.max(0, v));
        if (primera && p.filas === 1 && t.n && ancho(cs) > t.n) cs = encoger(cs, t.n, cur);
        const s = primera ? 0 : Math.min(p.colg, Math.floor(t.n / 3)), hueco = Math.max(1, t.n - s);
        let i = 0, w = 0;
        while (i < cs.length && w + cs[i].w <= hueco) w += cs[i++].w;
        if (i < cs.length && i > 0 && !cs[i].b) {
          let j = i;
          while (j > 0 && !cs[j - 1].b) j--;
          if (j > hueco * 0.4) i = j;
        }
        if (i === 0 && cs.length) i = 1;
        let sig = i;
        while (sig < cs.length && cs[sig].b && !cs[sig].fondo) sig++; // el espacio del corte no abre la línea siguiente
        if (v >= 0) vis.push({ v, a: t.a + s, cs: cs.slice(0, i), p });
        cs = cs.slice(sig);
        primera = false;
        v++;
      } while (cs.length);
    }
    return { vis, fin: v };
  }

  // Vista pegada al final: lo último siempre visible; si todo cabe, empieza arriba.
  function alFinal(ps, alto, tramo, cur) {
    let s = ps.length, r = { vis: [], fin: 0 };
    while (s > 0) {
      const q = colocar(ps.slice(s - 1), 0, alto, tramo, cur);
      if (q.fin > alto) break;
      r = q; s--;
    }
    if (s === 0) return r;
    // El párrafo que no cabe entero entra cortado por arriba.
    for (let v0 = -1; v0 > -400; v0--) {
      const q = colocar(ps.slice(s - 1), v0, alto, tramo, cur);
      if (q.fin <= alto) return q;
    }
    return r;
  }
  return { parrafos, colocar, alFinal, texto, finTexto };
})();
if (typeof module !== 'undefined') module.exports = Flujo;
