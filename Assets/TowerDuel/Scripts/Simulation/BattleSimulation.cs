using System;
using System.Collections.Generic;

namespace TowerDuel.Simulation
{
    public enum Side { Player, Enemy }
    public enum BattleResult { Playing, PlayerWon, EnemyWon, Draw }
    public enum UnitRole { Tank, Fighter, Ranger }

    public sealed class BattleStats
    {
        public int Deployed { get; internal set; }
        public int Defeated { get; internal set; }
        public int Rallies { get; internal set; }
        public float TowerDamage { get; internal set; }
    }

    // Cosmetic notifications: effects never drive combat damage. Zero IDs represent towers.
    public readonly struct AttackEvent
    {
        public readonly int SourceId, TargetId;
        public readonly Side Side;
        public readonly float From, To, Damage;
        public readonly bool Ranged;
        public AttackEvent(int sourceId, int targetId, Side side, float from, float to, float damage, bool ranged)
        {
            SourceId = sourceId; TargetId = targetId; Side = side;
            From = from; To = to; Damage = damage; Ranged = ranged;
        }
    }

    public sealed class CardDefinition
    {
        public readonly string Name;
        public readonly UnitRole Role;
        public readonly int Cost;
        public readonly float Health, Damage, Speed, Range, AttackInterval;

        public CardDefinition(string name, int cost, float health, float damage,
            float speed, float range, float attackInterval, UnitRole role = UnitRole.Fighter)
        {
            Name = name; Cost = cost; Health = health; Damage = damage;
            Speed = speed; Range = range; AttackInterval = attackInterval;
            Role = role;
        }
    }

    public sealed class UnitState
    {
        public readonly int Id;
        public readonly Side Side;
        public readonly CardDefinition Card;
        public float Position { get; internal set; }
        public float Health { get; internal set; }
        public float AttackCooldown { get; internal set; }
        public int AttackCount { get; internal set; }
        public float RallyRemaining { get; internal set; }

        internal UnitState(int id, Side side, CardDefinition card, float position)
        {
            Id = id; Side = side; Card = card; Position = position; Health = card.Health;
        }
    }

    // Pure C#: no Unity objects, frame timing or input dependencies.
    public sealed class BattleSimulation
    {
        public const float Duration = 90f, MaxEnergy = 10f, EnergyPerSecond = 0.8f;
        public const float TowerMaxHealth = 1000f, PlayerTowerPosition = 5f, EnemyTowerPosition = 95f;
        public const float SurgeThreshold = 30f, RallyCost = 2f, RallyCooldown = 18f, RallyDuration = 4f;
        public static readonly IReadOnlyList<CardDefinition> Cards = Array.AsReadOnly(new[]
        {
            new CardDefinition("Tank", 5, 420f, 35f, 3.8f, 2.5f, 1.4f, UnitRole.Tank),
            new CardDefinition("Fighter", 3, 180f, 32f, 6f, 2.5f, 0.8f, UnitRole.Fighter),
            new CardDefinition("Ranger", 4, 110f, 24f, 4.8f, 14f, 1f, UnitRole.Ranger)
        });

        private readonly List<UnitState> units = new List<UnitState>();
        private readonly List<AttackEvent> attacks = new List<AttackEvent>();
        public IReadOnlyList<AttackEvent> Attacks { get; }
        private readonly System.Collections.ObjectModel.ReadOnlyCollection<UnitState> unitView;
        private readonly Random random;
        private readonly bool enemyAiEnabled;
        private readonly float[] towerCooldown = new float[2];
        private readonly float[] rallyCooldown = new float[2];
        private float[] positions = new float[32], damage = new float[32];
        public BattleStats PlayerStats { get; } = new BattleStats();
        public BattleStats EnemyStats { get; } = new BattleStats();
        public bool IsSurge => TimeRemaining <= SurgeThreshold;
        public float CurrentEnergyRate => EnergyPerSecond * (IsSurge ? 2f : 1f);
        public float PlayerRallyCooldown => rallyCooldown[0];
        public float EnemyRallyCooldown => rallyCooldown[1];
        private int nextId;
        private float aiCooldown = 1.5f;
        public IReadOnlyList<UnitState> Units => unitView;
        public float PlayerEnergy { get; private set; } = 5f;
        public float EnemyEnergy { get; private set; } = 5f;
        public float PlayerTowerHealth { get; private set; } = TowerMaxHealth;
        public float EnemyTowerHealth { get; private set; } = TowerMaxHealth;
        public float TimeRemaining { get; private set; } = Duration;
        public BattleResult Result { get; private set; } = BattleResult.Playing;

        public BattleSimulation(int seed = 1, bool enemyAiEnabled = true)
        {
            random = new Random(seed);
            this.enemyAiEnabled = enemyAiEnabled;
            unitView = units.AsReadOnly();
            Attacks = attacks.AsReadOnly();
        }

        public bool TryDeploy(Side side, int cardIndex, float position)
        {
            if (Result != BattleResult.Playing || cardIndex < 0 || cardIndex >= Cards.Count ||
                float.IsNaN(position) || float.IsInfinity(position)) return false;
            if (side != Side.Player && side != Side.Enemy) return false;
            if (side == Side.Player ? position < 12f || position > 44f : position < 56f || position > 88f)
                return false;
            var card = Cards[cardIndex];
            float energy = side == Side.Player ? PlayerEnergy : EnemyEnergy;
            if (energy < card.Cost) return false;
            if (side == Side.Player) PlayerEnergy -= card.Cost;
            else EnemyEnergy -= card.Cost;
            units.Add(new UnitState(++nextId, side, card, position));
            Stats(side).Deployed++;
            return true;
        }

        private BattleStats Stats(Side side) => side == Side.Player ? PlayerStats : EnemyStats;

        public bool TryRally(Side side)
        {
            if (Result != BattleResult.Playing || (side != Side.Player && side != Side.Enemy)) return false;
            float energy = side == Side.Player ? PlayerEnergy : EnemyEnergy;
            if (energy < RallyCost || rallyCooldown[(int)side] > 0f) return false;
            bool hasUnit = false;
            foreach (var unit in units) if (unit.Side == side) hasUnit = true;
            if (!hasUnit) return false;
            if (side == Side.Player) PlayerEnergy -= RallyCost; else EnemyEnergy -= RallyCost;
            rallyCooldown[(int)side] = RallyCooldown;
            foreach (var unit in units) if (unit.Side == side) unit.RallyRemaining = RallyDuration;
            Stats(side).Rallies++;
            return true;
        }

        // A small readable counter triangle, also used by the card descriptions.
        public static float MatchupDamage(CardDefinition attacker, CardDefinition defender)
        {
            if (attacker.Role == UnitRole.Ranger && defender.Role == UnitRole.Tank) return attacker.Damage * .7f;
            if (attacker.Role == UnitRole.Fighter && defender.Role == UnitRole.Tank) return attacker.Damage * 1.35f;
            if (attacker.Role == UnitRole.Ranger && defender.Role == UnitRole.Fighter) return attacker.Damage * 1.25f;
            return attacker.Damage;
        }

        // Caller supplies a fixed step no larger than 0.05 seconds.
        public void Tick(float deltaTime)
        {
            if (float.IsNaN(deltaTime) || deltaTime <= 0f || deltaTime > 0.05f)
                throw new ArgumentOutOfRangeException(nameof(deltaTime));
            attacks.Clear();
            if (Result != BattleResult.Playing) return;
            float dt = Math.Min(deltaTime, TimeRemaining);
            float normalSeconds = Math.Min(dt, Math.Max(0f, TimeRemaining - SurgeThreshold));
            TimeRemaining = Math.Max(0f, TimeRemaining - dt);
            float regeneration = EnergyPerSecond * (normalSeconds + (dt - normalSeconds) * 2f);
            PlayerEnergy = Math.Min(MaxEnergy, PlayerEnergy + regeneration);
            EnemyEnergy = Math.Min(MaxEnergy, EnemyEnergy + regeneration);
            for (int side = 0; side < 2; side++) rallyCooldown[side] = Math.Max(0f, rallyCooldown[side] - dt);
            if (enemyAiEnabled) UpdateAi(dt);

            // Read one snapshot, then apply movement and damage together. Neither side gets first-hit priority.
            if (units.Count > positions.Length)
            {
                Array.Resize(ref positions, units.Count * 2);
                Array.Resize(ref damage, units.Count * 2);
            }
            Array.Clear(damage, 0, units.Count);
            float playerTowerDamage = 0f, enemyTowerDamage = 0f;
            for (int i = 0; i < units.Count; i++)
            {
                var unit = units[i];
                bool rallied = unit.RallyRemaining > 0;
                unit.RallyRemaining = Math.Max(0f, unit.RallyRemaining - dt);
                unit.AttackCooldown = Math.Max(0f, unit.AttackCooldown - dt * (rallied ? 1.35f : 1f));
                float targetPosition = unit.Side == Side.Player ? EnemyTowerPosition : PlayerTowerPosition;
                float distance = Math.Abs(targetPosition - unit.Position);
                int target = -1;
                for (int j = 0; j < units.Count; j++)
                {
                    if (units[j].Side == unit.Side) continue;
                    float candidate = Math.Abs(units[j].Position - unit.Position);
                    if (candidate < distance) { target = j; distance = candidate; targetPosition = units[j].Position; }
                }
                positions[i] = unit.Position;
                if (distance <= unit.Card.Range + 0.001f)
                {
                    if (unit.AttackCooldown > 0f) continue;
                    unit.AttackCooldown = unit.Card.AttackInterval;
                    unit.AttackCount++;
                    float hitDamage = target >= 0 ? MatchupDamage(unit.Card, units[target].Card) : unit.Card.Damage;
                    attacks.Add(new AttackEvent(unit.Id, target >= 0 ? units[target].Id : 0,
                        unit.Side, unit.Position, targetPosition, hitDamage, unit.Card.Range > 3f));
                    if (target >= 0) damage[target] += hitDamage;
                    else if (unit.Side == Side.Player) enemyTowerDamage += hitDamage;
                    else playerTowerDamage += hitDamage;
                }
                else
                {
                    float movement = Math.Min(unit.Card.Speed * dt * (rallied ? 1.2f : 1f), distance - unit.Card.Range);
                    positions[i] += Math.Sign(targetPosition - unit.Position) * movement;
                }
            }
            for (int side = 0; side < 2; side++)
            {
                towerCooldown[side] = Math.Max(0f, towerCooldown[side] - dt);
                if (towerCooldown[side] > 0f) continue;
                float position = side == 0 ? PlayerTowerPosition : EnemyTowerPosition;
                float nearest = 22f;
                int target = -1;
                for (int i = 0; i < units.Count; i++)
                {
                    if ((int)units[i].Side == side) continue;
                    float distance = Math.Abs(units[i].Position - position);
                    if (distance <= nearest) { target = i; nearest = distance; }
                }
                if (target >= 0)
                {
                    damage[target] += 36f; towerCooldown[side] = 1f;
                    attacks.Add(new AttackEvent(0, units[target].Id, (Side)side, position,
                        units[target].Position, 36f, true));
                }
            }
            for (int i = 0; i < units.Count; i++)
            {
                units[i].Position = positions[i];
                units[i].Health = Math.Max(0f, units[i].Health - damage[i]);
                if (units[i].Health <= 0) Stats(units[i].Side == Side.Player ? Side.Enemy : Side.Player).Defeated++;
            }
            units.RemoveAll(unit => unit.Health <= 0f);
            PlayerStats.TowerDamage += Math.Min(EnemyTowerHealth, enemyTowerDamage);
            EnemyStats.TowerDamage += Math.Min(PlayerTowerHealth, playerTowerDamage);
            PlayerTowerHealth = Math.Max(0f, PlayerTowerHealth - playerTowerDamage);
            EnemyTowerHealth = Math.Max(0f, EnemyTowerHealth - enemyTowerDamage);
            if (PlayerTowerHealth <= 0f || EnemyTowerHealth <= 0f || TimeRemaining <= 0f)
            {
                Result = PlayerTowerHealth == EnemyTowerHealth ? BattleResult.Draw :
                    PlayerTowerHealth > EnemyTowerHealth ? BattleResult.PlayerWon : BattleResult.EnemyWon;
            }
        }

        private void UpdateAi(float dt)
        {
            aiCooldown -= dt;
            if (aiCooldown > 0f) return;
            int tanks = 0, allies = 0, threats = 0;
            bool incomingTank = false;
            foreach (var unit in units)
            {
                if (unit.Side == Side.Enemy)
                {
                    allies++;
                    if (unit.Card.Role == UnitRole.Tank) tanks++;
                }
                else if (unit.Position >= 48)
                {
                    threats++;
                    if (unit.Card.Role == UnitRole.Tank) incomingTank = true;
                }
            }
            if (allies >= 2 && threats > 0 && EnemyEnergy >= 6) TryRally(Side.Enemy);
            int start = incomingTank ? 1 : tanks == 0 ? 0 : 2;
            if (random.Next(5) == 0) start = random.Next(Cards.Count);
            for (int offset = 0; offset < Cards.Count; offset++)
            {
                float position = threats > 0 ? 62f + (float)random.NextDouble() * 5f : 77f + (float)random.NextDouble() * 7f;
                if (!TryDeploy(Side.Enemy, (start + offset) % Cards.Count, position)) continue;
                break;
            }
            aiCooldown = 1.3f + (float)random.NextDouble() * 1.5f;
        }
    }
}
