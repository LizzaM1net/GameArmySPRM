using System;
namespace CockroachGame
{
    public interface ISpecialAbility
    {
        bool CanUseAbility(UnitContext context);
        void UseAbility(UnitContext context);
    }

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
        public int HP { get; protected set; }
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


    public class Warrior : Unit
    {
        public override string Name => "Warrior";
        public override int MaxHP => 120;
        public override int Attack => 25;
        public override int Defence => 10;
    }

    public class Archer : Unit, ISpecialAbility
    {
        public override string Name => "Archer";
        public override int MaxHP => 80;
        public override int Attack => 30;
        public override int Defence => 5;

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
            int damage = context.Self.KickUnit(target);

            context.Log.AddEvent(new BattleEvent
            {
                Turn = context.TurnNumber,
                Attacker = context.Self.Name,
                Target = target.Name,
                Damage = damage,
                IsKill = !target.IsAlive,
            });
        }
    }
}

