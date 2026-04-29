using CockroachGame.TUI;
using CockroachGame.TUI.Screens;
using System.Text.Json;

namespace CockroachGame
{
    public class BattleEvent
    {
        public int Turn { get; set; }
        public string Attacker { get; set; }
        public string Target { get; set; }
        public int Damage { get; set; }
        public bool IsKill { get; set; }
    }

    public interface BattleEventObserver
    {
        public void OnEvent(BattleEvent e);
    }

    public class BattleEventStream
    {
        private readonly List<BattleEventObserver> _observers = new();

        public void Add(BattleEventObserver observer)
        {
            if (!_observers.Contains(observer))
                _observers.Add(observer);
        }

        public void Remove(BattleEventObserver observer)
        {
            _observers.Remove(observer);
        }

        public void Publish(BattleEvent e)
        {
            foreach (var observer in _observers)
            {
                observer.OnEvent(e);
            }
        }
    }

    public class BattleLogObserver : BattleEventObserver
    {
        public List<BattleEvent> Events { get; } = new();
        public string EndReason { get; set; }

        public void OnEvent(BattleEvent e)
        {
            Events.Add(e);
        }
    }

    public class BattleState
    {
        public int TurnNumber { get; set; }
        public List<UnitDto> ArmyA { get; set; }
        public List<UnitDto> ArmyB { get; set; }
    }

    public class UnitDto
    {
        public string Type { get; set; }
        public int HP { get; set; }
    }

    public static class BattlePersistence
    {
        public static void Save(string path,
                                //BattleEngine engine,
                                StepByStepBattleEngine engine,
                                List<Unit> armyA,
                                List<Unit> armyB)
        {
            var state = new BattleState
            {
                TurnNumber = engine.TurnNumber,
                ArmyA = armyA.Select(ToDto).ToList(),
                ArmyB = armyB.Select(ToDto).ToList()
            };

            File.WriteAllText(path,
                JsonSerializer.Serialize(state,
                new JsonSerializerOptions { WriteIndented = true }));
        }

        public static BattleState Load(string path)
        {
            return JsonSerializer.Deserialize<BattleState>(
                File.ReadAllText(path));
        }

        private static UnitDto ToDto(Unit unit)
        {
            return new UnitDto
            {
                Type = unit.GetType().Name,
                HP = unit.HP
            };
        }
    }

    class Program
    {
        static void Main(string[] args)
        {
            IColorTheme theme = new TokyoMoonTheme();
            UserInterface ui = new(theme);

            ui.ShowMenuScreen();
            ui.Select(ui.Menu!.Selector);

            while (true)
            {
                UIAction action = ui.Update();

                if (ui.CurrentScreen != null &&
                    ui.CurrentScreen.ProcessAction(action))
                {
                    continue;
                }

                switch (action)
                {
                    // ── Fallback ───────────────────────────
                    case ExitAction:
                    case EscapeAction:
                        return;
                }
            }
        }
    }
}