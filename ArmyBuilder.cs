using System;
namespace CockroachGame
{
    public interface IArmyBuilder
    {
        string DisplayName { get; }
        int MaxPrice { get; set; }

        List<IUnit> Build();
    }

    public class RandomArmyBuilder : IArmyBuilder
    {
        private static readonly Random _rng = new();

        public string DisplayName => "Create random";
        public int MaxPrice { get; set; }

        public UnitFactory Factory;

        public RandomArmyBuilder(int maxPrice)
        {
            MaxPrice = maxPrice;
        }
        public List<IUnit> Build()
        {

            var army = new List<IUnit>();
            int remainingPrice = MaxPrice;

            var types = UnitFactory.EnumerateUnits();

            // Randomly try to add units while we have budget
            while (types.Count > 0)
            {
                UnitType type = types[_rng.Next(types.Count)];

                if (type.Price <= remainingPrice)
                {
                    Unit unit = type.Create();
                    army.Add(unit);
                    remainingPrice -= unit.Price;
                }

                if (type.Price > remainingPrice)
                {
                    types.Remove(type);
                }
            }

            return army;
        }
    }

    public class ManualArmyBuilder : IArmyBuilder
    {
        private readonly List<Unit> _selected = new();

        public string DisplayName => "Create manually";
        public int MaxPrice { get; set; }
        public int CurrentPrice => _selected.Sum(u => u.Price);

        public UnitFactory Factory;

        public ManualArmyBuilder(int maxPrice)
        {
            MaxPrice = maxPrice;
        }

        public bool Add(Unit unit)
        {
            if (CurrentPrice + unit.Price <= MaxPrice)
            {
                _selected.Add(unit);
                return true;
            }

            return false;
        }

        public List<IUnit> Build()
        {
            return new List<IUnit>(_selected);
        }

        public void Clear()
        {
            _selected.Clear();
        }
    }
}

