// The installed Chrome without a window, behind the few names the tools use: app and BrowserWindow. Nothing is ever shown and an error only ends the tool.
import { spawn } from 'node:child_process'; import { EventEmitter } from 'node:events'; import fs from 'node:fs'; import os from 'node:os'; import path from 'node:path';
const CHROME = process.env.CHROME ?? '/Applications/Google Chrome.app/Contents/MacOS/Google Chrome';
const PIECE = 4e7, switches = [], waiting = new Map(), pages = new Map(); let chrome, profile, count = 0;
const send = (method, params = {}, sessionId) => new Promise((ok, no) => { const id = ++count; waiting.set(id, { ok, no }); chrome.stdio[3].write(JSON.stringify({ id, method, params, sessionId }) + '\0'); });
function heard(m) {
  if (m.id) { const w = waiting.get(m.id); waiting.delete(m.id); m.error ? w.no(new Error(m.error.message)) : w.ok(m.result); return; }
  const page = pages.get(m.sessionId); if (!page) return;
  if (m.method === 'Runtime.consoleAPICalled') page.emit('console-message', { level: m.params.type === 'log' ? 'info' : m.params.type, message: m.params.args.map(a => a.value ?? a.description).join(' ') });
  else if (m.method === 'Runtime.exceptionThrown') page.emit('console-message', { level: 'error', message: m.params.exceptionDetails.exception?.description ?? m.params.exceptionDetails.text });
  else if (m.method === 'Page.loadEventFired') page.emit('loaded');
}
function start() { // talks over a pipe: no port, and the art sheets are too big for the web socket
  profile = fs.mkdtempSync(path.join(os.tmpdir(), 'tools-chrome-'));
  chrome = spawn(CHROME, ['--headless=new', '--remote-debugging-pipe', `--user-data-dir=${profile}`, '--no-first-run', '--no-default-browser-check', '--mute-audio', '--hide-scrollbars', '--force-device-scale-factor=1', '--disable-background-timer-throttling', '--disable-renderer-backgrounding', ...switches], { stdio: ['ignore', 'ignore', 'ignore', 'pipe', 'pipe'] });
  chrome.on('error', e => { console.error(`Chrome did not start (${CHROME}): ${e.message}`); process.exit(1); });
  chrome.on('exit', () => { if (waiting.size) { console.error('Chrome ended early'); process.exit(1); } });
  chrome.stdio[3].on('error', () => {});
  let parts = []; chrome.stdio[4].on('data', d => { for (let end; (end = d.indexOf(0)) >= 0; d = d.subarray(end + 1)) { parts.push(d.subarray(0, end)); const text = Buffer.concat(parts).toString(); parts = []; heard(JSON.parse(text)); } parts.push(d); });
  return send('Browser.getVersion');
}
export const app = Object.assign(new EventEmitter(), {
  whenReady: start, exit: code => process.exit(code), quit: () => process.exit(),
  commandLine: { appendSwitch: (name, value) => switches.push(`--${name}${value ? '=' + value : ''}`) },
});
process.on('exit', () => { app.emit('will-quit'); chrome?.kill('SIGKILL'); if (profile) try { fs.rmSync(profile, { recursive: true, force: true, maxRetries: 5, retryDelay: 100 }); } catch {} });
for (const s of ['SIGINT', 'SIGTERM']) process.on(s, () => process.exit(1));
export class BrowserWindow {
  constructor({ width = 800, height = 600 } = {}) {
    const page = new EventEmitter(); let session;
    const ready = (async () => {
      const { targetId } = await send('Target.createTarget', { url: 'about:blank' }); session = (await send('Target.attachToTarget', { targetId, flatten: true })).sessionId; pages.set(session, page);
      await send('Page.enable', {}, session); await send('Runtime.enable', {}, session); await send('Network.enable', {}, session); await send('Network.setBlockedURLs', { urls: ['*/favicon.ico'] }, session); // the tools' small servers have none
      await send('Emulation.setDeviceMetricsOverride', { width, height, deviceScaleFactor: 1, mobile: false }, session);
    })();
    this.loadURL = async url => { await ready; const loaded = new Promise(r => page.once('loaded', r)), { errorText } = await send('Page.navigate', { url }, session); if (errorText) throw new Error(`${errorText} ${url.slice(0, 200)}`); await loaded; };
    this.destroy = async () => { await ready; await send('Page.close', {}, session); };
    this.webContents = Object.assign(page, {
      setAudioMuted() {}, // always muted
      debugger: { attach() {}, sendCommand: async (method, params) => { await ready; return send(method, params, session); } },
      executeJavaScript: async expression => { await ready;
        if (expression.length > PIECE) { // Chrome takes no message over 100 MB: the art sheets go over in pieces
          await send('Runtime.evaluate', { expression: 'globalThis.PIECES = []' }, session);
          for (let i = 0; i < expression.length; i += PIECE) await send('Runtime.evaluate', { expression: `PIECES.push(${JSON.stringify(expression.slice(i, i + PIECE))}), 0` }, session);
          expression = "(0, eval)(PIECES.splice(0).join(''))";
        }
        const { result, exceptionDetails: bad } = await send('Runtime.evaluate', { expression, awaitPromise: true, returnByValue: true }, session); if (bad) throw new Error(bad.exception?.description ?? bad.text); return result.value; },
      capturePage: async () => { await ready; const { data } = await send('Page.captureScreenshot', { format: 'png' }, session); return { toPNG: () => Buffer.from(data, 'base64') }; },
    });
  }
}
