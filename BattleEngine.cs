using System;
using static System.Net.Mime.MediaTypeNames;

namespace CockroachGame
{
    public enum StepType { FrontAttack, SpecialAbility }

    public class PendingStep
    {
        public int Side;    // 0 = Army A, 1 = Army B
        public int Index;   // index into the army list
        public StepType Type;
    }

    public class StepByStepBattleEngine
    {
        public readonly List<Unit> ArmyA;
        public readonly List<Unit> ArmyB;

        private readonly Random _random;
        private readonly Queue<PendingStep> _queue = new();

        public readonly BattleLog Log = new();
        public int TurnNumber { get; set; } = 1;

        // True once both armies have been cleaned up and one is empty
        public bool IsBattleOver => ArmyA.Count == 0 || ArmyB.Count == 0;

        // Queue drained — caller should call FinalizeTurn() on next Space press
        public bool IsQueueEmpty => _queue.Count == 0;

        public PendingStep? PeekNextStep() =>
            _queue.TryPeek(out var step) ? step : null;

        // ── Construction ───────────────────────────────────────────────────────

        public StepByStepBattleEngine(List<Unit> armyA, List<Unit> armyB, int seed = 0)
        {
            ArmyA = armyA;
            ArmyB = armyB;
            _random = seed == 0 ? new Random() : new Random(seed);
            BuildTurnQueue();
        }

        // ── Queue building ─────────────────────────────────────────────────────

        private List<Unit> GetArmy(int side) => side == 0 ? ArmyA : ArmyB;
        private List<Unit> GetEnemies(int side) => side == 0 ? ArmyB : ArmyA;

        private UnitContext MakeContext(Unit unit, List<Unit> allies, List<Unit> enemies, int index) =>
            new()
            {
                Self = unit,
                Allies = allies,
                Enemies = enemies,
                Position = index + 1,
                TurnNumber = TurnNumber,
                Random = _random,
                Log = Log
            };

        private bool WillUseAbility(Unit unit, List<Unit> allies, List<Unit> enemies, int index)
        {
            if (unit is not ISpecialAbility ability) return false;
            return ability.CanUseAbility(MakeContext(unit, allies, enemies, index));
        }

        private void BuildTurnQueue()
        {
            _queue.Clear();

            if (ArmyA.Count > 0 && ArmyB.Count > 0)
            {
                _queue.Enqueue(new PendingStep { Side = 0, Index = 0, Type = StepType.FrontAttack });
                _queue.Enqueue(new PendingStep { Side = 1, Index = 0, Type = StepType.FrontAttack });
            }

            int maxLen = Math.Max(ArmyA.Count, ArmyB.Count);
            for (int i = 1; i < maxLen; i++)
            {
                if (i < ArmyA.Count && WillUseAbility(ArmyA[i], ArmyA, ArmyB, i))
                    _queue.Enqueue(new PendingStep { Side = 0, Index = i, Type = StepType.SpecialAbility });

                if (i < ArmyB.Count && WillUseAbility(ArmyB[i], ArmyB, ArmyA, i))
                    _queue.Enqueue(new PendingStep { Side = 1, Index = i, Type = StepType.SpecialAbility });
            }
        }

        public BattleEvent? ExecuteNextStep()
        {
            if (!_queue.TryDequeue(out var step)) return null;

            var army = GetArmy(step.Side);
            var enemies = GetEnemies(step.Side);

            if (step.Index >= army.Count) return null;
            var unit = army[step.Index];

            if (step.Type == StepType.FrontAttack)
            {
                if (enemies.Count == 0 || !unit.IsAlive || !enemies[0].IsAlive) return null;

                int dmg = unit.KickUnit(enemies[0]);

                var evt = new BattleEvent
                {
                    Turn = TurnNumber,
                    Attacker = unit.Name,
                    Target = enemies[0].Name,
                    Damage = dmg,
                    IsKill = !enemies[0].IsAlive
                };
                Log.AddEvent(evt);
                return evt;
            }
            else // SpecialAbility
            {
                if (unit is ISpecialAbility ability)
                {
                    int prevEvents = Log.Events.Count;
                    int oldArmyCount = army.Count;

                    ability.UseAbility(MakeContext(unit, army, enemies, step.Index));

                    int delta = army.Count - oldArmyCount;
                    if (delta != 0)
                    {
                        // Wizard вставляет клона ПЕРЕД собой => insertionIndex = step.Index
                        int insertionIndex = step.Index;

                        var rest = _queue.ToArray();
                        _queue.Clear();

                        foreach (var s in rest)
                        {
                            if (s.Side == step.Side && s.Index >= insertionIndex)
                                s.Index += delta;

                            _queue.Enqueue(s);
                        }
                    }

                    return Log.Events.Count > prevEvents ? Log.Events.Last() : null;
                }
            }

            return null;
        }

        public void FinalizeTurn()
        {
            ArmyA.RemoveAll(u => !u.IsAlive);
            ArmyB.RemoveAll(u => !u.IsAlive);
            TurnNumber++;

            if (!IsBattleOver)
                BuildTurnQueue();
        }

        /// <summary>Run the entire battle to completion instantly.</summary>
        public void RunToEnd()
        {
            while (!IsBattleOver)
            {
                while (!IsQueueEmpty)
                    ExecuteNextStep();
                FinalizeTurn();
            }
        }
    }
}

