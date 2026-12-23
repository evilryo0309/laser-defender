// Plays the web build the way a phone player does: headless Chrome, a 390 px touch screen, real touch events.
// It starts by touch, clears levels, then stands still until the game is over. It fails on any console error.
//
//   node tools/play.mjs <buildDir> [--levels 1] [--lang en] [--size 390x844] [--scale 1] [--calm]
//                       [--pictures <dir>] [--record <dir>]
//
// --record saves every frame with its time. ffmpeg turns that into a film:
//   ffmpeg -f concat -i <dir>/frames.txt -vf fps=20 play.gif
import { mkdirSync, writeFileSync } from 'node:fs';
import { join } from 'node:path';
import { parseArgs } from 'node:util';
import { filmList } from './film.mjs';
import { pickTarget } from './pilot.mjs';
import { openPage, sleep } from './web-smoke.mjs';

const LOOK_EVERY_MS = 60;
const TRIES = 6;

const { positionals: [buildDir], values: options } = parseArgs({
  allowPositionals: true,
  options: {
    levels: { type: 'string', default: '1' },
    lang: { type: 'string', default: 'zh' },
    size: { type: 'string', default: '390x844' },
    scale: { type: 'string', default: '1' },
    calm: { type: 'boolean', default: false },
    pictures: { type: 'string' },
    record: { type: 'string' },
  },
});
if (!buildDir) {
  console.error('usage: node tools/play.mjs <buildDir> [--levels 1] [--pictures <dir>] [--record <dir>]');
  process.exit(2);
}

const [width, height] = options.size.split('x').map(Number);
const phone = { width, height, deviceScaleFactor: Number(options.scale) };
const page = await openPage(buildDir, { readyText: '[unity-web] ready', query: `?probe&lang=${options.lang}`, phone });

const state = async () => JSON.parse((await page.evaluate('window.gameState')) ?? 'null');
const say = (text) => console.log(text);

async function until(what, test, timeoutMs) {
  const deadline = Date.now() + timeoutMs;
  for (;;) {
    const now = await state();
    if (now && test(now)) return now;
    if (Date.now() > deadline) throw new Error(`Waited ${timeoutMs / 1000} s for ${what}. The game says ${JSON.stringify(now)}`);
    await sleep(LOOK_EVERY_MS);
  }
}

const touch = (type, x) => page.send('Input.dispatchTouchEvent', {
  type,
  touchPoints: type === 'touchEnd' ? [] : [{ x, y: height * 0.86 }],
});

async function tap() {
  await touch('touchStart', width / 2);
  await sleep(80);
  await touch('touchEnd');
}

/** A finger that lands and lifts before the next frame. Unity then runs a frame inside its touch handler. */
const quickTap = () => page.evaluate(`(() => {
  const canvas = document.querySelector('canvas')
  const finger = new Touch({ identifier: 9, target: canvas, clientX: ${width / 2}, clientY: ${height * 0.86} })
  const send = (type, touches) => canvas.dispatchEvent(new TouchEvent(type, { touches, targetTouches: touches, changedTouches: [finger], bubbles: true, cancelable: true }))
  send('touchstart', [finger])
  send('touchend', [])
})()`);

async function picture(name) {
  if (options.pictures) await page.screenshot(join(options.pictures, `${name}.png`));
}

/** Flies until the level ends and gives the state it ended in. */
async function fly(level) {
  let now = await state();
  await touch('touchStart', width / 2);
  const from = now.score;
  let snapped = 0;
  while (now.step === 'Playing' && now.level === level) {
    const pixels = width / now.width;
    await touch('touchMove', pickTarget(now, Date.now()) * pixels);
    if (options.pictures && snapped < 4 && now.score - from >= 300 * (snapped + 1)) await picture(`level-${level + 1}-${++snapped}`);
    await sleep(LOOK_EVERY_MS);
    now = await state();
  }
  await touch('touchEnd');
  return now;
}

async function clear(level) {
  for (let attempt = 1; attempt <= TRIES; attempt++) {
    const end = await fly(level);
    if (end.step !== 'Lost') return end;
    say(`level ${level + 1}: lost try ${attempt}, playing it again`);
    await sleep(1200);
    await tap();
    await until('the level to start again', (now) => now.step === 'Playing', 3000);
  }
  throw new Error(`Level ${level + 1} was not cleared in ${TRIES} tries`);
}

async function record(dir) {
  mkdirSync(dir, { recursive: true });
  const frames = [];
  page.listen((method, { data, metadata, sessionId }) => {
    if (method !== 'Page.screencastFrame') return;
    const file = `${String(frames.length).padStart(5, '0')}.png`;
    writeFileSync(join(dir, file), Buffer.from(data, 'base64'));
    frames.push({ file, at: metadata.timestamp });
    // The last frames can arrive after the page has closed.
    page.send('Page.screencastFrameAck', { sessionId }).catch(() => {});
  });
  await page.send('Page.startScreencast', { format: 'png' });
  return async () => {
    await page.send('Page.stopScreencast');
    writeFileSync(join(dir, 'frames.txt'), filmList(frames));
    say(`${frames.length} frames in ${dir}`);
  };
}

try {
  if (options.pictures) mkdirSync(options.pictures, { recursive: true });
  if (options.calm) await page.send('Emulation.setEmulatedMedia', { features: [{ name: 'prefers-reduced-motion', value: 'reduce' }] });
  if (!(await page.waitUntilReady(60_000))) throw new Error('The page never became ready');
  await until('the title', (now) => now.step === 'Title', 5000);
  await sleep(1500);
  await picture('title');
  const stopRecording = options.record && (await record(options.record));

  await tap();
  await until('a touch to start the game', (now) => now.step === 'Playing' && now.level === 0, 3000);
  say('started by touch');
  await quickTap();
  await sleep(300);
  if (page.errors.length) throw new Error('A quick tap stopped the game');

  const levels = Number(options.levels);
  let end;
  for (let level = 0; level < levels; level++) {
    end = await clear(level);
    if (!(end.score > 0)) throw new Error('The score did not move');
    say(`level ${level + 1}: cleared with ${end.score} points and ${end.hits} hits left`);
    await sleep(1400);
    await picture(`level-${level + 1}-cleared`);
    if (end.step === 'Won') break;
    await until('the next level', (now) => now.step === 'Playing' && now.level === level + 1, 6000);
  }

  if (end.step !== 'Won') {
    const from = Date.now();
    const lost = await until('a ship that stands still to lose', (now) => now.step === 'Lost', 60_000);
    say(`stood still: game over after ${((Date.now() - from) / 1000).toFixed(1)} s with ${lost.hits} hits left`);
    await sleep(1500);
    await picture('lost');
  }
  if (stopRecording) await stopRecording();
  if (page.errors.length) throw new Error(`${page.errors.length} console errors`);
  say('zero console errors');
} catch (error) {
  console.error(error.message);
  for (const line of page.errors) console.error(`console error: ${line}`);
  process.exitCode = 1;
} finally {
  await page.close();
}
