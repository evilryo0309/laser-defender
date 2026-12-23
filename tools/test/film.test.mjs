import assert from 'node:assert/strict';
import { test } from 'node:test';
import { filmList } from '../film.mjs';

test('frames that arrive out of order are shown in the order they were drawn, each until the next one', () => {
  const list = filmList([{ file: 'b.png', at: 10.5 }, { file: 'a.png', at: 10 }, { file: 'same.png', at: 10.5 }, { file: 'c.png', at: 11.25 }]);

  assert.equal(list, 'ffconcat version 1.0\nfile a.png\nduration 0.5000\nfile b.png\nduration 0.7500\nfile c.png\n');
});
