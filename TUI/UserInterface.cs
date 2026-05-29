using CockroachGame.TUI.Screens;

namespace CockroachGame.TUI
{
    internal sealed class UserInterface
    {
        private readonly IColorTheme _colorTheme;
        private Screen? _currentScreen;
        private readonly List<IKeyAction> _keyActions = new();
        private readonly Queue<UIAction> _pendingActions = new();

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
                if (_pendingActions.TryDequeue(out UIAction? pending))
                    return pending;

                while (true)
                {
                    Thread.Sleep(10);

                    ConsoleKey key = Console.ReadKey(true).Key;

                    foreach (IKeyAction action in _keyActions)
                    {
                        if (action.Key == key)
                            return action;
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

        public void EnqueueAction(UIAction action)
        {
            _pendingActions.Enqueue(action);
        }

        public void ShowMenuScreen()
        {
            Menu ??= new MenuScreen(this);
            Menu.ResetToMainSelector();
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
