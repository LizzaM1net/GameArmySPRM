using CockroachGame.TUI.Screens;

namespace CockroachGame.TUI
{
    internal sealed class UserInterface
    {
        private readonly List<IKeyAction> _keyActions = new();
        private readonly Queue<UIAction> _pendingActions = new();

        public static UserInterface Instance { get; private set; } = null!;
        public static IColorTheme Theme { get; private set; } = null!;

        public PageStack Pages { get; }

        public UserInterface(IColorTheme colorTheme)
        {
            Instance = this;
            Theme = colorTheme;

            Console.WriteLine("Resize your window and press Enter");
            _ = Console.ReadLine();
            Console.Write(Theme.WindowColor + Theme.ResetColor);
            Console.Clear();

            Pages = new PageStack();
            Pages.Push(new MenuScreen());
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

        public static void Bell() => Console.Write("\a");

        public static void ClearStatus()
        {
            Console.SetCursorPosition(0, Console.WindowHeight - 1);
            Console.Write(new string(' ', Console.WindowWidth));
            ResetCursor();
        }
    }
}
