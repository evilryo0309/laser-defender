// Tests and builds a Unity project for the browser with no window.
// Needs Node 22 or later, the Unity CLI (`winget install Unity.CLI`) and, for `smoke`, Chrome.
import { spawn } from 'node:child_process';
import { existsSync, readFileSync, rmSync } from 'node:fs';
import { join, resolve } from 'node:path';
import { fileURLToPath } from 'node:url';
import { parseArgs } from 'node:util';
import { smoke } from './web-smoke.mjs';

const USAGE = `usage:
  node unity-web.mjs check <project>
  node unity-web.mjs test  <project>
  node unity-web.mjs build <project> <outDir> [--method Class.Method]
  node unity-web.mjs smoke <outDir> [--ready <console text>] [--timeout <seconds>] [--screenshot <file.png>]`;

class Failure extends Error {
  constructor(message, code = 1) {
    super(message);
    this.code = code;
  }
}

function unityCli() {
  return process.env.UNITY_WEB_CLI ? JSON.parse(process.env.UNITY_WEB_CLI) : ['unity'];
}

const OFFSCREEN = fileURLToPath(new URL('./offscreen.ps1', import.meta.url));
const NOT_FOUND = 9009;
const quoted = (arg) => `"${arg.replace(/(\\*)"/g, '$1$1\\"').replace(/(\\+)$/, '$1$1')}"`;

function unity(args, { echo = true, offscreen = false } = {}) {
  const missing = new Failure('The `unity` command was not found. Install it with: winget install Unity.CLI');
  let [command, ...rest] = [...unityCli(), ...args];
  const env = { ...process.env, UNITY_NON_INTERACTIVE: '1', UNITY_NO_BANNER: '1', UNITY_NO_PAGER: '1' };
  if (offscreen && process.platform === 'win32') {
    env.OFFSCREEN_COMMAND = [command, ...rest].map(quoted).join(' ');
    command = 'powershell.exe';
    rest = ['-NoProfile', '-NonInteractive', '-ExecutionPolicy', 'Bypass', '-File', OFFSCREEN];
  }
  return new Promise((done, fail) => {
    // Piped output is required: Node drops CREATE_NO_WINDOW when a child inherits stdio,
    // and the child would then open a console window on the desktop.
    const child = spawn(command, rest, {
      windowsHide: true,
      stdio: ['ignore', 'pipe', 'pipe'],
      env,
    });
    let stdout = '';
    child.stdout.on('data', (chunk) => {
      stdout += chunk;
      if (echo) process.stdout.write(chunk);
    });
    child.stderr.on('data', (chunk) => echo && process.stderr.write(chunk));
    child.on('error', (error) => fail(error.code === 'ENOENT' ? missing : error));
    child.on('close', (code) => (offscreen && code === NOT_FOUND ? fail(missing) : done({ code: code ?? 1, stdout })));
  });
}

function editorVersion(project) {
  const file = join(project, 'ProjectSettings', 'ProjectVersion.txt');
  const version = existsSync(file) && /^m_EditorVersion: (\S+)/m.exec(readFileSync(file, 'utf8'))?.[1];
  if (!version) throw new Failure(`Not a Unity project: ${project}`);
  return version;
}

const hasWebModule = (value) =>
  value !== null && typeof value === 'object' &&
  ((Object.values(value).includes('webgl') && value.isInstalled === true) || Object.values(value).some(hasWebModule));

async function check(project) {
  const version = editorVersion(project);
  const steps = [
    { name: 'Unity CLI', args: ['--version'], fix: 'winget install Unity.CLI' },
    { name: `Editor ${version}`, args: ['editors', 'verify', version], fix: `unity install ${version} -m webgl` },
    {
      name: 'Web module',
      args: ['editors', 'modules', version, '--json'],
      passes: (stdout) => hasWebModule(JSON.parse(stdout)),
      fix: `unity install-modules --editor-version ${version} -m webgl`,
    },
    {
      name: 'Editor terms',
      args: ['terms', 'status', version, '--json'],
      passes: (stdout) => !stdout.includes('not-accepted'),
      fix: `unity terms accept ${version}`,
    },
    { name: 'Licence', args: ['license', 'status'], fix: 'unity auth login, then unity license activate --personal --accept-eula' },
  ];
  let failed = 0;
  for (const { name, args, passes = () => true, fix } of steps) {
    const { code, stdout } = await unity(args, { echo: false });
    const ok = code === 0 && passes(stdout);
    if (!ok) failed += 1;
    console.log(ok ? `ok    ${name}` : `FAIL  ${name} (exit ${code}). Fix: ${fix}`);
  }
  if (failed) throw new Failure(`${failed} of ${steps.length} checks failed`);
}

async function runTests(project) {
  const report = join(project, 'Logs', 'test-results.xml');
  rmSync(report, { force: true });
  // A test run cannot use -quit, so the editor makes its main window. It stays hidden but takes the keyboard focus.
  const { code } = await unity(
    ['test', project, '--mode', 'EditMode', '--output', report, '--timeout', '1800'],
    { offscreen: true },
  );
  if (code !== 0) throw new Failure(`unity test exited ${code}`, code);

  const summary = existsSync(report) ? /<test-run\b[^>]*>/.exec(readFileSync(report, 'utf8'))?.[0] : undefined;
  const count = (name) => Number(new RegExp(`\\b${name}="(\\d+)"`).exec(summary ?? '')?.[1] ?? 0);
  if (count('passed') === 0) throw new Failure(`No test passed. Report: ${report}`);
  console.log(`${count('passed')} passed, ${count('failed')} failed. Report: ${report}`);
}

async function build(project, out, method) {
  const { code } = await unity([
    'build', project,
    '--target', 'WebGL',
    '--execute-method', method,
    '--output', out,
    '--allow-dirty-build',
    '--timeout', '3600',
  ]);
  if (code !== 0) throw new Failure(`unity build exited ${code}`, code);
  if (!existsSync(join(out, 'index.html'))) throw new Failure(`Unity exited 0 but wrote no index.html in ${out}`);
  console.log(`Built ${out}`);
}

async function openBuild(out, { ready, timeout, screenshot }) {
  const result = await smoke(out, {
    readyText: ready,
    timeoutMs: Number(timeout) * 1000,
    screenshot: screenshot && resolve(screenshot),
  });
  for (const line of result.log) console.log(`  ${line}`);
  for (const error of result.errors) console.error(`console error: ${error}`);
  if (!result.ready) throw new Failure(`The page never logged "${ready}" within ${timeout} s`);
  if (result.errors.length) throw new Failure(`${result.errors.length} console errors`);
  console.log('The page reported ready with zero console errors');
}

async function main() {
  const { positionals, values } = parseArgs({
    allowPositionals: true,
    options: {
      method: { type: 'string', default: 'WebBuilder.Build' },
      ready: { type: 'string', default: '[unity-web] ready' },
      timeout: { type: 'string', default: '120' },
      screenshot: { type: 'string' },
    },
  });
  const [command, ...paths] = positionals;
  const [first, second] = paths.map((path) => resolve(path));
  if (command === 'check' && first) return check(first);
  if (command === 'test' && first) return runTests(first);
  if (command === 'build' && second) return build(first, second, values.method);
  if (command === 'smoke' && first) return openBuild(first, values);
  throw new Failure(USAGE, 2);
}

main().catch((error) => {
  console.error(error instanceof Failure ? error.message : error);
  process.exitCode = error.code > 0 ? error.code : 1;
});
