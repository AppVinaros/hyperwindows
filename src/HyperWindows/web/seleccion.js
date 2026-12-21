'use strict';
// Selección con el ratón sobre el texto recolocado, común a la terminal propia y al espejo.
// Cada celda guarda su fila y columna de origen (f, c): recolocar no cambia el orden de lectura, así que
// lo elegido es lo que queda entre los dos extremos en ese orden, esté donde esté pintado.
// mapa: las filas pintadas, como las deja Flujo.colocar ({v, a, cs, p}).
const Seleccion = (() => {
  const antes = (a, b) => a.f < b.f || (a.f === b.f && a.c < b.c);

  // Los dos extremos en orden de lectura, o null si todavía no se ha arrastrado.
  const extremos = sel => (sel && sel.b ? (antes(sel.b, sel.a) ? [sel.b, sel.a] : [sel.a, sel.b]) : null);

  function elegida(sel, c) {
    const e = extremos(sel);
    return !!e && !antes(c, e[0]) && !antes(e[1], c);
  }

  // Celda bajo la fila pintada v y la columna x (en celdas, con decimales). Entre filas o por debajo del
  // texto vale la fila anterior; más allá del final de una fila, su último carácter.
  function celda(mapa, v, x) {
    if (!mapa.length) return null;
    const r = mapa.findLast(q => q.v <= v) || mapa[0];
    let w = r.a;
    for (const c of r.cs) {
      if (x < w + c.w) return c;
      w += c.w;
    }
    return r.cs.at(-1) || { f: r.p.f, c: 0 };
  }

  // Doble clic: la palabra que contiene c (hasta los blancos). Null si c es un blanco.
  function palabra(mapa, c) {
    const r = c && !c.b && mapa.find(q => q.cs.includes(c));
    if (!r) return null;
    let i = r.cs.indexOf(c), j = i;
    while (i > 0 && !r.cs[i - 1].b) i--;
    while (j < r.cs.length - 1 && !r.cs[j + 1].b) j++;
    return { a: r.cs[i], b: r.cs[j] };
  }

  // Lo elegido de los párrafos ps: cada párrafo en su línea y sin los blancos del final.
  const texto = (ps, sel) => ps.map(p => p.cs.filter(c => elegida(sel, c)).map(c => c.t).join('').trimEnd()).join('\r\n');

  return { extremos, elegida, celda, palabra, texto };
})();
if (typeof module !== 'undefined') module.exports = Seleccion;
