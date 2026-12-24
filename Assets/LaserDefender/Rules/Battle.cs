using System;
using System.Collections.Generic;
using Kit;

namespace LaserDefender
{
    public enum Outcome { Fighting, Cleared, Lost }

    /// <summary>One level from its first wave to its end. It knows nothing about Unity, the screen or the clock on the wall.</summary>
    public sealed class Battle
    {
        public const int GuardHits = 2, BossHits = 48;
        public const int GuardPoints = 150, BossPoints = 1500;
        public const float ArriveEvery = 0.12f, ArriveFor = 0.6f;
        private const float ArriveFrom = 160f, BetweenWaves = 0.5f;

        // A ship that stays within StillRoom for StillFor is watched. After FirstWatch or WatchFor more, an enemy fires at it.
        private const float StillRoom = 48f, StillFor = 0.8f, FirstWatch = 1.5f, WatchFor = 0.6f, WatchAgain = 0.15f;
        private const float AimedSpeed = 480f;

        private const float Shiver = 0.45f, ReturnFor = 0.9f;

        private readonly Level level;
        private readonly Dice dice;
        private readonly List<Enemy> enemies = new List<Enemy>();
        private readonly List<Shot> shots = new List<Shot>();
        private readonly List<Bolt> bolts = new List<Bolt>();

        private Formation formation;
        private int wave = -1;
        private float waveAge;
        private float stillAt, still, watchFor = FirstWatch;
        private float untilDive, untilFan;

        public readonly Field Field;
        public readonly Ship Ship;

        public Outcome Outcome { get; private set; }
        public float Time { get; private set; }
        public int Down { get; private set; }
        public int Total { get; }

        public IReadOnlyList<Enemy> Enemies => enemies;
        public IReadOnlyList<Shot> Shots => shots;
        public IReadOnlyList<Bolt> Bolts => bolts;

        /// <summary>How far the aim has closed on a ship that stands still, from 0 to 1.</summary>
        public float Watch => Outcome == Outcome.Fighting ? Curve.Seg(still, StillFor, StillFor + watchFor) : 0f;

        /// <summary>How close the boss is to its next fan, from 0 to 1.</summary>
        public float Charge => 1f - Curve.Clamp01(untilFan / 0.6f);

        public Battle(Level level, Field field, Dice dice)
        {
            this.level = level;
            this.dice = dice;
            Field = field;
            Ship = new Ship(field);
            stillAt = Ship.X;
            foreach (var each in level.Waves) Total += new Formation(each, field, 0f).Count;
            NextWave();
        }

        private Battle(Battle ended, Field field)
        {
            level = ended.level;
            dice = ended.dice;
            Field = field;
            Ship = new Ship(ended.Ship, field);
            (Outcome, Time, Down, Total) = (ended.Outcome, ended.Time, ended.Down, ended.Total);
            (wave, waveAge, untilFan) = (ended.wave, ended.waveAge, ended.untilFan);
            FormWave();
            foreach (var place in enemies) place.HitsLeft = 0;
            foreach (var survivor in ended.enemies)
                if (survivor.Alive) FindPlace(survivor.Index)?.TakeOver(survivor);
        }

        /// <summary>
        /// A battle that has ended, drawn on another field. The enemies that are left form up in the new shape, and what
        /// was in the air is gone.
        /// </summary>
        public Battle MovedTo(Field field) => new Battle(this, field);

        public void Step(float dt, in Controls controls, List<Happening> log)
        {
            Time += dt;
            waveAge += dt;
            if (Ship.Alive) FlyShip(dt, controls, log);
            MoveEnemies(dt, log);
            MoveShots(dt, log);
            MoveBolts(dt, log);
            RamShip(log);
            if (Outcome != Outcome.Fighting) return;
            Attack(dt, log);
            EndWave();
        }

        private void NextWave()
        {
            wave++;
            // The pause before a wave, so the first enemy of it is not there at once.
            waveAge = wave == 0 ? 0f : -BetweenWaves;
            FormWave();
            untilDive = level.DiveEvery + ArriveEvery * formation.Count;
            untilFan = Field.Fan.Every + ArriveFor;
        }

        private void FormWave()
        {
            formation = new Formation(level.Waves[wave], Field, level.MarchSpeed);
            enemies.Clear();
            for (var i = 0; i < formation.Count; i++)
            {
                var boss = formation.HasBoss && i == 0;
                enemies.Add(new Enemy(boss ? EnemyKind.Boss : EnemyKind.Guard, i, boss ? Field.BossRadius : Field.EnemyRadius, boss ? BossHits : GuardHits));
            }
            foreach (var enemy in enemies) Settle(enemy);
        }

        /// <summary>The same place as before, or a free one where the new shape has fewer. Null when all are taken.</summary>
        private Enemy FindPlace(int index) => index < enemies.Count ? enemies[index] : enemies.Find(place => !place.Alive);

        private void EndWave()
        {
            foreach (var enemy in enemies)
                if (enemy.Alive) return;
            if (wave == level.Waves.Count - 1) Outcome = Outcome.Cleared;
            else NextWave();
        }

        private void FlyShip(float dt, in Controls controls, List<Happening> log)
        {
            Ship.Move(dt, controls);
            if (!Ship.Shoots(dt, controls.Fire && Outcome == Outcome.Fighting)) return;
            var tip = Ship.Y - Ship.HalfWidth;
            shots.Add(new Shot { X = Ship.X, Y = tip });
            log.Add(new Happening(What.ShotFired, Ship.X, tip));
        }

        private void MoveEnemies(float dt, List<Happening> log)
        {
            foreach (var enemy in enemies)
            {
                if (!enemy.Alive) continue;
                enemy.SinceHit += dt;
                Settle(enemy);
                if (enemy.IsDiving) MoveDiver(enemy, dt, log);
            }
        }

        /// <summary>Puts an enemy in its place in the formation, or on its way there.</summary>
        private void Settle(Enemy enemy)
        {
            enemy.Born = Curve.Clamp01((waveAge - enemy.Index * ArriveEvery) / ArriveFor);
            formation.At(enemy.Index, waveAge, out var x, out var y);
            enemy.X = x;
            enemy.Y = y - (1f - Curve.Out(enemy.Born)) * ArriveFrom;
        }

        private void MoveDiver(Enemy enemy, float dt, List<Happening> log)
        {
            float homeX = enemy.X, homeY = enemy.Y;
            var before = enemy.Dive.Value;
            var now = before + dt;
            enemy.Dive = now;
            if (now < 0f) return;
            if (before < 0f)
            {
                enemy.DiveFromX = homeX;
                enemy.DiveFromY = homeY;
                enemy.DiveToX = Ship.X;
                log.Add(new Happening(What.Dived, homeX, homeY));
            }
            if (now < Field.DiveFor)
            {
                var way = now / Field.DiveFor;
                enemy.X = Curve.Mix(enemy.DiveFromX, enemy.DiveToX, Curve.Smooth(way * 1.7f));
                enemy.Y = Curve.Mix(enemy.DiveFromY, Field.Height + enemy.Radius * 2f, way * (0.35f + 0.65f * way));
                return;
            }
            enemy.Y = Curve.Mix(-enemy.Radius * 2f, homeY, Curve.Out((now - Field.DiveFor) / ReturnFor));
            if (now >= Field.DiveFor + ReturnFor) enemy.Dive = null;
        }

        private void MoveShots(float dt, List<Happening> log)
        {
            for (var i = shots.Count - 1; i >= 0; i--)
            {
                var shot = shots[i];
                shot.Y -= Field.ShotSpeed * dt;
                shots[i] = shot;
                if (shot.Y < -40f || Strikes(shot, log)) shots.RemoveAt(i);
            }
        }

        private bool Strikes(in Shot shot, List<Happening> log)
        {
            foreach (var enemy in enemies)
            {
                if (!enemy.Alive || enemy.Born <= 0f) continue;
                float dx = shot.X - enemy.X, dy = shot.Y - enemy.Y, near = enemy.Radius + 3f;
                if (dx * dx + dy * dy > near * near) continue;
                enemy.HitsLeft--;
                enemy.SinceHit = 0f;
                if (enemy.Alive)
                {
                    log.Add(new Happening(What.EnemyHit, shot.X, shot.Y));
                    return true;
                }
                Down++;
                log.Add(new Happening(What.EnemyDown, enemy.X, enemy.Y, enemy.Kind == EnemyKind.Boss ? BossPoints : GuardPoints));
                return true;
            }
            return false;
        }

        private void MoveBolts(float dt, List<Happening> log)
        {
            for (var i = bolts.Count - 1; i >= 0; i--)
            {
                var bolt = bolts[i];
                bolt.X += bolt.VX * dt;
                bolt.Y += bolt.VY * dt;
                bolts[i] = bolt;
                var hit = Ship.Touches(bolt.X, bolt.Y, Bolt.Radius * Field.Small);
                if (hit) HitShip(log);
                var gone = bolt.X < -40f || bolt.X > Field.Width + 40f || bolt.Y > Field.ShipY(Math.Clamp(bolt.X, 0f, Field.Width)) + 34f;
                if (hit || gone) bolts.RemoveAt(i);
            }
        }

        private void RamShip(List<Happening> log)
        {
            foreach (var enemy in enemies)
                if (enemy.Alive && Ship.Touches(enemy.X, enemy.Y, enemy.Radius)) HitShip(log);
        }

        private void HitShip(List<Happening> log)
        {
            if (Outcome != Outcome.Fighting) return;
            Ship.TakeHit();
            log.Add(new Happening(Ship.Alive ? What.ShipHit : What.ShipDown, Ship.X, Ship.Y));
            if (!Ship.Alive) Outcome = Outcome.Lost;
        }

        private void Attack(float dt, List<Happening> log)
        {
            foreach (var enemy in enemies)
                if (enemy.Ready && enemy.Kind == EnemyKind.Guard && dice.Chance(level.ShotsPerSecond * dt))
                    Shoot(enemy, 0f, level.BoltSpeed * Field.BoltPace, false, What.BoltFired, log);
            if (formation.HasBoss) FireFan(dt, log);
            if (level.DiveEvery > 0f) SendDiver(dt);
            if (level.Watches) WatchShip(dt, log);
        }

        /// <param name="lean">Angle away from straight down, in radians.</param>
        private void Shoot(Enemy from, float lean, float speed, bool aimed, What what, List<Happening> log)
        {
            float side = (float)Math.Sin(lean), down = (float)Math.Cos(lean);
            float x = from.X + side * from.Radius, y = from.Y + down * from.Radius;
            bolts.Add(new Bolt { X = x, Y = y, VX = side * speed, VY = down * speed, Aimed = aimed });
            log.Add(new Happening(what, x, y));
        }

        private void FireFan(float dt, List<Happening> log)
        {
            var boss = enemies[0];
            if (!boss.Ready) return;
            untilFan -= dt;
            if (untilFan > 0f) return;
            untilFan = Field.Fan.Every;
            // Half a gap to either side at random, so no place on the ground is always safe.
            var shift = dice.Next() - 0.5f;
            for (var i = 0; i < Field.Fan.Bolts; i++)
                Shoot(boss, (i - (Field.Fan.Bolts - 1) / 2f + shift) * Field.Fan.Gap, level.BoltSpeed * Field.BoltPace * Field.Fan.Pace, false, What.FanFired, log);
        }

        private void SendDiver(float dt)
        {
            untilDive -= dt;
            if (untilDive > 0f) return;
            untilDive = level.DiveEvery;
            var diver = PickReady();
            if (diver != null) diver.Dive = -Shiver;
        }

        private void WatchShip(float dt, List<Happening> log)
        {
            if (Math.Abs(Ship.X - stillAt) > StillRoom)
            {
                stillAt = Ship.X;
                still = 0f;
            }
            var shooter = PickReady();
            if (shooter == null)
            {
                // Between waves nobody can aim, but the time still counts.
                still = Math.Min(still + dt, StillFor);
                return;
            }
            still += dt;
            if (still < StillFor + watchFor) return;
            still = StillFor - WatchAgain;
            watchFor = WatchFor;
            var lean = (float)Math.Atan2(Ship.X - shooter.X, Ship.Y - shooter.Y);
            Shoot(shooter, lean, AimedSpeed * Field.AimedPace, true, What.AimedBolt, log);
        }

        private Enemy PickReady()
        {
            var ready = 0;
            foreach (var enemy in enemies)
                if (enemy.Ready) ready++;
            if (ready == 0) return null;
            var pick = dice.Pick(ready);
            foreach (var enemy in enemies)
                if (enemy.Ready && pick-- == 0) return enemy;
            return null;
        }
    }
}
