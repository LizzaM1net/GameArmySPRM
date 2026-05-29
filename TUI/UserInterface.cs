using CockroachGame.TUI.Screens;

namespace CockroachGame.TUI
{
    internal sealed class UserInterface
    {
        private ISelector? _activeSelector;
        private readonly IColorTheme _colorTheme;
        private Screen? _currentScreen;
        private readonly List<IKeyAction> _keyActions = new();

        public Screen? CurrentScreen
        {
            get => _currentScreen;
            set
            {
                _currentScreen?.Blank();
                _currentScreen = value;
                _currentScreen?.Draw();
            }
        }

        public MenuScreen? Menu { get; private set; }
        public NewGameScreen? NewGame { get; private set; }

        public UserInterface(IColorTheme colorTheme)
        {
            _colorTheme = colorTheme;
            Console.WriteLine("Resize your window and press Enter");
            _ = Console.ReadLine();
            Console.Write(_colorTheme.WindowColor + _colorTheme.ResetColor);
            Console.Clear();
        }

        public UIAction Update()
        {
            try
            {
                int selectedIndex = _activeSelector?.DefaultPosition ?? 0;

                while (true)
                {
                    _activeSelector?.Draw(selectedIndex);
                    Thread.Sleep(10);

                    ConsoleKey key = Console.ReadKey(true).Key;

                    foreach (IKeyAction action in _keyActions)
                    {
                        if (action.Key == key)
                            return action;
                    }

                    switch (key)
                    {
                        case ConsoleKey.UpArrow:
                            if (_activeSelector is not null && selectedIndex > 0)
                                _activeSelector.Draw(--selectedIndex);
                            else
                                Console.Write("\a");
                            break;

                        case ConsoleKey.DownArrow:
                            if (_activeSelector is not null && selectedIndex < _activeSelector.Length - 1)
                                _activeSelector.Draw(++selectedIndex);
                            else
                                Console.Write("\a");
                            break;

                        case ConsoleKey.Enter:
                            if (_activeSelector is not null)
                            {
                                _activeSelector.Draw(-1);
                                UIAction action = _activeSelector[selectedIndex];
                                _activeSelector = null;
                                return action;
                            }
                            break;

                    }
                }
            }
            finally
            {
                _keyActions.Clear();
            }
        }

        public void RegisterKeyAction(IKeyAction action)
        {
            _keyActions.Add(action);
        }

        public void ShowMenuScreen()
        {
            Menu ??= new MenuScreen(this);
            CurrentScreen = Menu;
        }

        public void ShowNewGameScreen()
        {
            NewGame = new NewGameScreen(this);
            CurrentScreen = NewGame;
        }

        public void ShowFightScreen(StepByStepBattleEngine engine)
        {
            CurrentScreen = new FightScreen(this, engine, _colorTheme);
        }

        public void Select(ISelector selector) => _activeSelector = selector;

        public static void ResetCursor()
        {
            Console.SetCursorPosition(Console.WindowWidth - 1, Console.WindowHeight - 2);
        }

        public static void PrintStatus(string status)
        {
            Console.SetCursorPosition(0, Console.WindowHeight - 1);
            Console.Write(status);
            ResetCursor();
        }

        public static void ClearStatus()
        {
            Console.SetCursorPosition(0, Console.WindowHeight - 1);
            Console.Write(new string(' ', Console.WindowWidth));
            ResetCursor();
        }
    }
}
