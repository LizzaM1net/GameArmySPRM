using System;
namespace CockroachGame
{
    public interface IArmyBuilder
    {
        string DisplayName { get; }
        int MaxPrice { get; set; }

        List<Unit> Build();
    }

    public class RandomArmyBuilder : IArmyBuilder
    {
        private static readonly Random _rng = new();

        public string DisplayName => "Create random";
        public int MaxPrice { get; set; }

        public RandomArmyBuilder(int maxPrice)
        {
            MaxPrice = maxPrice;
        }
        public List<Unit> Build()
        {
            var army = new List<Unit>();
            int remainingPrice = MaxPrice;

            // Randomly try to add units while we have budget
            while (remainingPrice > 0)
            {
                Unit unit;
                if (_rng.Next(2) == 0)
                    unit = new Warrior();
                else
                    unit = new Archer();

                if (unit.Price <= remainingPrice)
                {
                    army.Add(unit);
                    remainingPrice -= unit.Price;
                }
                else
                {
                    // No more units can fit within remaining budget
                    break;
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

        public List<Unit> Build()
        {
            return new List<Unit>(_selected);
        }

        public void Clear()
        {
            _selected.Clear();
        }
    }
}

