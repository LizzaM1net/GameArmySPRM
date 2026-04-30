namespace CockroachGame
{
    public enum StepType { FrontAttack, SpecialAbility }

    public readonly record struct PendingStep(int Side, int Index, StepType Type);

    public sealed class StepByStepBattleEngine
    {
        private readonly Random _random;
        private readonly Queue<PendingStep> _queue = new();

        public List<IUnit> ArmyA { get; }
        public List<IUnit> ArmyB { get; }
        public BattleEventStream EventStream { get; } = new();
        public BattleLogObserver LogObserver { get; } = new();
        public int TurnNumber { get; set; } = 1;

        public bool IsBattleOver => ArmyA.Count == 0 || ArmyB.Count == 0;
        public bool IsQueueEmpty => _queue.Count == 0;

        public StepByStepBattleEngine(List<IUnit> armyA, List<IUnit> armyB, int seed = 0)
        {
            ArmyA = armyA;
            ArmyB = armyB;
            _random = seed == 0 ? new Random() : new Random(seed);
            EventStream.Add(LogObserver);
            BuildTurnQueue();
        }

        public PendingStep? PeekNextStep() => _queue.TryPeek(out PendingStep step) ? step : null;

        public void ExecuteNextStep()
        {
            if (!_queue.TryDequeue(out PendingStep step))
                return;

            List<IUnit> army = GetArmy(step.Side);
            if (step.Index >= army.Count)
                return;

            IUnit unit = army[step.Index];
            List<IUnit> enemies = GetEnemies(step.Side);

            switch (step.Type)
            {
                case StepType.FrontAttack:
                    ExecuteFrontAttack(unit, enemies);
                    break;
                case StepType.SpecialAbility:
                    ExecuteSpecialAbility(step, unit, army, enemies);
                    break;
            }
        }

        public void FinalizeTurn()
        {
            ArmyA.RemoveAll(unit => !unit.IsAlive);
            ArmyB.RemoveAll(unit => !unit.IsAlive);
            TurnNumber++;

            if (!IsBattleOver)
                BuildTurnQueue();
        }

        public void RunToEnd()
        {
            while (!IsBattleOver)
            {
                while (!IsQueueEmpty)
                    ExecuteNextStep();

                FinalizeTurn();
            }
        }

        public void RebuildTurnQueue()
        {
            if (IsBattleOver)
            {
                _queue.Clear();
                return;
            }

            BuildTurnQueue();
        }

        private List<IUnit> GetArmy(int side) => side == 0 ? ArmyA : ArmyB;
        private List<IUnit> GetEnemies(int side) => side == 0 ? ArmyB : ArmyA;

        private UnitContext CreateContext(IUnit unit, List<IUnit> allies, List<IUnit> enemies, int index)
        {
            return new UnitContext
            {
                Self = unit,
                Allies = allies,
                Enemies = enemies,
                Position = index + 1,
                TurnNumber = TurnNumber,
                Random = _random,
                EventStream = EventStream
            };
        }

        private void BuildTurnQueue()
        {
            _queue.Clear();

            if (ArmyA.Count > 0 && ArmyB.Count > 0)
            {
                _queue.Enqueue(new PendingStep(0, 0, StepType.FrontAttack));
                _queue.Enqueue(new PendingStep(1, 0, StepType.FrontAttack));
            }

            int maxLength = Math.Max(ArmyA.Count, ArmyB.Count);
            for (int i = 1; i < maxLength; i++)
            {
                if (i < ArmyA.Count && WillUseAbility(ArmyA[i], ArmyA, ArmyB, i))
                    _queue.Enqueue(new PendingStep(0, i, StepType.SpecialAbility));

                if (i < ArmyB.Count && WillUseAbility(ArmyB[i], ArmyB, ArmyA, i))
                    _queue.Enqueue(new PendingStep(1, i, StepType.SpecialAbility));
            }
        }

        private bool WillUseAbility(IUnit unit, List<IUnit> allies, List<IUnit> enemies, int index)
        {
            return unit is ISpecialAbility ability && ability.CanUseAbility(CreateContext(unit, allies, enemies, index));
        }

        private void ExecuteFrontAttack(IUnit attacker, List<IUnit> enemies)
        {
            if (!attacker.IsAlive || enemies.Count == 0 || !enemies[0].IsAlive)
                return;

            IUnit target = enemies[0];
            int damage = attacker.KickUnit(target);

            EventStream.Publish(new BattleEvent
            {
                Turn = TurnNumber,
                Attacker = attacker.Name,
                Target = target.Name,
                Damage = damage,
                IsKill = !target.IsAlive
            });
        }

        private void ExecuteSpecialAbility(PendingStep step, IUnit unit, List<IUnit> allies, List<IUnit> enemies)
        {
            if (unit is not ISpecialAbility ability)
            {
                return;
            }

            int oldCount = allies.Count;
            ability.UseAbility(CreateContext(unit, allies, enemies, step.Index));
            int delta = allies.Count - oldCount;

            if (delta != 0)
            {
                ShiftQueuedIndexes(step.Side, step.Index, delta);
            }
        }

        private void ShiftQueuedIndexes(int side, int insertionIndex, int delta)
        {
            PendingStep[] pending = _queue.ToArray();
            _queue.Clear();

            foreach (PendingStep step in pending)
            {
                PendingStep shifted = step;
                if (step.Side == side && step.Index >= insertionIndex)
                {
                    shifted = step with { Index = step.Index + delta };
                }

                _queue.Enqueue(shifted);
            }
        }
    }
}
