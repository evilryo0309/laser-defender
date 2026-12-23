import assert from 'node:assert/strict';
import { mkdirSync, writeFileSync } from 'node:fs';
import { join } from 'node:path';
import { test } from 'node:test';
import { openPage, sleep } from '../web-smoke.mjs';
import { watchMouseArea, workspace } from './helpers.mjs';

const PAGE = `<!doctype html><title>t</title><link rel="icon" href="data:,"><body style="height:100vh"><script>
  document.addEventListener('mousedown', () => document.body.requestPointerLock());
  console.log('ready');
</script>`;

function site() {
  const { out } = workspace();
  mkdirSync(out);
  writeFileSync(join(out, 'index.html'), PAGE);
  return out;
}

test('a game that locks the mouse gets its lock, and the real mouse can still go anywhere on the desktop', async (t) => {
  const mouse = await watchMouseArea();
  t.after(mouse.stop);
  const page = await openPage(site(), { readyText: 'ready', screen: { width: 1440, height: 900, deviceScaleFactor: 1, mobile: false } });
  let locked;
  try {
    assert.ok(await page.waitUntilReady(20_000), 'the page never became ready');
    const at = { x: 700, y: 400, button: 'left', clickCount: 1 };
    await page.send('Input.dispatchMouseEvent', { type: 'mousePressed', ...at });
    await page.send('Input.dispatchMouseEvent', { type: 'mouseReleased', ...at });
    await sleep(300);
    locked = await page.evaluate('document.pointerLockElement === document.body');
  } finally {
    await page.close();
  }
  assert.equal(locked, true, 'the page did not get the mouse lock, so this run proves nothing');
  assert.deepEqual(mouse.areas, [mouse.desktop]);
});

test('a page that cannot open gives the reason and takes its browser down with it', async () => {
  const screen = { width: -1, height: 900, deviceScaleFactor: 1, mobile: false };

  await assert.rejects(openPage(site(), { readyText: 'ready', screen }), /width/i);
});
