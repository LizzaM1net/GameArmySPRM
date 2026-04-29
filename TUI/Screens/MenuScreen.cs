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

        public MenuScreen(UserInterface newUi)
            : base(newUi)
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

        public override bool ProcessAction(UIAction action)
        {
            switch (action) {
                case NewGameAction:
                    ui.ShowNewGameScreen();
                    ui.Select(ui.NewGame!.LeftSelector);
                    return true;

                case LoadGameAction when ui.CurrentScreen == ui.Menu:
                    loadGameVisible = true;
                    Selector.Blank();
                    LoadSelector.Model = GameStateSerializer.GetLoadActions();
                    ui.Select(LoadSelector);
                    return true;

                case LoadSaveAction a:
                    StepByStepBattleEngine engine = GameStateSerializer.Load(a.Path);
                    ui.ShowFightScreen(engine);
                    return true;

                case EscapeAction when loadGameVisible:
                    loadGameVisible = false;
                    LoadSelector.Blank();
                    ui.Select(Selector);
                    return true;
            }

            return false;
        }
    }
}

