using CockroachGame.TUI;
using System;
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

        private static void SaveArmy(TextWriter w, List<IUnit> army)
        {
            w.WriteLine($"{army.Count}");
            foreach (var unit in army)
            {
                w.WriteLine($"{unit.Name}:{unit.HP}");
            }
        }

        public static string Save(StepByStepBattleEngine engine)
        {
            string path = GetSavePath();

            using StreamWriter w = new(path);

            w.WriteLine($"{engine.TurnNumber}");
            SaveArmy(w, engine.ArmyA);
            SaveArmy(w, engine.ArmyB);

            return path;
        }

        private static List<IUnit> LoadArmy(TextReader r, List<UnitType> types)
        {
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

            return armyA;
        }

        public static StepByStepBattleEngine Load(string path)
        {
            List<UnitType> types = UnitFactory.EnumerateUnits();

            using StreamReader r = new(path);
            string tn = r.ReadLine();
            int turnNumber = int.Parse(tn);
            List<IUnit> armyA = LoadArmy(r, types);
            List<IUnit> armyB = LoadArmy(r, types);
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

