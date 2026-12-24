import assert from 'node:assert/strict';
import { execFileSync } from 'node:child_process';
import { existsSync, readFileSync } from 'node:fs';
import { join } from 'node:path';
import { test } from 'node:test';
import { fileURLToPath } from 'node:url';

const root = fileURLToPath(new URL('../..', import.meta.url));
/** The last commit of the 2018 game, which holds the course's art, fonts, music and sounds. */
const ORIGINAL = 'b0a1e58e3d4168cb4fc7fb4150d6a3f6ab7c2b72';
const CODE = /\.(cs|asmdef|jslib|meta)$/;
const FONTS = 'Assets/LaserDefender/Fonts';
/** Every file with texts that the game shows. tools/fonts.py reads the same ones. */
const WORDS = ['Assets/LaserDefender/Rules/Words.cs', 'Assets/Kit/Core/PauseWords.cs'];

const git = (...args) => execFileSync('git', args, { cwd: root, encoding: 'utf8', windowsHide: true });
const files = git('ls-files', '--cached', '--others', '--exclude-standard', '-z').split('\0').filter((file) => file && existsSync(join(root, file)));
const read = (file) => readFileSync(join(root, file));

test('ASSETS.md lists every asset once, each with a source and a licence', () => {
  const assets = files.filter((file) => /^(Assets|docs)\//.test(file) && !CODE.test(file));
  const rows = read('ASSETS.md').toString('utf8').split('\n')
    .map((line) => line.split('|').map((cell) => cell.trim()))
    .filter((cells) => cells[1]?.startsWith('`'));

  assert.deepEqual(rows.map((cells) => cells[1].slice(1, -1)).sort(), assets.sort());
  for (const [, name, , source, licence] of rows) assert.ok(source && licence, `${name} needs a source and a licence`);
});

test('no file from the original game is left', () => {
  const blobs = (listing) => new Map(listing.trim().split('\n').map((line) => line.split(/\s+/)).map(([, , blob, ...name]) => [blob, name.join(' ')]));
  const original = blobs(git('ls-tree', '-r', ORIGINAL, '--', 'Assets'));
  const assets = files.filter((file) => file.startsWith('Assets/'));
  assert.ok(original.size > 60 && assets.length > 60, `compared ${assets.length} files with ${original.size}`);

  const hashes = git('hash-object', '--', ...assets).trim().split('\n');
  const left = assets.filter((_, i) => original.has(hashes[i]));
  assert.deepEqual(left, []);
});

/** The characters a TrueType font can draw. */
function charactersOf(font) {
  const tables = new Map();
  for (let i = 0; i < font.readUInt16BE(4); i++) {
    const at = 12 + i * 16;
    tables.set(font.toString('latin1', at, at + 4), font.readUInt32BE(at + 8));
  }
  const cmap = tables.get('cmap');
  const found = new Set();
  for (let i = 0; i < font.readUInt16BE(cmap + 2); i++) {
    const at = cmap + font.readUInt32BE(cmap + 4 + i * 8 + 4);
    if (font.readUInt16BE(at) !== 4) continue;
    const segments = font.readUInt16BE(at + 6) / 2;
    const ends = at + 14;
    const starts = ends + segments * 2 + 2;
    for (let s = 0; s < segments; s++)
      for (let code = font.readUInt16BE(starts + s * 2); code <= font.readUInt16BE(ends + s * 2); code++)
        if (code !== 0xffff) found.add(String.fromCharCode(code));
  }
  return found;
}

test('the fonts can draw every character of the game', () => {
  const words = WORDS.map((file) => read(file).toString('utf8')).join('\n');
  const shown = [...new Set([...words.matchAll(/"([^"]*)"/g)].flatMap(([, text]) => [...text]))];
  const latin = shown.filter((letter) => letter < '\x7f').concat([...'0123456789+']);
  assert.ok(shown.length > latin.length, 'The words have no Chinese');

  const missing = (font, letters) => {
    const has = charactersOf(read(`${FONTS}/${font}.ttf`));
    return letters.filter((letter) => !has.has(letter)).join('');
  };
  assert.deepEqual(
    { wide: missing('AnybodyWide-ExtraBold', latin), latin: missing('Anybody-ExtraBold', latin), title: missing('NotoSerifTC-Black', shown), body: missing('NotoSansTC-Regular', shown) },
    { wide: '', latin: '', title: '', body: '' },
  );
});
