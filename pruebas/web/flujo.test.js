'use strict';
// Pruebas del reparto del texto de la terminal alrededor de la ventana central.
// node --test --experimental-test-coverage pruebas/web/
const { test } = require('node:test');
const assert = require('node:assert/strict');
const Flujo = require('../../src/HyperWindows/web/flujo.js');

// Una fila de celdas a partir de un texto. Con «fondo» los blancos tienen color de fondo.
const fila = (f, s, fondo = false) => [...s].map((t, c) => ({ f, c, t, w: 1, k: 0, b: t === ' ', fondo: fondo && t === ' ' }));
const lector = filas => f => fila(f, filas[f]);
const nada = () => false;
const ancho = n => () => ({ a: 0, n });
const lineas = r => r.vis.map(x => ({ v: x.v, a: x.a, t: x.cs.map(c => c.t).join('') }));

test('texto y fin del texto sin los blancos del final', () => {
  const cs = fila(0, 'hola   ');
  assert.equal(Flujo.finTexto(cs), 4);
  assert.equal(Flujo.texto(cs), 'hola');
  assert.equal(Flujo.texto(fila(0, '   ')), '');
});

test('sin corte cada fila es un párrafo', () => {
  const filas = ['uno', 'dos', 'tres'];
  const ps = Flujo.parrafos(lector(filas), () => true, 0, 2, 20, false);
  assert.deepEqual(ps.map(p => [p.f, p.filas]), [[0, 1], [1, 1], [2, 1]]);
});

test('las filas que la terminal partió al llegar al borde se juntan', () => {
  const filas = ['aaaaaaaaaa', 'bbbb', 'cccc'];
  const ps = Flujo.parrafos(lector(filas), f => f === 1, 0, 2, 10, true);
  assert.equal(ps.length, 2);
  assert.equal(Flujo.texto(ps[0].cs), 'aaaaaaaaaabbbb');
  assert.equal(ps[0].filas, 2);
});

test('una frase que el programa partió a mano también se junta', () => {
  const filas = ['esto es una frase bastante larga que', 'sigue aquí', ''];
  const ps = Flujo.parrafos(lector(filas), nada, 0, 2, 40, true);
  assert.equal(Flujo.texto(ps[0].cs), 'esto es una frase bastante larga que sigue aquí');
  assert.equal(ps.length, 2);
});

test('con viñeta se junta alineando con el texto, no con la viñeta', () => {
  const filas = ['- una lista con un elemento muy largo', '  que continúa'];
  const ps = Flujo.parrafos(lector(filas), nada, 0, 1, 40, true);
  assert.equal(ps.length, 1);
  assert.equal(ps[0].colg, 2);
  assert.equal(Flujo.texto(ps[0].cs), '- una lista con un elemento muy largo que continúa');
});

test('no se juntan una fila corta, una viñeta nueva, una sangría distinta ni los dibujos de cajas', () => {
  const casos = [
    ['corta', 'siguiente'],
    ['esto es una frase bastante larga que', '- nueva'],
    ['esto es una frase bastante larga que', '    sangrada'],
    ['──────────────────────────────────', 'texto'],
    ['esto es una frase bastante larga que', '│ caja'],
    ['esto es una frase bastante larga que', ''],
    ['esto es una frase larga', 'corta'],
  ];
  for (const filas of casos) {
    assert.equal(Flujo.parrafos(lector(filas), nada, 0, 1, 40, true).length, 2, filas.join(' / '));
  }
});

test('a lo ancho cada párrafo ocupa una fila', () => {
  const ps = Flujo.parrafos(lector(['uno', 'dos']), nada, 0, 1, 20, false);
  const r = Flujo.colocar(ps, 0, 5, ancho(20), null);
  assert.deepEqual(lineas(r), [{ v: 0, a: 0, t: 'uno' }, { v: 1, a: 0, t: 'dos' }]);
  assert.equal(r.fin, 2);
});

test('en un hueco estrecho se parte por las palabras', () => {
  const ps = Flujo.parrafos(lector(['hola que tal estas']), nada, 0, 0, 30, false);
  const r = Flujo.colocar(ps, 0, 5, ancho(10), null);
  assert.deepEqual(lineas(r).map(x => x.t), ['hola que ', 'tal estas']);
});

test('una palabra más larga que el hueco se parte por donde haga falta', () => {
  const ps = Flujo.parrafos(lector(['abcdefghijkl']), nada, 0, 0, 30, false);
  assert.deepEqual(lineas(Flujo.colocar(ps, 0, 5, ancho(5), null)).map(x => x.t), ['abcde', 'fghij', 'kl']);
});

test('salta las filas tapadas por la central y empieza donde deja el tramo', () => {
  const tramo = v => (v === 1 ? { a: 0, n: 0 } : v === 2 ? { a: 6, n: 10 } : { a: 0, n: 20 });
  const ps = Flujo.parrafos(lector(['uno', 'dos', 'tres']), nada, 0, 2, 20, false);
  assert.deepEqual(lineas(Flujo.colocar(ps, 0, 5, tramo, null)), [
    { v: 0, a: 0, t: 'uno' }, { v: 2, a: 6, t: 'dos' }, { v: 3, a: 0, t: 'tres' },
  ]);
});

test('las líneas de continuación respetan la sangría colgante', () => {
  const ps = Flujo.parrafos(lector(['- uno dos tres cuatro']), nada, 0, 0, 40, false);
  assert.deepEqual(lineas(Flujo.colocar(ps, 0, 5, ancho(13), null)).map(x => [x.a, x.t]), [[0, '- uno dos '], [2, 'tres cuatro']]);
});

test('si no cabe todo, avisa con fin mayor que el alto', () => {
  const ps = Flujo.parrafos(lector(['a', 'b', 'c']), nada, 0, 2, 10, false);
  const r = Flujo.colocar(ps, 0, 2, ancho(10), null);
  assert.equal(r.fin, 3);
  assert.equal(r.vis.length, 2);
});

test('empezando por encima de la vista se ve solo lo de dentro', () => {
  const ps = Flujo.parrafos(lector(['abcdefghij']), nada, 0, 0, 10, false);
  assert.deepEqual(lineas(Flujo.colocar(ps, -1, 5, ancho(5), null)), [{ v: 0, a: 0, t: 'fghij' }]);
});

test('los blancos con fondo de color y los que hay hasta el cursor se conservan', () => {
  const conFondo = [{ f: 0, filas: 1, colg: 0, cs: fila(0, 'ab   ', true) }];
  assert.equal(lineas(Flujo.colocar(conFondo, 0, 2, ancho(10), null))[0].t, 'ab   ');
  const conCursor = [{ f: 0, filas: 1, colg: 0, cs: fila(0, 'ab    ') }];
  assert.equal(lineas(Flujo.colocar(conCursor, 0, 2, ancho(10), { f: 0, c: 4 }))[0].t, 'ab  ');
  assert.equal(lineas(Flujo.colocar(conCursor, 0, 2, ancho(10), null))[0].t, 'ab');
});

test('las rayas largas encogen en vez de partir la línea', () => {
  const ps = Flujo.parrafos(lector(['ab────────────cd']), nada, 0, 0, 30, false);
  const r = lineas(Flujo.colocar(ps, 0, 3, ancho(10), null));
  assert.deepEqual(r.map(x => x.t), ['ab──────cd']);
});

test('los huecos largos también encogen, pero no donde está el cursor', () => {
  const ps = Flujo.parrafos(lector(['ab            cd']), nada, 0, 0, 30, false);
  assert.deepEqual(lineas(Flujo.colocar(ps, 0, 3, ancho(10), null)).map(x => x.t), ['ab      cd']);
  const conCursor = Flujo.colocar(ps, 0, 3, ancho(10), { f: 0, c: 13 });
  assert.equal(lineas(conCursor)[0].t.length, 10);
});

test('sin nada elástico, encoger no cambia nada', () => {
  const ps = Flujo.parrafos(lector(['abcdefghijkl']), nada, 0, 0, 30, false);
  assert.deepEqual(lineas(Flujo.colocar(ps, 0, 3, ancho(10), null)).map(x => x.t), ['abcdefghij', 'kl']);
});

test('pegado al final: si todo cabe, empieza arriba', () => {
  const ps = Flujo.parrafos(lector(['a', 'b']), nada, 0, 1, 10, false);
  assert.deepEqual(lineas(Flujo.alFinal(ps, 5, ancho(10), null)).map(x => [x.v, x.t]), [[0, 'a'], [1, 'b']]);
});

test('pegado al final: lo último siempre se ve', () => {
  const ps = Flujo.parrafos(lector(['a', 'b', 'c', 'd']), nada, 0, 3, 10, false);
  assert.deepEqual(lineas(Flujo.alFinal(ps, 2, ancho(10), null)).map(x => x.t), ['c', 'd']);
});

test('pegado al final: el párrafo que no cabe entra cortado por arriba', () => {
  const ps = Flujo.parrafos(lector(['abcdefghijklmno']), nada, 0, 0, 30, false);
  assert.deepEqual(lineas(Flujo.alFinal(ps, 2, ancho(5), null)).map(x => x.t), ['fghij', 'klmno']);
});

test('pegado al final: sin sitio en ninguna fila no enseña nada', () => {
  const ps = Flujo.parrafos(lector(['a']), nada, 0, 0, 10, false);
  assert.deepEqual(Flujo.alFinal(ps, 2, () => ({ a: 0, n: 0 }), null).vis, []);
});
