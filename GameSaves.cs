using CockroachGame.TUI;
using System.Globalization;

namespace CockroachGame
{
    internal static class GameStateSerializer
    {
        private static string GetSavePath()
        {
            string dir = Path.Combine(Environment.CurrentDirectory, "CockroachSaves");
            _ = Directory.CreateDirectory(dir);

            string name = DateTime.Now.ToString("MM-dd_HH-mm-ss", CultureInfo.InvariantCulture);
            return Path.Combine(dir, "save" + name + ".txt");
        }

        public static string Save(StepByStepBattleEngine engine)
        {
            string path = GetSavePath();

            using StreamWriter w = new(path);

            w.WriteLine($"{engine.TurnNumber}");
            w.WriteLine($"{engine.ArmyA.Count}");
            foreach (var unit in engine.ArmyA)
            {
                w.WriteLine($"{unit.Name}:{unit.HP}");
            }

            w.WriteLine($"{engine.ArmyB.Count}");
            foreach (var unit in engine.ArmyB)
            {
                w.WriteLine($"{unit.Name}:{unit.HP}");
            }

            return path;
        }

        public static StepByStepBattleEngine Load(string path)
        {
            List<UnitType> types = UnitFactory.EnumerateUnits();

            using StreamReader r = new(path);
            string tn = r.ReadLine();
            int turnNumber = int.Parse(tn);
            string wh = r.ReadLine();
            int size = int.Parse(wh);
            List<IUnit> armyA = new();
            for (int y = 0; y < size; y++)
            {
                string[] row = r.ReadLine()!.Split(':');
                Unit unit = types.Find(x => x.Name == row[0]).Create();
                unit.HP = int.Parse(row[1]);
                armyA.Add(unit);
            }
            string wh2 = r.ReadLine();
            int size2 = int.Parse(wh);
            List<IUnit> armyB = new();
            for (int y = 0; y < size; y++)
            {
                string[] row = r.ReadLine()!.Split(':');
                Unit unit = types.Find(x => x.Name == row[0]).Create();
                unit.HP = int.Parse(row[1]);
                armyB.Add(unit);
            }
            StepByStepBattleEngine engine = new(armyA, armyB, 0);
            engine.TurnNumber = turnNumber;
            return engine;
        }

        public static NamedAction[] GetLoadActions()
        {
            string dir = Path.Combine(Environment.CurrentDirectory, "CockroachSaves");

            return !Directory.Exists(dir)
                ? Array.Empty<NamedAction>()
                : Directory
                .EnumerateFiles(dir, "save*.txt", SearchOption.TopDirectoryOnly)
                .OrderByDescending(File.GetCreationTime)
                .Select(x => (NamedAction)new LoadSaveAction(Path.GetFileNameWithoutExtension(x)!
                                                            .Replace("save", ""),
                                                            x))
                .ToArray();
        }
    }
}

