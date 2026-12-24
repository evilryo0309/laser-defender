// Pauses the web build in headless Chrome in every way a player can, and checks what each button does. It runs with
// real touches on a phone, where it also turns the phone, or with --keys as a computer player. It fails on any console
// error, and on a button that is off the page or smaller than 44 px.
//
//   node tools/pause.mjs <buildDir> [--keys] [--lang en] [--size 390x844] [--scale 1] [--pictures <dir>]
import { mkdirSync } from 'node:fs';
import { join } from 'node:path';
import { parseArgs } from 'node:util';
import { openPage, sleep } from './web-smoke.mjs';

const SMALLEST_BUTTON = 44;
const KEYS = { Space: [' ', 32], Escape: ['Escape', 27], Enter: ['Enter', 13], ArrowUp: ['ArrowUp', 38], ArrowDown: ['ArrowDown', 40] };

const { positionals: [buildDir], values: options } = parseArgs({
  allowPositionals: true,
  options: {
    keys: { type: 'boolean', default: false },
    lang: { type: 'string', default: 'zh' },
    size: { type: 'string' },
    scale: { type: 'string', default: '1' },
    pictures: { type: 'string' },
  },
});
if (!buildDir) {
  console.error('usage: node tools/pause.mjs <buildDir> [--keys] [--lang en] [--size 390x844] [--scale 1] [--pictures <dir>]');
  process.exit(2);
}

let [width, height] = (options.size ?? (options.keys ? '1440x900' : '390x844')).split('x').map(Number);
const screenNow = () => ({ width, height, deviceScaleFactor: Number(options.scale), mobile: !options.keys });
const page = await openPage(buildDir, { readyText: '[unity-web] ready', query: `?probe&lang=${options.lang}`, screen: screenNow() });

const state = async () => JSON.parse((await page.evaluate('window.gameState')) ?? 'null');

async function until(what, test, timeoutMs = 4000) {
  const deadline = Date.now() + timeoutMs;
  for (;;) {
    const now = await state();
    if (now && test(now)) return now;
    if (Date.now() > deadline) throw new Error(`Waited ${timeoutMs / 1000} s for ${what}. The game says ${JSON.stringify(now)}`);
    await sleep(60);
  }
}

const touch = (type, ...points) => page.send('Input.dispatchTouchEvent', { type, touchPoints: points.map(([x, y], id) => ({ x, y, id })) });
async function tap(x, y) {
  await touch('touchStart', [x, y]);
  await sleep(90);
  await touch('touchEnd');
}

async function type(...codes) {
  for (const code of codes) {
    const key = { code, key: KEYS[code][0], windowsVirtualKeyCode: KEYS[code][1] };
    await page.send('Input.dispatchKeyEvent', { type: 'keyDown', ...key });
    await sleep(90);
    await page.send('Input.dispatchKeyEvent', { type: 'keyUp', ...key });
    await sleep(90);
  }
}

async function press(name) {
  const { buttons } = await until(`a ${name} button`, (now) => now.buttons[name]);
  await tap(...buttons[name]);
}

const byTouch = {
  start: () => tap(width / 2, height * 0.86),
  pause: () => press('Pause'),
  goOn: () => press('GoOn'),
  startAgain: () => press('StartAgain'),
  title: () => press('Title'),
};
const byKeys = {
  start: () => type('Space'),
  pause: () => type('Escape'),
  goOn: () => type('Escape'),
  startAgain: () => type('ArrowDown', 'Enter'),
  title: () => type('ArrowUp', 'Enter'),
};
const player = options.keys ? byKeys : byTouch;

async function picture(name) {
  if (options.pictures) await page.screenshot(join(options.pictures, `${name}.png`));
}

function checkButtons({ buttons }) {
  for (const [name, [x, y, wide, high]] of Object.entries(buttons)) {
    if (Math.min(wide, high) < SMALLEST_BUTTON) throw new Error(`The ${name} button is only ${wide} x ${high} px`);
    const reach = SMALLEST_BUTTON / 2;
    if (x < reach || y < reach || x > width - reach || y > height - reach) throw new Error(`The ${name} button is off the page, at ${x}, ${y}`);
  }
}

const playing = (now) => now.step === 'Playing' && now.paused === null;

async function paused(how, what = 'Menu') {
  const before = await until(`the pause after ${how}`, (now) => now.paused === what);
  checkButtons(before);
  await sleep(700);
  if (JSON.stringify(await state()) !== JSON.stringify(before)) throw new Error(`The game moves behind the pause after ${how}`);
  console.log(`paused by ${how}`);
  return before;
}

async function goOn() {
  const before = JSON.stringify(await state());
  await player.goOn();
  await until('the game to go on', (now) => playing(now) && JSON.stringify(now) !== before);
}

async function turn() {
  [width, height] = [height, width];
  await page.resize(screenNow());
}

async function turnThePhone() {
  const { width: before } = await state();
  await turn();
  await paused('turning the phone', 'Turned');
  await picture('turned');
  await turn();
  await paused('turning it back');
  await goOn();
  await turn();
  await paused('turning it again', 'Turned');
  await player.startAgain();
  const now = await until('the level in the new shape', playing);
  if (now.width === before || now.width > now.height !== width > height) throw new Error(`The level kept its shape, ${now.width} x ${now.height}`);
  console.log(`started again in the new shape, ${now.width} x ${now.height}`);
  await sleep(1200);
  await picture('started-this-way');
  await turn();
  await paused('turning the phone upright', 'Turned');
  await player.startAgain();
  await until('the level to start again', playing);
}

/** A thumb stays where it steers while another finger taps. */
async function pauseWithTheOtherHand() {
  const { buttons } = await state();
  const thumb = [width / 2, height * 0.86];
  await touch('touchStart', thumb);
  await sleep(300);
  await touch('touchStart', thumb, buttons.Pause.slice(0, 2));
  await sleep(90);
  await touch('touchEnd', thumb);
  await paused('a second finger');
  await touch('touchEnd');
  await goOn();
}

try {
  if (options.pictures) mkdirSync(options.pictures, { recursive: true });
  if (!(await page.waitUntilReady(60_000))) throw new Error('The page never became ready');
  const title = await until('the title', (now) => now.step === 'Title', 5000);
  checkButtons(title);
  if (title.buttons.Pause) throw new Error('The title has a pause button and nothing to pause');
  await sleep(1200);
  await player.start();
  checkButtons(await until('the game to start', playing));
  await sleep(1200);

  await player.pause();
  await paused(options.keys ? 'the Escape key' : 'the pause button');
  await picture('paused');
  await goOn();

  await page.leave();
  await paused('leaving the page and coming back');
  await goOn();
  if (!options.keys) await pauseWithTheOtherHand();

  await player.pause();
  await paused('hand once more');
  await player.startAgain();
  const again = await until('the level to start again', playing);
  if (again.level !== 0) throw new Error(`Start again went to level ${again.level + 1}`);
  console.log('started again');
  if (!options.keys) await turnThePhone();

  await sleep(500);
  await player.pause();
  await paused('hand for the last time');
  await player.title();
  await until('the title', (now) => now.step === 'Title' && now.paused === null);
  console.log('back to the title');
  if (page.errors.length) throw new Error(`${page.errors.length} console errors`);
  console.log('zero console errors');
} catch (error) {
  console.error(error.message);
  for (const line of page.errors) console.error(`console error: ${line}`);
  process.exitCode = 1;
} finally {
  await page.close();
}
