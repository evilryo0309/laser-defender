import assert from 'node:assert/strict';
import { mkdirSync, writeFileSync } from 'node:fs';
import { join } from 'node:path';
import { gzipSync } from 'node:zlib';
import { test } from 'node:test';
import { run, workspace } from './helpers.mjs';

function smoke(script, files = {}, ...extra) {
  const ws = workspace();
  mkdirSync(join(ws.out, 'Build'), { recursive: true });
  writeFileSync(join(ws.out, 'index.html'), `<!doctype html><title>t</title><link rel="icon" href="data:,"><script type="module">${script}</script>`);
  for (const [path, body] of Object.entries(files)) writeFileSync(join(ws.out, path), body);
  return run(ws.root, [], 'smoke', ws.out, ...extra);
}
const READY = `console.log('[unity-web] ready: Empty')`;

test('smoke passes when the page reports ready with a clean console', () => {
  const r = smoke(`await (await fetch('Build/a.data')).text(); ${READY}`, { 'Build/a.data': 'x' });
  assert.equal(r.code, 0, r.output);
});

test('smoke offers WebGL 2, which a Unity page needs', () => {
  const r = smoke(`if (document.createElement('canvas').getContext('webgl2')) ${READY}`);
  assert.equal(r.code, 0, r.output);
});

test('smoke serves compressed files with no Content-Encoding, as Pages does', () => {
  const r = smoke(
    `const res = await fetch('Build/a.unityweb'); const b = new Uint8Array(await res.arrayBuffer());
     if (!res.headers.get('content-encoding') && b[0] === 0x1f && b[1] === 0x8b) ${READY}`,
    { 'Build/a.unityweb': gzipSync('x') },
  );
  assert.equal(r.code, 0, r.output);
});

for (const [name, script, message] of [
  ['the page logs an error', `console.error('boom one'); ${READY}`, /boom one/],
  ['the page throws', `setTimeout(() => { throw new Error('boom two') }); ${READY}`, /boom two/],
  ['a file is fetched from the site root', `await fetch('/Build/a.data'); ${READY}`, /404/],
  ['an error comes just after ready', `${READY}; setTimeout(() => console.error('late boom'), 1000)`, /late boom/],
]) {
  test(`smoke fails when ${name}`, () => {
    const r = smoke(script, { 'Build/a.data': 'x' });
    assert.equal(r.code, 1);
    assert.match(r.output, message);
  });
}

test('smoke reports the alert box Unity shows after a crash, and does not wait behind it', () => {
  const r = smoke(`${READY}; alert('boom box')`, {}, '--timeout', '5');
  assert.equal(r.code, 1);
  assert.match(r.output, /boom box/);
});

test('smoke fails when the page never reports ready', () => {
  const r = smoke(`console.log('loading')`, {}, '--timeout', '3');
  assert.equal(r.code, 1);
  assert.match(r.output, /never/);
});
