using CockroachGame.TUI;

namespace CockroachGame
{
    internal static class Program
    {
        private static void Main()
        {
            IColorTheme theme = new TokyoMoonTheme();
            UserInterface ui = new(theme);

            while (true)
            {
                ui.RegisterKeyAction(new EscapeAction());
                ui.Pages.RegisterKeyActions();

                UIAction action = ui.Update();

                if (ui.Pages.ProcessAction(action))
                    continue;

                if (action is ExitAction or EscapeAction)
                    return;

                UserInterface.Bell();
            }
        }
    }
}
