using CockroachGame.TUI;
using System.Globalization;

namespace CockroachGame
{
    internal static class GameStateSerializer
    {
        private const string SaveFolderName = "CockroachSaves";
        private const string SaveFilePattern = "save*.txt";

        public static string Save(BattleEngine engine)
        {
            string path = GetSavePath();

            using StreamWriter writer = new(path);
            writer.WriteLine(engine.TurnNumber.ToString(CultureInfo.InvariantCulture));
            SaveArmy(writer, engine.ArmyA);
            SaveArmy(writer, engine.ArmyB);

            return path;
        }

        public static BattleEngine Load(string path)
        {
            using StreamReader reader = new(path);

            int turnNumber = ReadInt(reader, "turn number");
            List<IUnit> armyA = LoadArmy(reader);
            List<IUnit> armyB = LoadArmy(reader);

            return new BattleEngine(armyA, armyB, turnNumber);
        }

        public static bool HasSaves()
        {
            string directory = GetSaveDirectory();
            return Directory.Exists(directory)
                && Directory.EnumerateFiles(directory, SaveFilePattern, SearchOption.TopDirectoryOnly).Any();
        }

        public static NamedAction[] GetLoadActions()
        {
            string directory = GetSaveDirectory();
            if (!Directory.Exists(directory))
            {
                return Array.Empty<NamedAction>();
            }

            return Directory
                .EnumerateFiles(directory, SaveFilePattern, SearchOption.TopDirectoryOnly)
                .OrderByDescending(File.GetCreationTimeUtc)
                .Select(path =>
                    (NamedAction)new LoadSaveAction(
                        Path.GetFileNameWithoutExtension(path).Replace("save", "", StringComparison.Ordinal),
                        path))
                .ToArray();
        }

        private static string GetSavePath()
        {
            string directory = GetSaveDirectory();
            Directory.CreateDirectory(directory);
            string name = DateTime.Now.ToString("MM-dd_HH-mm-ss", CultureInfo.InvariantCulture);
            return Path.Combine(directory, $"save{name}.txt");
        }

        private static string GetSaveDirectory() => Path.Combine(Environment.CurrentDirectory, SaveFolderName);

        private static void SaveArmy(TextWriter writer, List<IUnit> army)
        {
            writer.WriteLine(army.Count.ToString(CultureInfo.InvariantCulture));

            foreach (IUnit unit in army)
            {
                writer.WriteLine($"{unit.Name}:{unit.HP.ToString(CultureInfo.InvariantCulture)}");
            }
        }

        private static List<IUnit> LoadArmy(TextReader reader)
        {
            int size = ReadInt(reader, "army size");
            List<IUnit> army = new(size);

            for (int i = 0; i < size; i++)
            {
                string line = ReadRequiredLine(reader, "army row");
                string[] parts = line.Split(':', 2);
                if (parts.Length != 2)
                    throw new InvalidDataException($"Invalid unit row: '{line}'.");

                string unitName = parts[0];
                UnitType type = UnitFactory.TryGetByName(unitName)
                    ?? throw new InvalidDataException($"Unknown unit type '{unitName}'.");

                Unit unit = type.Create();
                unit.HP = ParseInt(parts[1], "unit hp");
                army.Add(unit);
            }

            return army;
        }

        private static int ReadInt(TextReader reader, string fieldName)
        {
            string line = ReadRequiredLine(reader, fieldName);
            return ParseInt(line, fieldName);
        }

        private static int ParseInt(string value, string fieldName)
        {
            if (!int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsed))
            {
                throw new InvalidDataException($"Invalid integer value for {fieldName}: '{value}'.");
            }

            return parsed;
        }

        private static string ReadRequiredLine(TextReader reader, string fieldName)
        {
            return reader.ReadLine() ?? throw new InvalidDataException($"Unexpected end of file while reading {fieldName}.");
        }
    }
}
