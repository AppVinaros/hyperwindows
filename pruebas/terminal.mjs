import { spawn } from 'node:child_process';
import readline from 'node:readline';
const [, , e2e, gestor, terminal, carpeta] = process.argv;
const dormir = ms => new Promise(r => setTimeout(r, ms));
const p = spawn(e2e, [gestor, 'EnL', terminal], { cwd: carpeta, stdio: ['pipe', 'pipe', 'inherit'] });
const rl = readline.createInterface({ input: p.stdout }), cola = [], esperan = [];
rl.on('line', l => { const r = esperan.shift(); r ? r(l) : cola.push(l); });
const linea = () => cola.length ? Promise.resolve(cola.shift()) : new Promise(r => esperan.push(r));
const orden = async s => { p.stdin.write(s + '\n'); await linea(); };
console.log(await linea());
let ws;
try {
  const t = (await (await fetch('http://127.0.0.1:9333/json')).json()).find(x => x.url.includes('terminal.local'));
  ws = new WebSocket(t.webSocketDebuggerUrl);
  await new Promise(r => ws.onopen = r);
  let id = 0; const pend = new Map();
  ws.onmessage = e => { const m = JSON.parse(e.data); if (pend.has(m.id)) { pend.get(m.id)(m); pend.delete(m.id); } else if (m.method === 'Runtime.exceptionThrown') console.log('EXCEPCIÓN', JSON.stringify(m.params.exceptionDetails).slice(0, 600)); };
  const cdp = (method, params = {}) => new Promise(r => { pend.set(++id, r); ws.send(JSON.stringify({ id, method, params })); });
  await cdp('Runtime.enable');
  const js = async s => { const r = await cdp('Runtime.evaluate', { expression: s, returnByValue: true }); return r.result.exceptionDetails ? 'ERR ' + r.result.exceptionDetails.exception.description : r.result.result.value; };
  const tecla = async (key, code, vk, text, modifiers = 0) => { await cdp('Input.dispatchKeyEvent', { type: 'keyDown', key, code, windowsVirtualKeyCode: vk, text, modifiers }); await cdp('Input.dispatchKeyEvent', { type: 'keyUp', key, code, windowsVirtualKeyCode: vk, modifiers }); };
  const escribe = async s => { for (const c of s) { await tecla(c, '', /[a-z0-9]/i.test(c) ? c.toUpperCase().charCodeAt(0) : 0, c); await dormir(8); } };
  const intro = () => tecla('Enter', 'Enter', 13, '\r');
  const vista = () => js(`mapa.map(x=>String(x.v).padStart(2)+' '+' '.repeat(x.a)+x.cs.map(c=>c.t).join('')).join('\\n')`);
  const estado = () => js(`JSON.stringify({corte,cols:term.cols,filas:term.rows,alterna:alterna(),cursor:elCursor.style.cssText,cw})`);
  // Ningún texto puede quedar bajo la central.
  const tapado = () => js(`(()=>{if(!corte)return 'sin corte';let n=0;for(const s of document.querySelectorAll('.f span')){if(!s.textContent.trim())continue;const r=s.getBoundingClientRect();if(r.right>corte.x1+1&&r.left<corte.x2-1&&r.bottom>corte.y1+1&&r.top<corte.y2-1)n++}return n})()`);
  const paso = async (t, f) => { console.log('\n##### ' + t); console.log(await estado()); console.log(await vista()); console.log('trozos tapados:', await tapado()); await orden('foto ' + f); };

  await js('term.focus()');
  await escribe('1..12 | % { "Línea $_ con acentos: áéíóú ñ € y bastante texto para que llegue hasta el otro lado de la ventana y tenga que doblar" }');
  await intro(); await dormir(1500);
  await escribe('Write-Host "escribiendo aquí se ve"');
  await dormir(400);
  await paso('PowerShell', 'P1.png');
  await intro(); await dormir(400);
  await orden('centro 600 200 960 516'); await dormir(500);
  await paso('central movida', 'P2.png');
  await orden('centro 480 258 960 516');
  await js('rodar(-6)'); await dormir(300);
  console.log('scroll:', await js('arriba'), await tapado()); await js('rodar(60);rodar(60)'); await dormir(200); console.log('al final:', await js('arriba'));
} catch (e) { console.log('FALLO', e); }
ws?.close();
p.stdin.write('fin\n');
await new Promise(r => p.on('exit', r));
