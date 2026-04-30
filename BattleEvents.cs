namespace CockroachGame
{
    public sealed class BattleEvent
    {
        public int Turn { get; init; }
        public required string Attacker { get; init; }
        public required string Target { get; init; }
        public int Damage { get; init; }
        public bool IsKill { get; init; }
    }

    public interface IBattleEventObserver
    {
        void OnEvent(BattleEvent battleEvent);
    }

    public sealed class BattleEventStream
    {
        private readonly HashSet<IBattleEventObserver> _observers = new();

        public void Add(IBattleEventObserver observer) => _observers.Add(observer);

        public void Remove(IBattleEventObserver observer) => _observers.Remove(observer);

        public void Publish(BattleEvent battleEvent)
        {
            foreach (IBattleEventObserver observer in _observers)
            {
                observer.OnEvent(battleEvent);
            }
        }
    }

    public sealed class BattleLogObserver : IBattleEventObserver
    {
        public List<BattleEvent> Events { get; } = new();

        public void OnEvent(BattleEvent battleEvent)
        {
            Events.Add(battleEvent);
        }
    }
}
