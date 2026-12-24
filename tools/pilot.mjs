// Decides where the ship should go, from the state the game shares under ?probe. Units are the game's field units.
const SHIP_SPEED = 620;
const ROOM = 46;
/** A bolt this close to the middle of the ship hits it. A slow one stays that close for a while. */
const TOUCH = 23;
const EDGE = 31;
const SWAY = 62;
const SWAY_MS = 1200;

function danger(state, x) {
  let sum = 0;
  for (const [boltX, boltY, speedX, speedY] of state.bolts) {
    const landsIn = (state.y - boltY) / speedY;
    const passes = TOUCH / speedY;
    if (landsIn < -passes || landsIn > 1.1) continue;
    const landsAt = boltX + speedX * landsIn;
    const shipAfter = (seconds) => state.x + Math.sign(x - state.x) * Math.min(Math.abs(x - state.x), SHIP_SPEED * Math.max(0, seconds - 0.1));
    const [from, to] = [shipAfter(landsIn - passes), shipAfter(landsIn + passes)];
    const crosses = landsAt > Math.min(from, to) && landsAt < Math.max(from, to);
    if (crosses || Math.abs(landsAt - to) < ROOM) sum += 3000 / (0.3 + Math.max(0, landsIn));
  }
  // An enemy this low has let go of the wave and dives.
  for (const [enemyX, enemyY] of state.enemies)
    if (enemyY > state.height * 0.55 && enemyY < state.height && Math.abs(enemyX - x) < ROOM + 40) sum += 4000;
  return sum;
}

/** The x to go to. `now` in milliseconds sets the sway that keeps the ship moving. */
export function pickTarget(state, now = 0) {
  const sway = Math.floor(now / SWAY_MS) % 2 ? SWAY / 2 : -SWAY / 2;
  const left = EDGE;
  const right = state.width - EDGE;
  const nearest = (x) => Math.min(...state.enemies.map(([enemyX]) => Math.abs(enemyX - x)), 999);
  let best = { cost: Infinity, x: state.x };
  for (let i = 0; i <= 32; i++) {
    const x = left + ((right - left) * i) / 32;
    const cost = danger(state, x) + nearest(x) + Math.abs(x - state.x) * 0.2;
    if (cost < best.cost) best = { cost, x };
  }
  const swayed = Math.min(right, Math.max(left, best.x + (state.bolts.length ? sway / 2 : sway)));
  return danger(state, swayed) > danger(state, best.x) ? best.x : swayed;
}
