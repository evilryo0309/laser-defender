import assert from 'node:assert/strict';
import { test } from 'node:test';
import { pickTarget } from '../pilot.mjs';

const calm = { x: 195, y: 664, width: 390, height: 844, enemies: [[195, 150]], bolts: [] };

test('it lines up under the nearest enemy', () => {
  const target = pickTarget({ ...calm, enemies: [[90, 150], [330, 150]], x: 300 });
  assert.ok(Math.abs(target - 330) < 35, `went to ${target}`);
});

test('it steps away from a bolt that is about to land', () => {
  const target = pickTarget({ ...calm, bolts: [[195, 560, 0, 300]] });
  assert.ok(Math.abs(target - 195) > 40, `stayed at ${target}`);
});

test('it never stays in one place, because the wave takes aim at a ship that does', () => {
  const first = pickTarget(calm, 0);
  const later = pickTarget(calm, 1200);
  assert.ok(Math.abs(first - later) > 50, `${first} then ${later}`);
});

// A moment that cost the pilot a hit on a phone held sideways, where a slow bolt stays level with the ship for a while.
const low = { y: 240, width: 844, height: 320 };

test('it does not fly through a slow bolt on its left', () => {
  const target = pickTarget({ ...low, x: 333, enemies: [[260, 104]], bolts: [[311, 239.7, 34.3, 128.8]] });
  assert.ok(target >= 333, `the bolt is at 311, and it went from 333 to ${target}`);
});

test('it does not fly through a slow bolt on its right', () => {
  const target = pickTarget({ ...low, x: 511, enemies: [[584, 104]], bolts: [[533, 239.7, -34.3, 128.8]] });
  assert.ok(target <= 511, `the bolt is at 533, and it went from 511 to ${target}`);
});

test('it flies on when a slow bolt has passed', () => {
  const target = pickTarget({ ...low, x: 333, enemies: [[260, 104]], bolts: [[311, 275, 34.3, 128.8]] });
  assert.ok(target < 300, `stayed at ${target}`);
});
