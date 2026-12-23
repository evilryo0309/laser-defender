import { spawnSync } from 'node:child_process';
import { existsSync, mkdirSync, mkdtempSync, readFileSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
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
