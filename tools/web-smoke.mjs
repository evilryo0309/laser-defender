// Opens a browser build in headless Chrome from a plain static server under a sub-path,
// the way GitHub Pages serves it, and reports every console error. The browser gets a mouse of its own: a check opens no
// window, takes no keyboard focus, and leaves the real mouse alone.
import { spawn, spawnSync } from 'node:child_process';
import { existsSync, mkdtempSync, readFileSync, rmSync, statSync, writeFileSync } from 'node:fs';
import { createServer } from 'node:http';
import { tmpdir } from 'node:os';
import { extname, join, resolve, sep } from 'node:path';
import { offscreen } from './offscreen.mjs';

const SUB_PATH = '/play/game/';
const SETTLE_MS = 3000;
const CHROME_PATHS = [
  process.env.CHROME_PATH,
  `${process.env.ProgramFiles}\\Google\\Chrome\\Application\\chrome.exe`,
  `${process.env['ProgramFiles(x86)']}\\Microsoft\\Edge\\Application\\msedge.exe`,
];
const TYPES = {
  '.html': 'text/html; charset=utf-8',
  '.js': 'application/javascript; charset=utf-8',
  '.css': 'text/css; charset=utf-8',
  '.json': 'application/json; charset=utf-8',
  '.wasm': 'application/wasm',
  '.png': 'image/png',
  '.ico': 'image/vnd.microsoft.icon',
};

export const sleep = (ms) => new Promise((done) => setTimeout(done, ms));

async function serve(root) {
  const server = createServer((request, response) => {
    const path = decodeURIComponent(new URL(request.url, 'http://localhost').pathname);
    const file = path.startsWith(SUB_PATH) ? resolve(root, path.slice(SUB_PATH.length) || 'index.html') : '';
    if (!file.startsWith(resolve(root) + sep) || !existsSync(file) || !statSync(file).isFile()) {
      response.writeHead(404).end();
      return;
    }
    response.writeHead(200, { 'Content-Type': TYPES[extname(file)] ?? 'application/octet-stream' });
    response.end(readFileSync(file));
  });
  await new Promise((done) => server.listen(0, '127.0.0.1', done));
  return { server, url: `http://127.0.0.1:${server.address().port}${SUB_PATH}` };
}

async function launchChrome(profile) {
  const chrome = CHROME_PATHS.find((path) => path && existsSync(path));
  if (!chrome) throw new Error('Chrome was not found. Set CHROME_PATH.');
  const { program, args, env } = offscreen(chrome, [
    '--headless=new',
    '--remote-debugging-port=0',
    `--user-data-dir=${profile}`,
    '--no-first-run',
    '--mute-audio',
    '--window-size=1280,720',
    '--enable-unsafe-swiftshader',
    'about:blank',
  ], { ownMouse: true });
  const child = spawn(program, args, { windowsHide: true, stdio: ['ignore', 'ignore', 'pipe'], env: { ...process.env, ...env } });
  const endpoint = await new Promise((done, fail) => {
    let text = '';
    child.stderr.on('data', (chunk) => {
      text += chunk;
      const match = /DevTools listening on (ws:\S+)/.exec(text);
      if (match) done(match[1]);
    });
    child.on('error', fail);
    child.on('exit', (code) => fail(new Error(`Chrome exited ${code} before it was ready`)));
  });
  return { child, endpoint };
}

/** On Windows the child is the script that started Chrome, so Chrome has to be ended with it. */
function kill({ pid, exitCode }) {
  if (exitCode !== null) return;
  if (process.platform === 'win32') spawnSync('taskkill', ['/pid', pid, '/t', '/f'], { windowsHide: true });
  else process.kill(pid);
}

async function connect(endpoint, onEvent) {
  const socket = new WebSocket(endpoint);
  await new Promise((done, fail) => {
    socket.onopen = done;
    socket.onerror = () => fail(new Error('Could not connect to Chrome'));
  });
  const waiting = new Map();
  let lastId = 0;
  socket.onmessage = ({ data }) => {
    const message = JSON.parse(data);
    if (!message.id) return onEvent(message);
    const { done, fail } = waiting.get(message.id);
    waiting.delete(message.id);
    if (message.error) fail(new Error(message.error.message));
    else done(message.result);
  };
  return (method, params = {}, sessionId) => new Promise((done, fail) => {
    waiting.set(++lastId, { done, fail });
    socket.send(JSON.stringify({ id: lastId, method, params, sessionId }));
  });
}

const argText = (arg) => String(arg.value ?? arg.description ?? arg.type);

/**
 * Opens a build in headless Chrome. `screen` sets the size of the page, and a mobile one gets a touch screen.
 * Close the page when done, or Chrome stays open.
 */
export async function openPage(buildDir, { readyText, query = '', screen }) {
  const profile = mkdtempSync(join(tmpdir(), 'web-smoke-'));
  const { server, url } = await serve(buildDir);
  let chrome;
  const closeAll = async () => {
    server.closeAllConnections();
    server.close();
    if (chrome && chrome.child.exitCode === null) {
      await Promise.race([new Promise((done) => chrome.child.once('exit', done)), sleep(5000)]);
      kill(chrome.child);
    }
    rmSync(profile, { recursive: true, force: true, maxRetries: 20, retryDelay: 250 });
  };
  try {
    chrome = await launchChrome(profile);
    const log = [];
    const errors = [];
    const listeners = [];
    let ready = false;
    let send;
    const command = await connect(chrome.endpoint, ({ method, params }) => {
      if (method === 'Runtime.consoleAPICalled') {
        const text = params.args.map(argText).join(' ');
        log.push(`${params.type}: ${text}`);
        if (params.type === 'error' || params.type === 'assert') errors.push(text);
        if (text.includes(readyText)) ready = true;
      } else if (method === 'Runtime.exceptionThrown') {
        const { exception, text } = params.exceptionDetails;
        errors.push(exception?.description ?? text);
      } else if (method === 'Log.entryAdded' && params.entry.level === 'error') {
        errors.push(`${params.entry.text} ${params.entry.url ?? ''}`.trim());
      } else if (method === 'Page.javascriptDialogOpening') {
        // Unity's loader shows a crash in an alert box, and the page answers nothing until it closes.
        errors.push(`alert box: ${params.message}`);
        send('Page.handleJavaScriptDialog', { accept: true });
      }
      for (const listener of listeners) listener(method, params);
    });
    const { targetId } = await command('Target.createTarget', { url: 'about:blank' });
    const { sessionId } = await command('Target.attachToTarget', { targetId, flatten: true });
    send = (method, params) => command(method, params, sessionId);
    for (const domain of ['Page', 'Runtime', 'Log']) await send(`${domain}.enable`);
    if (screen) await send('Emulation.setDeviceMetricsOverride', screen);
    if (screen?.mobile) await send('Emulation.setTouchEmulationEnabled', { enabled: true, maxTouchPoints: 2 });
    await send('Page.navigate', { url: url + query });
    return {
      log,
      errors,
      send,
      listen: (listener) => listeners.push(listener),
      async waitUntilReady(timeoutMs) {
        const deadline = Date.now() + timeoutMs;
        while (!ready && Date.now() < deadline) await sleep(100);
        return ready;
      },
      /** Turns the phone, or drags the window. */
      resize: (next) => send('Emulation.setDeviceMetricsOverride', next),
      /** Looks at another tab for a moment, which hides this page, and comes back. */
      async leave() {
        const other = await command('Target.createTarget', { url: 'about:blank' });
        await command('Target.activateTarget', { targetId: other.targetId });
        await sleep(600);
        const { result } = await send('Runtime.evaluate', { expression: 'document.visibilityState', returnByValue: true });
        await command('Target.closeTarget', { targetId: other.targetId });
        await send('Page.bringToFront');
        if (result.value !== 'hidden') throw new Error('Chrome did not hide the page behind another tab');
      },
      async evaluate(expression) {
        const { result } = await send('Runtime.evaluate', { expression, returnByValue: true });
        return result.value;
      },
      async screenshot(file) {
        const { data } = await send('Page.captureScreenshot', { format: 'png' });
        writeFileSync(file, Buffer.from(data, 'base64'));
      },
      async close() {
        await command('Browser.close').catch(() => {});
        await closeAll();
      },
    };
  } catch (error) {
    if (chrome) kill(chrome.child);
    await closeAll();
    throw error;
  }
}

/** Resolves to { ready, errors, log }. */
export async function smoke(buildDir, { readyText, timeoutMs, screenshot }) {
  const page = await openPage(buildDir, { readyText });
  try {
    const ready = await page.waitUntilReady(timeoutMs);
    if (ready) await sleep(SETTLE_MS);
    if (screenshot) await page.screenshot(screenshot);
    return { ready, errors: page.errors, log: page.log };
  } finally {
    await page.close();
  }
}
