using System.Collections.Concurrent;
using System.Reflection;

namespace CockroachGame
{
    public interface ISpecialAbility
    {
        bool CanUseAbility(UnitContext context);
        void UseAbility(UnitContext context);
    }

    public sealed class UnitContext
    {
        public required IUnit Self { get; init; }
        public required List<IUnit> Allies { get; init; }
        public required List<IUnit> Enemies { get; init; }
        public required int Position { get; init; }
        public required int TurnNumber { get; init; }
        public required Random Random { get; init; }
        public required BattleEventStream EventStream { get; init; }
    }

    [AttributeUsage(AttributeTargets.Class)]
    public sealed class UnitInfoAttribute : Attribute
    {
        public string Name { get; }
        public int Price { get; }

        public UnitInfoAttribute(string name, int price)
        {
            Name = name;
            Price = price;
        }
    }

    public interface IUnit
    {
        string Name { get; }
        int Price { get; }
        int MaxHP { get; }
        int HP { get; set; }
        bool IsAlive { get; }
        int ReceiveDamage(int damage);
        int KickUnit(IUnit target);
        int Heal(int amount);
    }

    public interface ICloneableUnit : IUnit
    {
        IUnit Clone();
    }

    public interface ICanBeHealed : IUnit { }

    public abstract class Unit : IUnit
    {
        private static readonly ConcurrentDictionary<Type, UnitInfoAttribute> InfoCache = new();
        private readonly UnitInfoAttribute _info;

        public string Name => _info.Name;
        public int Price => _info.Price;
        public abstract int MaxHP { get; }
        public int HP { get; set; }
        public abstract int Attack { get; }
        public abstract int Defence { get; }
        public bool IsAlive => HP > 0;

        protected Unit()
        {
            _info = GetInfo(GetType());
            HP = MaxHP;
        }

        public int ReceiveDamage(int damage)
        {
            int effectiveDamage = damage - Defence;
            if (effectiveDamage <= 0)
            {
                return 0;
            }

            HP = Math.Max(0, HP - effectiveDamage);
            return effectiveDamage;
        }

        public int KickUnit(IUnit target) => target.ReceiveDamage(Attack);

        public int Heal(int amount)
        {
            if (amount <= 0 || !IsAlive)
            {
                return 0;
            }

            int before = HP;
            HP = Math.Min(MaxHP, HP + amount);
            return HP - before;
        }

        private static UnitInfoAttribute GetInfo(Type type)
        {
            return InfoCache.GetOrAdd(type, static unitType =>
                unitType.GetCustomAttribute<UnitInfoAttribute>()
                ?? throw new InvalidOperationException($"Unit type '{unitType.Name}' is missing UnitInfoAttribute."));
        }
    }

    [UnitInfo("Warrior", 100)]
    public sealed class Warrior : Unit, ICloneableUnit, ICanBeHealed
    {
        public override int MaxHP => 120;
        public override int Attack => 25;
        public override int Defence => 10;

        public IUnit Clone() => new Warrior { HP = HP };
    }

    [UnitInfo("Giant", 130)]
    public sealed class Giant : Unit, ICloneableUnit, ICanBeHealed
    {
        public override int MaxHP => 300;
        public override int Attack => 25;
        public override int Defence => 10;

        public IUnit Clone() => new Giant { HP = HP };
    }

    [UnitInfo("Archer", 120)]
    public sealed class Archer : Unit, ISpecialAbility, ICloneableUnit, ICanBeHealed
    {
        public override int MaxHP => 40;
        public override int Attack => 10;
        public override int Defence => 5;

        private const int AirAttack = 30;

        public bool CanUseAbility(UnitContext context)
        {
            return context.Self.IsAlive && context.Enemies.Count > 0;
        }

        public void UseAbility(UnitContext context)
        {
            int position = context.Position;
            int minRange = Math.Max(1, position);
            int maxRange = Math.Min(5, position + 3);

            if (minRange > maxRange)
            {
                return;
            }

            int distance = context.Random.Next(minRange, maxRange + 1);
            int targetIndex = distance - 1;

            if (targetIndex >= context.Enemies.Count)
            {
                return;
            }

            IUnit target = context.Enemies[targetIndex];
            int damage = target.ReceiveDamage(AirAttack);

            context.EventStream.Publish(new BattleEvent
            {
                Turn = context.TurnNumber,
                Attacker = context.Self.Name,
                Target = target.Name,
                Damage = damage,
                IsKill = !target.IsAlive
            });
        }

        public IUnit Clone() => new Archer { HP = HP };
    }

    [UnitInfo("Wizard", 180)]
    public sealed class Wizard : Unit, ISpecialAbility
    {
        public override int MaxHP => 55;
        public override int Attack => 6;
        public override int Defence => 4;

        private const int CloneRange = 2;
        private const double CloneChance = 0.35;

        public bool CanUseAbility(UnitContext context)
        {
            if (!context.Self.IsAlive || context.TurnNumber < 2 || context.Allies.Count <= 1)
            {
                return false;
            }

            int selfIndex = context.Position - 1;
            return GetCloneCandidates(context.Allies, selfIndex).Count > 0;
        }

        public void UseAbility(UnitContext context)
        {
            int selfIndex = context.Position - 1;
            List<ICloneableUnit> candidates = GetCloneCandidates(context.Allies, selfIndex);

            if (candidates.Count == 0)
            {
                PublishStatus(context, "no clone targets");
                return;
            }

            if (context.Random.NextDouble() > CloneChance)
            {
                PublishStatus(context, "clone failed");
                return;
            }

            ICloneableUnit source = candidates[context.Random.Next(candidates.Count)];
            IUnit clone = source.Clone();
            context.Allies.Insert(selfIndex, clone);

            PublishStatus(context, $"cloned {source.Name}");
        }

        private static List<ICloneableUnit> GetCloneCandidates(List<IUnit> allies, int selfIndex)
        {
            int left = Math.Max(0, selfIndex - CloneRange);
            int right = Math.Min(allies.Count - 1, selfIndex + CloneRange);
            List<ICloneableUnit> list = new();

            for (int index = left; index <= right; index++)
            {
                if (index == selfIndex)
                {
                    continue;
                }

                IUnit unit = allies[index];
                if (unit.IsAlive && unit is ICloneableUnit cloneable)
                {
                    list.Add(cloneable);
                }
            }

            return list;
        }

        private static void PublishStatus(UnitContext context, string target)
        {
            context.EventStream.Publish(new BattleEvent
            {
                Turn = context.TurnNumber,
                Attacker = context.Self.Name,
                Target = target,
                Damage = 0,
                IsKill = false
            });
        }
    }

    [UnitInfo("Healer", 130)]
    public sealed class Healer : Unit, ISpecialAbility
    {
        public override int MaxHP => 70;
        public override int Attack => 6;
        public override int Defence => 6;

        private const int HealPower = 25;
        private const int HealRange = 2;

        public bool CanUseAbility(UnitContext context)
        {
            if (!context.Self.IsAlive || context.Position == 1)
            {
                return false;
            }

            int selfIndex = context.Position - 1;
            return GetHealCandidates(context.Allies, selfIndex).Count > 0;
        }

        public void UseAbility(UnitContext context)
        {
            int selfIndex = context.Position - 1;
            List<ICanBeHealed> candidates = GetHealCandidates(context.Allies, selfIndex);
            if (candidates.Count == 0)
            {
                return;
            }

            ICanBeHealed target = candidates[context.Random.Next(candidates.Count)];
            int healed = target.Heal(HealPower);
            if (healed <= 0)
            {
                return;
            }

            context.EventStream.Publish(new BattleEvent
            {
                Turn = context.TurnNumber,
                Attacker = context.Self.Name,
                Target = target.Name,
                Damage = -healed,
                IsKill = false
            });
        }

        private static List<ICanBeHealed> GetHealCandidates(List<IUnit> allies, int selfIndex)
        {
            int left = Math.Max(0, selfIndex - HealRange);
            int right = Math.Min(allies.Count - 1, selfIndex + HealRange);
            List<ICanBeHealed> list = new();

            for (int index = left; index <= right; index++)
            {
                if (index == selfIndex)
                {
                    continue;
                }

                IUnit unit = allies[index];
                if (unit.IsAlive && unit is ICanBeHealed healed && healed.HP < healed.MaxHP)
                {
                    list.Add(healed);
                }
            }

            return list;
        }
    }
}
