import assert from 'node:assert/strict';
import { spawnSync } from 'node:child_process';
import { mkdirSync, readFileSync, writeFileSync } from 'node:fs';
import { join } from 'node:path';
import { test } from 'node:test';
import { run, script, workspace } from './helpers.mjs';

const nunit = (total, passed, failed) =>
  `<?xml version="1.0"?><test-run id="2" result="x" total="${total}" passed="${passed}" failed="${failed}"></test-run>`;

test('test passes when Unity ran tests and all passed', () => {
  const ws = workspace();
  const r = run(ws.root, [{ when: 'test', files: { [ws.report]: nunit(2, 2, 0) } }], 'test', ws.project);
  assert.equal(r.code, 0, r.output);
  assert.match(r.output, /2 passed/);
  assert.equal(r.calls[0][1], ws.project);
});

test('test keeps Unity off the desktop in use, because its hidden window takes the keyboard focus', () => {
  const ws = workspace();
  const desktop = join(ws.root, 'desktop.txt');
  const r = run(ws.root, [{ when: 'test', desktop, files: { [ws.report]: nunit(1, 1, 0) } }], 'test', ws.project);
  assert.equal(r.code, 0, r.output);
  assert.match(readFileSync(desktop, 'utf8'), /^unity-web-\d+$/);
});

test('test hands Unity a project path with spaces, and shows what Unity prints', () => {
  const ws = workspace('my game');
  const r = run(ws.root, [{ when: 'test', stdout: 'hello from unity', files: { [ws.report]: nunit(1, 1, 0) } }], 'test', ws.project);
  assert.equal(r.code, 0, r.output);
  assert.equal(r.calls[0][1], ws.project);
  assert.match(r.output, /hello from unity/);
});

test('test fails with Unity\'s own exit code when a test failed', () => {
  const ws = workspace();
  const r = run(ws.root, [{ when: 'test', exit: 8, files: { [ws.report]: nunit(2, 1, 1) } }], 'test', ws.project);
  assert.equal(r.code, 8);
});

test('test fails when Unity exits 0 but no test ran', () => {
  const ws = workspace();
  const r = run(ws.root, [{ when: 'test', files: { [ws.report]: nunit(0, 0, 0) } }], 'test', ws.project);
  assert.equal(r.code, 1);
  assert.match(r.output, /no test/i);
});

test('test does not read the report an earlier run left behind', () => {
  const ws = workspace();
  mkdirSync(join(ws.project, 'Logs'));
  writeFileSync(ws.report, nunit(5, 5, 0));
  const r = run(ws.root, [{ when: 'test' }], 'test', ws.project);
  assert.equal(r.code, 1);
});

test('build asks Unity for a WebGL build and passes when it wrote index.html', () => {
  const ws = workspace();
  const r = run(ws.root, [{ when: 'build', files: { [join(ws.out, 'index.html')]: '<html>' } }], 'build', ws.project, ws.out);
  assert.equal(r.code, 0, r.output);
  const call = r.calls[0];
  assert.equal(call[call.indexOf('--target') + 1], 'WebGL');
  assert.equal(call[call.indexOf('--output') + 1], ws.out);
  assert.equal(call[call.indexOf('--execute-method') + 1], 'WebBuilder.Build');
});

test('build can call a project\'s own build method', () => {
  const ws = workspace();
  const r = run(
    ws.root,
    [{ when: 'build', files: { [join(ws.out, 'index.html')]: '<html>' } }],
    'build', ws.project, ws.out, '--method', 'SampleBuild.Build',
  );
  assert.equal(r.calls[0][r.calls[0].indexOf('--execute-method') + 1], 'SampleBuild.Build');
});

test('build fails with Unity\'s exit code', () => {
  const ws = workspace();
  const r = run(ws.root, [{ when: 'build', exit: 6 }], 'build', ws.project, ws.out);
  assert.equal(r.code, 6);
});

test('build fails when Unity exits 0 but wrote no page', () => {
  const ws = workspace();
  const r = run(ws.root, [{ when: 'build' }], 'build', ws.project, ws.out);
  assert.equal(r.code, 1);
  assert.match(r.output, /index\.html/);
});

test('a missing unity command says how to install it', () => {
  const ws = workspace();
  const result = spawnSync(process.execPath, [script, 'test', ws.project], {
    encoding: 'utf8',
    windowsHide: true,
    env: { ...process.env, UNITY_WEB_CLI: JSON.stringify(['no-such-unity-command']) },
  });
  assert.equal(result.status, 1);
  assert.match(result.stderr, /winget install Unity\.CLI/);
});
