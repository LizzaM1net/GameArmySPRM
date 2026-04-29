using System.Reflection;

namespace CockroachGame
{
    public interface ISpecialAbility
    {
        bool CanUseAbility(UnitContext context);
        void UseAbility(UnitContext context);
    }

    public class UnitContext
    {
        public IUnit Self { get; init; }
        public List<IUnit> Allies { get; init; }
        public List<IUnit> Enemies { get; init; }
        public int Position { get; init; }      // 1-based
        public int TurnNumber { get; init; }
        public Random Random { get; init; }
        public BattleEventStream EventStream { get; init; }
    }

    [AttributeUsage(AttributeTargets.Class)]
    public class UnitInfoAttribute : Attribute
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
        public string Name { get; }
        public int Price { get; }
        public int MaxHP { get; }
        public int HP { get; set; }
        public bool IsAlive { get; }
        public int ReceiveDamage(int damage);
        public int KickUnit(IUnit target);
        public int Heal(int amount);
    }

    public interface ICanBeCloned : IUnit {
        public ICanBeCloned Clone();
    }

    // Флажок: кого вообще можно лечить
    public interface ICanBeHealed : IUnit { }

    public abstract class Unit : IUnit
    {
        public string Name => GetType().GetCustomAttribute<UnitInfoAttribute>()!.Name;
        public int Price => GetType().GetCustomAttribute<UnitInfoAttribute>()!.Price;
        public abstract int MaxHP { get; }
        public int HP { get; set; }
        public abstract int Attack { get; }
        public abstract int Defence { get; }

        public bool IsAlive => HP > 0;

        public Unit()
        {
            HP = MaxHP;
        }

        public int ReceiveDamage(int damage)
        {
            damage -= Defence;
            if (damage <= 0) return 0;

            HP -= damage;
            if (HP < 0) HP = 0;
            return damage;
        }

        public int KickUnit(IUnit target)
        {
            return target.ReceiveDamage(Attack);
        }

        public int Heal(int amount)
        {
            if (amount <= 0 || !IsAlive) return 0;

            int before = HP;
            HP = Math.Min(MaxHP, HP + amount);
            return HP - before;
        }
    }

    [UnitInfo("Warrior", 100)]
    public class Warrior : Unit, ICanBeCloned, ICanBeHealed
    {
        public override int MaxHP => 120;
        public override int Attack => 25;
        public override int Defence => 10;

        public ICanBeCloned Clone()
        {
            Warrior newUnit = new Warrior();
            newUnit.HP = HP;
            return newUnit;
        }
    }

    [UnitInfo("Giant", 130)]
    public class Giant : Unit, ICanBeCloned, ICanBeHealed
    {
        public override int MaxHP => 300;
        public override int Attack => 25;
        public override int Defence => 10;

        public ICanBeCloned Clone()
        {
            Giant newUnit = new Giant();
            newUnit.HP = HP;
            return newUnit;
        }
    }

    [UnitInfo("Archer", 120)]
    public class Archer : Unit, ISpecialAbility, ICanBeCloned, ICanBeHealed
    {
        public override int MaxHP => 40;
        public override int Attack => 10;
        public override int Defence => 5;

        public int AirAttack => 30;

        public bool CanUseAbility(UnitContext context)
        {
            return context.Self.IsAlive && context.Enemies.Count > 0;
        }

        public void UseAbility(UnitContext context)
        {
            int position = context.Position;

            int minRange = Math.Max(1, position);
            int maxRange = Math.Min(5, position + 3);

            if (minRange > maxRange) return;

            int distance = context.Random.Next(minRange, maxRange + 1);
            int targetIndex = distance - 1;

            if (targetIndex >= context.Enemies.Count) return;

            var target = context.Enemies[targetIndex];
            int damage = target.ReceiveDamage(AirAttack);

            context.EventStream.Publish(new BattleEvent
            {
                Turn = context.TurnNumber,
                Attacker = context.Self.Name,
                Target = target.Name,
                Damage = damage,
                IsKill = !target.IsAlive,
            });
        }

        public ICanBeCloned Clone()
        {
            Archer newUnit = new Archer();
            newUnit.HP = HP;
            return newUnit;
        }
    }

    [UnitInfo("Wizard", 180)]
    public class Wizard : Unit, ISpecialAbility
    {
        public override int MaxHP => 55;
        public override int Attack => 6;
        public override int Defence => 4;
        
        public int CloneRange => 2;
        public double CloneChance => 0.35;

        public bool CanUseAbility(UnitContext context)
        {
            if (!context.Self.IsAlive) return false;
            if (context.TurnNumber < 2) return false;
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
                context.EventStream.Publish(new BattleEvent
                {
                    Turn = context.TurnNumber,
                    Attacker = context.Self.Name,
                    Target = "no clone targets",
                    Damage = 0,
                    IsKill = false
                });
                return;
            }

            if (context.Random.NextDouble() > CloneChance)
            {
                context.EventStream.Publish(new BattleEvent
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
            IUnit clone = source.Clone();

            if (clone == null)
            {
                context.EventStream.Publish(new BattleEvent
                {
                    Turn = context.TurnNumber,
                    Attacker = context.Self.Name,
                    Target = "clone unsupported",
                    Damage = 0,
                    IsKill = false
                });
                return;
            }

            context.Allies.Insert(selfIndex, clone);

            context.EventStream.Publish(new BattleEvent
            {
                Turn = context.TurnNumber,
                Attacker = context.Self.Name,
                Target = $"cloned {source.Name}",
                Damage = 0,
                IsKill = false
            });
        }

        private List<ICanBeCloned> GetCloneCandidates(List<IUnit> allies, int selfIndex)
        {
            int left = Math.Max(0, selfIndex - CloneRange);
            int right = Math.Min(allies.Count - 1, selfIndex + CloneRange);

            var list = new List<ICanBeCloned>();

            for (int i = left; i <= right; i++)
            {
                if (i == selfIndex) continue;

                var u = allies[i];
                if (!u.IsAlive) continue;
                if (u is Wizard) continue;
                if (u is Healer) continue;

                if (u is ICanBeCloned clonable)
                    list.Add(clonable);
            }

            return list;
        }
    }

    [UnitInfo("Healer", 130)]
    public class Healer : Unit, ISpecialAbility
    {
        public override int MaxHP => 70;
        public override int Attack => 6;
        public override int Defence => 6;

        public int HealPower => 25;
        public int HealRange => 2;

        public bool CanUseAbility(UnitContext context)
        {
            if (!context.Self.IsAlive) return false;

            // На всякий случай дублируем правило:
            // если стоит первым, способность не использует
            if (context.Position == 1) return false;

            int selfIndex = context.Position - 1;
            return GetHealCandidates(context.Allies, selfIndex).Count > 0;
        }

        public void UseAbility(UnitContext context)
        {
            int selfIndex = context.Position - 1;
            var candidates = GetHealCandidates(context.Allies, selfIndex);

            if (candidates.Count == 0) return;

            var target = candidates[context.Random.Next(candidates.Count)];
            int healed = target.Heal(HealPower);
            if (healed <= 0) return;

            // Damage отрицательный, чтобы UI мог показать это как лечение
            context.EventStream.Publish(new BattleEvent
            {
                Turn = context.TurnNumber,
                Attacker = context.Self.Name,
                Target = target.Name,
                Damage = -healed,
                IsKill = false
            });
        }

        private List<IUnit> GetHealCandidates(List<IUnit> allies, int selfIndex)
        {
            int left = Math.Max(0, selfIndex - HealRange);
            int right = Math.Min(allies.Count - 1, selfIndex + HealRange);

            var list = new List<IUnit>();

            for (int i = left; i <= right; i++)
            {
                if (i == selfIndex) continue; // себя лечить нельзя

                var u = allies[i];
                if (!u.IsAlive) continue;

                // Лечим только тех, у кого есть флажок ICanBeHealed
                // => Wizard, Healer и "тяжёлые" без этого флажка лечиться не будут
                if (u is ICanBeHealed && u.HP < u.MaxHP)
                    list.Add((ICanBeHealed)u);
            }

            return list;
        }
    }
}