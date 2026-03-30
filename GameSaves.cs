using System;
using CockroachGame.TUI;
using System.Drawing;
using System.Globalization;
using System.Numerics;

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
                if (unit is Warrior)
                {
                    w.WriteLine($"Warrior:{unit.HP}");
                }
                else if (unit is Archer)
                {
                    w.WriteLine($"Archer:{unit.HP}");
                }
            }

            w.WriteLine($"{engine.ArmyB.Count}");
            foreach (var unit in engine.ArmyB)
            {
                if (unit is Warrior)
                {
                    w.WriteLine($"Warrior:{unit.HP}");
                }
                else if (unit is Archer)
                {
                    w.WriteLine($"Archer:{unit.HP}");
                }
            }

            return path;
        }

        public static StepByStepBattleEngine Load(string path)
        {
            using StreamReader r = new(path);
            string tn = r.ReadLine();
            int turnNumber = int.Parse(tn);
            string wh = r.ReadLine();
            int size = int.Parse(wh);
            List<IUnit> armyA = new();
            for (int y = 0; y < size; y++)
            {
                string[] row = r.ReadLine()!.Split(':');
                int hp = int.Parse(row[1]);
                if (row[0] == "Warrior")
                {
                    Warrior warrior = new();
                    warrior.HP = hp;
                    armyA.Add(warrior);
                } else if (row[0] == "Archer")
                {
                    Archer archer = new();
                    archer.HP = hp;
                    armyA.Add(archer);
                }
            }
            string wh2 = r.ReadLine();
            int size2 = int.Parse(wh);
            List<IUnit> armyB = new();
            for (int y = 0; y < size; y++)
            {
                string[] row = r.ReadLine()!.Split(':');
                int hp = int.Parse(row[1]);
                if (row[0] == "Warrior")
                {
                    Warrior warrior = new();
                    warrior.HP = hp;
                    armyB.Add(warrior);
                }
                else if (row[0] == "Archer")
                {
                    Archer archer = new();
                    archer.HP = hp;
                    armyB.Add(archer);
                }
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

