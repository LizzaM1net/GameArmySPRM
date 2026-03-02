using System;
namespace CockroachGame
{
    public interface IArmyBuilder
    {
        string DisplayName { get; }
        bool IsImplemented { get; }

        List<Unit> Build();
    }

    public class RandomArmyBuilder : IArmyBuilder
    {
        private static readonly Random _rng = new();

        public string DisplayName => "Create random";
        public bool IsImplemented => true;

        public List<Unit> Build()
        {
            int count = _rng.Next(2, 5);
            var army = new List<Unit>();
            for (int i = 0; i < count; i++)
                army.Add(_rng.Next(2) == 0 ? (Unit)new Warrior() : new Archer());
            return army;
        }
    }

    public class ManualArmyBuilder : IArmyBuilder
    {
        private readonly List<Unit> _selected = new();

        public string DisplayName => "Create manually";
        public bool IsImplemented => true;

        public void Add(Unit unit)
        {
            _selected.Add(unit);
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

