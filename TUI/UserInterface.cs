using CockroachGame.TUI.Screens;

namespace CockroachGame.TUI
{
    internal sealed class UserInterface
    {
        private ISelector? _activeSelector;
        private readonly IColorTheme _colorTheme;
        private Screen? _currentScreen;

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
        public FightScreen? Fight { get; private set; }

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
            int selectedIndex = _activeSelector?.DefaultPosition ?? 0;

            while (true)
            {
                _activeSelector?.Draw(selectedIndex);
                Thread.Sleep(10);

                ConsoleKey key = Console.ReadKey(true).Key;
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
                        if (CurrentScreen is FightScreen && _activeSelector is null)
                            return new SkipToEndAction();

                        if (_activeSelector is not null)
                        {
                            _activeSelector.Draw(-1);
                            UIAction action = _activeSelector[selectedIndex];
                            _activeSelector = null;
                            return action;
                        }
                        break;

                    case ConsoleKey.Spacebar:
                        if (CurrentScreen is FightScreen)
                            return new NextAttackAction();

                        break;

                    case ConsoleKey.Escape:
                        return new EscapeAction();
                }
            }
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
            Fight = new FightScreen(this, engine, _colorTheme);
            CurrentScreen = Fight;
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
