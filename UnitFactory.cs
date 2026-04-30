using System.Reflection;

namespace CockroachGame
{
    public readonly record struct UnitType(Type Type, string Name, int Price)
    {
        public Unit Create() => (Unit)Activator.CreateInstance(Type)!;
    }

    public static class UnitFactory
    {
        private static readonly Lazy<IReadOnlyList<UnitType>> CachedTypes = new(DiscoverUnitTypes);
        private static readonly Lazy<IReadOnlyDictionary<string, UnitType>> CachedTypesByName =
            new(() => CachedTypes.Value.ToDictionary(unit => unit.Name, StringComparer.Ordinal));

        public static IReadOnlyList<UnitType> EnumerateUnits() => CachedTypes.Value;

        public static UnitType? TryGetByName(string name)
        {
            if (CachedTypesByName.Value.TryGetValue(name, out UnitType found))
            {
                return found;
            }

            return null;
        }

        private static IReadOnlyList<UnitType> DiscoverUnitTypes()
        {
            Type unitBaseType = typeof(Unit);
            List<UnitType> result = AppDomain.CurrentDomain
                .GetAssemblies()
                .SelectMany(assembly => assembly.GetTypes())
                .Where(type => !type.IsAbstract && unitBaseType.IsAssignableFrom(type))
                .Select(type => new
                {
                    Type = type,
                    Info = type.GetCustomAttribute<UnitInfoAttribute>()
                })
                .Where(entry => entry.Info is not null)
                .Select(entry => new UnitType(entry.Type, entry.Info!.Name, entry.Info.Price))
                .OrderBy(unit => unit.Price)
                .ThenBy(unit => unit.Name, StringComparer.Ordinal)
                .ToList();

            return result;
        }
    }
}
