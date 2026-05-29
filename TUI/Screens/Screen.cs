using CockroachGame.TUI.Items;

namespace CockroachGame.TUI.Screens
{
    internal abstract class Screen
    {
        protected int Width { get; } = Console.WindowWidth;
        protected int Height { get; } = Console.WindowHeight;
        protected NamedSelector? _activeSelector;

        public abstract void Blank();
        public abstract void Draw();
        public abstract bool ProcessAction(UIAction action);
        public abstract void RegisterKeyActions();
        public virtual void OnActivate() { }

        protected void DrawSelector(NamedSelector selector)
        {
            selector.Draw(selector == _activeSelector ? selector.DefaultPosition : -1);
        }

        protected void ActivateSelector(NamedSelector selector)
        {
            _activeSelector = selector;
            selector.Attach(UserInterface.Instance.EnqueueAction);
        }

        protected void DeactivateSelector()
        {
            _activeSelector = null;
        }
    }
}
