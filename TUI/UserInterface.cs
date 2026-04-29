using CockroachGame.TUI.Screens;

namespace CockroachGame.TUI
{
    internal class UserInterface
    {
        private ISelector? ActiveSelector;
        private readonly IColorTheme ColorTheme;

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
            ColorTheme = colorTheme;
            Console.WriteLine("Resize your window and press Enter");
            _ = Console.ReadLine();
            Console.Write(ColorTheme.WindowColor + ColorTheme.ResetColor);
            Console.Clear();
        }

        public UIAction Update()
        {
            int selectedIndex = ActiveSelector?.DefaultPosition??0;
            while (true)
            {
                ActiveSelector?.Draw(selectedIndex);
                Thread.Sleep(10);
                ConsoleKey key = Console.ReadKey(true).Key;
                switch (key)
                {
                    case ConsoleKey.UpArrow:
                        if (ActiveSelector != null && selectedIndex > 0)
                            ActiveSelector.Draw(--selectedIndex);
                        else Console.Write("\a");
                        break;
                    case ConsoleKey.DownArrow:
                        if (ActiveSelector != null && selectedIndex < ActiveSelector.Length - 1)
                            ActiveSelector.Draw(++selectedIndex);
                        else Console.Write("\a");
                        break;
                    case ConsoleKey.Enter:
                        if (CurrentScreen is FightScreen && ActiveSelector == null)
                            return new SkipToEndAction();

                        if (ActiveSelector != null)
                        {
                            ActiveSelector.Draw(-1);
                            UIAction action = ActiveSelector[selectedIndex];
                            ActiveSelector = null;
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
            Fight = new FightScreen(this, engine, ColorTheme);
            CurrentScreen = Fight;
        }

        public void Select(ISelector selector) => ActiveSelector = selector;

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
            Console.Write(new String(' ', Console.WindowWidth));
            ResetCursor();
        }
    }
}

