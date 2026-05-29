using CockroachGame.TUI.Screens;

namespace CockroachGame.TUI
{
    internal sealed class PageStack
    {
        private readonly List<Screen> _screens = new();

        public Screen? Active => _screens.Count > 0 ? _screens[^1] : null;

        public void Push(Screen screen)
        {
            Active?.Blank();
            _screens.Add(screen);
            Activate(screen);
        }

        public void Pop()
        {
            if (_screens.Count <= 1) return;

            Active?.Blank();
            _screens.RemoveAt(_screens.Count - 1);
            Activate(Active!);
        }

        public void Replace(Screen screen)
        {
            Active?.Blank();
            if (_screens.Count > 0)
                _screens[^1] = screen;
            else
                _screens.Add(screen);
            Activate(screen);
        }

        public void PopToRoot()
        {
            if (_screens.Count > 1)
            {
                Active?.Blank();
                _screens.RemoveRange(1, _screens.Count - 1);
            }

            if (Active is not null)
                Activate(Active);
        }

        public bool ProcessAction(UIAction action)
        {
            if (Active?.ProcessAction(action) == true)
                return true;

            if (action is EscapeAction && _screens.Count > 1)
            {
                Pop();
                return true;
            }

            return false;
        }
        public void RegisterKeyActions() => Active?.RegisterKeyActions();

        private static void Activate(Screen screen)
        {
            screen.OnActivate();
            screen.Draw();
        }
    }
}
