using CockroachGame.TUI.Items;

namespace CockroachGame.TUI.Screens
{
    internal class MenuScreen : Screen
    {
        private readonly TextView TextView;
        public readonly NamedSelector Selector;
        public readonly NamedSelector LoadSelector;
        private readonly TextView _hint;

        public bool loadGameVisible = false;

        private static readonly string[] Header =
        {
            "██████╗  █████╗ ████████╗████████╗██╗     ███████╗",
            "██╔══██╗██╔══██╗╚══██╔══╝╚══██╔══╝██║     ██╔════╝",
            "██████╔╝███████║   ██║      ██║   ██║     █████╗  ",
            "██╔══██╗██╔══██║   ██║      ██║   ██║     ██╔══╝  ",
            "██████╔╝██║  ██║   ██║      ██║   ███████╗███████╗",
            "╚═════╝ ╚═╝  ╚═╝   ╚═╝      ╚═╝   ╚══════╝╚══════╝"
        };

        public MenuScreen()
        {
            TextView = new(Header);
            int xOffset = (Width - TextView.Width) / 2;
            TextView.SetPosition(xOffset, 3);

            NamedAction[] entries =
            {
                new NewGameAction(),
                new LoadGameAction(),
                new ExitAction()
            };

            Selector = new(entries);
            Selector.SetPosition(2, 3 + TextView.Height + 2);

            LoadSelector = new();
            LoadSelector.SetPosition(2, 3 + TextView.Height + 2);

            _hint = new(new[] { "↑↓ navigate   Enter confirm   Esc exit" });
            _hint.SetPosition((Width - _hint.Width) / 2, Height - 2);
        }

        public override void Blank()
        {
            TextView.Blank();
            Selector.Blank();
            _hint.Blank();
        }

        public override void Draw()
        {
            TextView.Draw();
            Selector.Draw();
            _hint.Draw();
        }
    }
}

