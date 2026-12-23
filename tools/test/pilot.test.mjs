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
