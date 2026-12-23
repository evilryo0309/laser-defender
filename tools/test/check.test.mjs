import assert from 'node:assert/strict';
import { test } from 'node:test';
import { run, workspace } from './helpers.mjs';

const installed = (webgl) => JSON.stringify({ success: true, data: { items: [{ id: 'webgl', isInstalled: webgl }] } });
const ready = {
  version: { when: '--version', stdout: '1.4.0\n' },
  editor: { when: 'editors verify 6000.7.1f1' },
  modules: { when: 'editors modules 6000.7.1f1 --json', stdout: installed(true) },
  terms: { when: 'terms status 6000.7.1f1 --json', stdout: '{"data":{"items":[{"status":"accepted"}]}}' },
  license: { when: 'license status' },
};

function check(overrides = {}) {
  const ws = workspace();
  return run(ws.root, Object.values({ ...ready, ...overrides }), 'check', ws.project);
}

test('check passes on a machine that is ready, for the version the project names', () => {
  const r = check();
  assert.equal(r.code, 0, r.output);
  assert.match(r.output, /6000\.7\.1f1/);
});

for (const [name, overrides, fix] of [
  ['the editor is missing', { editor: { when: 'editors verify', exit: 11 } }, /unity install 6000\.7\.1f1 -m webgl/],
  ['the Web module is missing', { modules: { when: 'editors modules', stdout: installed(false) } }, /unity install-modules --editor-version 6000\.7\.1f1 -m webgl/],
  ['the terms are not accepted', { terms: { when: 'terms status', stdout: '{"data":{"items":[{"status":"not-accepted"}]}}' } }, /unity terms accept 6000\.7\.1f1/],
  ['no licence is active', { license: { when: 'license status', exit: 4 } }, /unity license activate --personal/],
]) {
  test(`check fails and names the fix when ${name}`, () => {
    const r = check(overrides);
    assert.equal(r.code, 1);
    assert.match(r.output, fix);
  });
}
