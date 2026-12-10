import { spawn } from 'node:child_process';
import readline from 'node:readline';
const [, , e2e, gestor, carpeta, ...cmd] = process.argv;
const dormir = ms => new Promise(r => setTimeout(r, ms));
const p = spawn(e2e, [gestor, 'EnL', 'wt', cmd.join(' ')], { cwd: carpeta, stdio: ['pipe', 'pipe', 'inherit'] });
const rl = readline.createInterface({ input: p.stdout }), cola = [], esperan = [];
rl.on('line', l => { const r = esperan.shift(); r ? r(l) : cola.push(l); });
const linea = () => cola.length ? Promise.resolve(cola.shift()) : new Promise(r => esperan.push(r));
const orden = async s => { p.stdin.write(s + '\n'); await linea(); };
console.log(await linea());
let ws;
try {
  await dormir(5000);
  await orden('foto E1.png');
  const t = (await (await fetch('http://127.0.0.1:9333/json')).json()).find(x => x.url.includes('espejo.html'));
  ws = new WebSocket(t.webSocketDebuggerUrl);
  await new Promise(r => ws.onopen = r);
  let id = 0; const pend = new Map();
  ws.onmessage = e => { const m = JSON.parse(e.data); if (pend.has(m.id)) { pend.get(m.id)(m); pend.delete(m.id); } else if (m.method === 'Runtime.exceptionThrown') console.log('EXCEPCIÓN', JSON.stringify(m.params.exceptionDetails).slice(0, 600)); };
  const cdp = (method, params = {}) => new Promise(r => { pend.set(++id, r); ws.send(JSON.stringify({ id, method, params })); });
  await cdp('Runtime.enable');
  const js = async s => { const r = await cdp('Runtime.evaluate', { expression: s, returnByValue: true }); return r.result.exceptionDetails ? 'ERR ' + r.result.exceptionDetails.exception.description : r.result.result.value; };
  const ver = async () => {
    console.log(await js(`JSON.stringify({corte,w:marco&&marco.w,h:marco&&marco.h,filas:filas(),columnas:columnas(),cw,cv:marco.cv,cx:marco.cx,cy:marco.cy,foco:marco.foco,attr:marco.a.slice(marco.cy*marco.w,marco.cy*marco.w+5),cursor:elCursor.style.cssText})`));
    console.log(await js(`mapa.map(x=>String(x.v).padStart(2)+' '+' '.repeat(x.a)+x.cs.map(c=>c.t).join('')).join('\\n')`));
    console.log('trozos tapados:', await js(`(()=>{if(!corte)return 'sin corte';let n=0;for(const s of document.querySelectorAll('.f span')){if(!s.textContent.trim())continue;const r=s.getBoundingClientRect();if(r.right>corte.x1+1&&r.left<corte.x2-1&&r.bottom>corte.y1+1&&r.top<corte.y2-1)n++}return n})()`));
  };
  await ver();
  await orden('centro 560 200 900 600'); await dormir(1500);
  console.log('##### central movida'); await ver(); await orden('foto E2.png');
} catch (e) { console.log('FALLO', e); }
ws?.close();
p.stdin.write('fin\n');
await new Promise(r => p.on('exit', r));
