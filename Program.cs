using CockroachGame.TUI;

namespace CockroachGame
{
    internal static class Program
    {
        private static void Main()
        {
            IColorTheme theme = new TokyoMoonTheme();
            UserInterface ui = new(theme);

            ui.ShowMenuScreen();

            while (true)
            {
                ui.RegisterKeyAction(new EscapeAction());
                ui.CurrentScreen?.RegisterKeyActions();

                UIAction action = ui.Update();

                if (ui.CurrentScreen?.ProcessAction(action) == true)
                    continue;

                if (action is ExitAction or EscapeAction)
                    return;
            }
        }
    }
}
