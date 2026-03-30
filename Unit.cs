using System;
namespace CockroachGame
{
    public interface ISpecialAbility
    {
        bool CanUseAbility(UnitContext context);
        void UseAbility(UnitContext context);
    }
    public interface ICanBeCloned { }

    public class UnitContext
    {
        public Unit Self { get; init; }
        public List<Unit> Allies { get; init; }
        public List<Unit> Enemies { get; init; }
        public int Position { get; init; }
        public int TurnNumber { get; init; }
        public Random Random { get; init; }
        public BattleLog Log { get; init; }
    }


    public abstract class Unit
    {
        public abstract string Name { get; }
        public abstract int MaxHP { get; }
        public int HP { get; set; }
        public abstract int Attack { get; }
        public abstract int Defence { get; }
        public abstract int Price { get; }

        public bool IsAlive => HP > 0;

        public Unit()
        {
            HP = MaxHP;
        }

        public int ReceiveDamage(int damage)
        {
            damage -= Defence;

            if (damage <= 0)
                return 0;

            HP -= damage;
            if (HP < 0) HP = 0;
            return damage;
        }

        public int KickUnit(Unit target)
        {
            return target.ReceiveDamage(Attack);
        }
    }


    public class Warrior : Unit, ICanBeCloned
    {
        public override string Name => "Warrior";
        public override int MaxHP => 120;
        public override int Attack => 25;
        public override int Defence => 10;
        public override int Price => 100;
    }

    public class Archer : Unit, ISpecialAbility, ICanBeCloned
    {
        public override string Name => "Archer";
        public override int MaxHP => 40;
        public override int Attack => 10;
        public override int Defence => 5;
        public override int Price => 120;

        public int AirAttack => 30;

        public bool CanUseAbility(UnitContext context) =>
            context.Self.IsAlive
            && context.Enemies.Count > 0;

        public void UseAbility(UnitContext context)
        {
            int position = context.Position;
            int minRange = Math.Max(1, position);
            int maxRange = Math.Min(5, position + 3);

            int distance = context.Random.Next(minRange, maxRange + 1);
            int targetIndex = distance - 1;

            if (targetIndex >= context.Enemies.Count) return;

            var target = context.Enemies[targetIndex];
            int damage = target.ReceiveDamage(AirAttack);

            context.Log.AddEvent(new BattleEvent
            {
                Turn = context.TurnNumber,
                Attacker = context.Self.Name,
                Target = target.Name,
                Damage = damage,
                IsKill = !target.IsAlive,
            });
        }
        public class Wizard : Unit, ISpecialAbility
        {
            public override string Name => "Wizard";
            public override int MaxHP => 55;
            public override int Attack => 6;
            public override int Defence => 4;
            public override int Price => 180;

            // MVP-настройки
            public int CloneRange => 2;            // “поблизости”
            public double CloneChance => 0.35;     // “с каким-то шансом”

            public bool CanUseAbility(UnitContext context)
            {
                if (!context.Self.IsAlive) return false;
                if (context.TurnNumber < 2) return false; // чтобы выглядело как “update 2”
                if (context.Allies.Count <= 1) return false;

                int selfIndex = context.Position - 1;
                return GetCloneCandidates(context.Allies, selfIndex).Count > 0;
            }

            public void UseAbility(UnitContext context)
            {
                int selfIndex = context.Position - 1;

                var candidates = GetCloneCandidates(context.Allies, selfIndex);
                if (candidates.Count == 0)
                {
                    context.Log.AddEvent(new BattleEvent
                    {
                        Turn = context.TurnNumber,
                        Attacker = context.Self.Name,
                        Target = "no clone targets",
                        Damage = 0,
                        IsKill = false
                    });
                    return;
                }

                // шанс
                if (context.Random.NextDouble() > CloneChance)
                {
                    context.Log.AddEvent(new BattleEvent
                    {
                        Turn = context.TurnNumber,
                        Attacker = context.Self.Name,
                        Target = "clone failed",
                        Damage = 0,
                        IsKill = false
                    });
                    return;
                }

                var source = candidates[context.Random.Next(candidates.Count)];
                Unit? clone = CreateClone(source);
                if (clone == null)
                {
                    context.Log.AddEvent(new BattleEvent
                    {
                        Turn = context.TurnNumber,
                        Attacker = context.Self.Name,
                        Target = "clone unsupported",
                        Damage = 0,
                        IsKill = false
                    });
                    return;
                }

                // ВСТАВЛЯЕМ ПЕРЕД СОБОЙ В ОЧЕРЕДЬ
                context.Allies.Insert(selfIndex, clone);

                context.Log.AddEvent(new BattleEvent
                {
                    Turn = context.TurnNumber,
                    Attacker = context.Self.Name,
                    Target = $"cloned {source.Name}",
                    Damage = 0,
                    IsKill = false
                });
            }

            private List<Unit> GetCloneCandidates(List<Unit> allies, int selfIndex)
            {
                int left = Math.Max(0, selfIndex - CloneRange);
                int right = Math.Min(allies.Count - 1, selfIndex + CloneRange);

                var list = new List<Unit>();
                for (int i = left; i <= right; i++)
                {
                    if (i == selfIndex) continue;
                    var u = allies[i];
                    if (!u.IsAlive) continue;

                    // только те, кто "разрешён" по ТЗ
                    if (u is ICanBeCloned) list.Add(u);
                }
                return list;
            }

            private Unit? CreateClone(Unit source)
            {
                return source switch
                {
                    Warrior => new Warrior(),
                    Archer => new Archer(),
                    _ => null
                };
            }
        }
    }
}

