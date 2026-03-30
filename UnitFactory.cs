using System;
using System.Reflection;

namespace CockroachGame
{
    public struct UnitType
    {
        public Type Type;
        public string Name;
        public int Price;

        public Unit Create()
        {
            return (Unit)Activator.CreateInstance(Type);
        }
    }

    public class UnitFactory
	{
        public static List<UnitType> EnumerateUnits()
        {
            var unitBaseType = typeof(Unit);

            var types = AppDomain.CurrentDomain
                .GetAssemblies()
                .SelectMany(a => a.GetTypes())
                .Where(t =>
                    !t.IsAbstract &&
                    unitBaseType.IsAssignableFrom(t));

            var result = new List<UnitType>();

            foreach (var type in types)
            {
                var attr = type.GetCustomAttribute<UnitInfoAttribute>();

                if (attr != null)
                {
                    result.Add(new UnitType
                    {
                        Type = type,
                        Name = attr!.Name,
                        Price = attr.Price
                    });
                }
            }

            return result;
        }

    }
}

