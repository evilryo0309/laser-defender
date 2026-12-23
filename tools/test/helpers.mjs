import { spawn, spawnSync } from 'node:child_process';
import { existsSync, mkdirSync, mkdtempSync, readFileSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { createInterface } from 'node:readline';
import { fileURLToPath } from 'node:url';

export const script = fileURLToPath(new URL('../unity-web.mjs', import.meta.url));
const fakeUnity = fileURLToPath(new URL('./fake-unity.mjs', import.meta.url));

export function workspace(name = 'game') {
  const root = mkdtempSync(join(tmpdir(), 'unity-web-'));
  const project = join(root, name);
  mkdirSync(join(project, 'ProjectSettings'), { recursive: true });
  writeFileSync(join(project, 'ProjectSettings', 'ProjectVersion.txt'), 'm_EditorVersion: 6000.7.1f1\n');
  return { root, project, out: join(root, 'web'), report: join(project, 'Logs', 'test-results.xml') };
}

export function run(root, plan, ...args) {
  const planPath = join(root, 'plan.json');
  writeFileSync(planPath, JSON.stringify(plan));
  const result = spawnSync(process.execPath, [script, ...args], {
    encoding: 'utf8',
    windowsHide: true,
    env: {
      ...process.env,
      FAKE_UNITY_PLAN: planPath,
      UNITY_WEB_CLI: JSON.stringify([process.execPath, fakeUnity]),
    },
  });
  const calls = existsSync(`${planPath}.calls`)
    ? readFileSync(`${planPath}.calls`, 'utf8').trim().split('\n').map((line) => JSON.parse(line))
    : [];
  return { code: result.status, output: result.stdout + result.stderr, calls };
}

const WATCH = `
  $u = Add-Type -Name U -Namespace W -PassThru -MemberDefinition '
    [StructLayout(LayoutKind.Sequential)] public struct Rect { public int Left, Top, Right, Bottom; }
    [DllImport("user32.dll")] public static extern bool GetClipCursor(out Rect r);
    [DllImport("user32.dll")] public static extern int GetSystemMetrics(int i);
    public static void Watch() {
      int x = GetSystemMetrics(76), y = GetSystemMetrics(77);
      Console.WriteLine(x + "," + y + " to " + (x + GetSystemMetrics(78)) + "," + (y + GetSystemMetrics(79)));
      var clock = System.Diagnostics.Stopwatch.StartNew();
      for (string last = null; clock.Elapsed.TotalMinutes < 1; System.Threading.Thread.Yield()) {
        Rect r;
        GetClipCursor(out r);
        string area = r.Left + "," + r.Top + " to " + r.Right + "," + r.Bottom;
        if (area != last) Console.WriteLine(last = area);
      }
    }'
  [W.U]::Watch()`;

/**
 * Watches where Windows lets the real mouse go, for a minute at most. `areas` holds each new area, and `desktop` is
 * all the screens.
 */
export async function watchMouseArea() {
  const child = spawn('powershell.exe', ['-NoProfile', '-NonInteractive', '-Command', WATCH], {
    windowsHide: true,
    stdio: ['ignore', 'pipe', 'inherit'],
  });
  const lines = [];
  await new Promise((done, fail) => {
    child.on('error', fail);
    child.on('exit', () => fail(new Error('The mouse watcher ended before it started')));
    createInterface({ input: child.stdout }).on('line', (line) => lines.push(line) === 2 && done());
  });
  return {
    get desktop() { return lines[0]; },
    get areas() { return lines.slice(1); },
    stop: () => child.kill(),
  };
}
