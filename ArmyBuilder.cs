namespace CockroachGame
{
    public interface IArmyBuilder
    {
        string DisplayName { get; }
        int MaxPrice { get; set; }
        List<IUnit> Build();
    }

    public sealed class RandomArmyBuilder : IArmyBuilder
    {
        private static readonly Random Rng = new();

        public string DisplayName => "Create random";
        public int MaxPrice { get; set; }

        public RandomArmyBuilder(int maxPrice)
        {
            MaxPrice = maxPrice;
        }

        public List<IUnit> Build()
        {
            List<IUnit> army = new();
            int remainingPrice = MaxPrice;
            IReadOnlyList<UnitType> allTypes = UnitFactory.EnumerateUnits();

            while (true)
            {
                UnitType[] affordable = allTypes
                    .Where(type => type.Price <= remainingPrice)
                    .ToArray();

                if (affordable.Length == 0)
                {
                    return army;
                }

                UnitType picked = affordable[Rng.Next(affordable.Length)];
                army.Add(picked.Create());
                remainingPrice -= picked.Price;
            }
        }
    }

    public sealed class ManualArmyBuilder : IArmyBuilder
    {
        private readonly List<IUnit> _selected = new();
        private int _selectedPrice;

        public string DisplayName => "Create manually";
        public int MaxPrice { get; set; }
        public int CurrentPrice => _selectedPrice;

        public ManualArmyBuilder(int maxPrice)
        {
            MaxPrice = maxPrice;
        }

        public bool Add(IUnit unit)
        {
            if (CurrentPrice + unit.Price > MaxPrice)
            {
                return false;
            }

            _selected.Add(unit);
            _selectedPrice += unit.Price;
            return true;
        }

        public List<IUnit> Build() => _selected.ToList();

        public void Clear()
        {
            _selected.Clear();
            _selectedPrice = 0;
        }
    }
}
