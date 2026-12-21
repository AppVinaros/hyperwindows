'use strict';
// Pruebas de la selección con el ratón sobre el texto recolocado.
const { test } = require('node:test');
const assert = require('node:assert/strict');
const Flujo = require('../../src/HyperWindows/web/flujo.js');
const Seleccion = require('../../src/HyperWindows/web/seleccion.js');

const fila = (f, s) => [...s].map((t, c) => ({ f, c, t, w: 1, k: 0, b: t === ' ', fondo: false }));
const lector = filas => f => fila(f, filas[f]);

// Una fila de origen partida en dos filas pintadas a ambos lados, como pasa al rodear la central.
const origen = ['hola mundo bonito', 'adios'];
const f0 = fila(0, origen[0]), f1 = fila(1, origen[1]);
const mapa = [
  { v: 0, a: 0, cs: f0.slice(0, 11), p: { f: 0 } },
  { v: 1, a: 20, cs: f0.slice(11), p: { f: 0 } },
  { v: 3, a: 0, cs: f1, p: { f: 1 } },
  { v: 4, a: 0, cs: [], p: { f: 2 } },
];

test('sin arrastrar no hay nada elegido', () => {
  assert.equal(Seleccion.extremos(null), null);
  assert.equal(Seleccion.extremos({ a: f0[0], b: null }), null);
  assert.equal(Seleccion.elegida({ a: f0[0], b: null }, f0[0]), false);
});

test('los extremos van en orden de lectura aunque se arrastre hacia atrás', () => {
  assert.deepEqual(Seleccion.extremos({ a: f1[2], b: f0[3] }), [f0[3], f1[2]]);
  assert.deepEqual(Seleccion.extremos({ a: f0[3], b: f1[2] }), [f0[3], f1[2]]);
});

test('se elige lo que hay entre los extremos, también lo pintado en otra fila', () => {
  const sel = { a: f0[5], b: f1[1] };
  assert.equal(Seleccion.elegida(sel, f0[4]), false);
  assert.equal(Seleccion.elegida(sel, f0[5]), true);
  assert.equal(Seleccion.elegida(sel, f0[14]), true); // pintada al otro lado de la central
  assert.equal(Seleccion.elegida(sel, f1[1]), true);
  assert.equal(Seleccion.elegida(sel, f1[2]), false);
});

test('la celda bajo el ratón sale de donde está pintada, no de donde estaba', () => {
  assert.equal(Seleccion.celda(mapa, 0, 2.5), f0[2]);
  assert.equal(Seleccion.celda(mapa, 1, 21.2), f0[12]); // al otro lado: columna 21 es la segunda de esa fila
  assert.equal(Seleccion.celda(mapa, 1, 90), f0.at(-1)); // más allá del final: el último carácter
  assert.equal(Seleccion.celda(mapa, 2, 30), f0.at(-1)); // fila sin texto: vale la anterior
  assert.equal(Seleccion.celda(mapa, 1, 3), f0[11]); // antes de donde empieza la fila: su primer carácter
  assert.equal(Seleccion.celda(mapa, -1, 1), f0[1]); // por encima: la primera
  assert.deepEqual(Seleccion.celda(mapa, 9, 0), { f: 2, c: 0 }); // fila vacía
  assert.equal(Seleccion.celda([], 0, 0), null);
});

test('doble clic elige la palabra entera', () => {
  const p = Seleccion.palabra(mapa, f0[7]);
  assert.deepEqual([p.a, p.b], [f0[5], f0[9]]);
  const q = Seleccion.palabra(mapa, f0[0]);
  assert.deepEqual([q.a, q.b], [f0[0], f0[3]]);
  const r = Seleccion.palabra(mapa, f1[4]);
  assert.deepEqual([r.a, r.b], [f1[0], f1[4]]);
  assert.equal(Seleccion.palabra(mapa, f0[4]), null); // un blanco
  assert.equal(Seleccion.palabra(mapa, null), null);
  assert.equal(Seleccion.palabra(mapa, fila(7, 'x')[0]), null); // no está pintada
});

test('el texto copiado sigue el orden de origen, una línea por párrafo', () => {
  const ps = Flujo.parrafos(lector(origen), () => false, 0, 1, 20, false);
  assert.equal(Seleccion.texto(ps, { a: f1[1], b: f0[5] }), 'mundo bonito\r\nad');
  assert.equal(Seleccion.texto(ps.slice(0, 1), { a: f0[0], b: f0[4] }), 'hola');
});
