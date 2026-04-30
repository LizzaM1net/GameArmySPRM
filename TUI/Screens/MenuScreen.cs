using CockroachGame.TUI.Items;

namespace CockroachGame.TUI.Screens
{
    internal sealed class MenuScreen : Screen
    {
        private static readonly string[] Header =
        {
            "██████╗  █████╗ ████████╗████████╗██╗     ███████╗",
            "██╔══██╗██╔══██╗╚══██╔══╝╚══██╔══╝██║     ██╔════╝",
            "██████╔╝███████║   ██║      ██║   ██║     █████╗  ",
            "██╔══██╗██╔══██║   ██║      ██║   ██║     ██╔══╝  ",
            "██████╔╝██║  ██║   ██║      ██║   ███████╗███████╗",
            "╚═════╝ ╚═╝  ╚═╝   ╚═╝      ╚═╝   ╚══════╝╚══════╝"
        };

        private readonly TextView _title;
        private readonly TextView _hint;
        private bool _loadListVisible;

        public NamedSelector Selector { get; }
        public NamedSelector LoadSelector { get; }

        public MenuScreen(UserInterface userInterface)
            : base(userInterface)
        {
            _title = new(Header);
            _title.SetPosition((Width - _title.Width) / 2, 3);

            Selector = new(new NamedAction[]
            {
                new NewGameAction(),
                new LoadGameAction(),
                new ExitAction()
            });
            Selector.SetPosition(2, 3 + _title.Height + 2);

            LoadSelector = new();
            LoadSelector.SetPosition(2, 3 + _title.Height + 2);

            _hint = new(new[] { "↑↓ navigate   Enter confirm   Esc exit" });
            _hint.SetPosition((Width - _hint.Width) / 2, Height - 2);
        }

        public override void Draw()
        {
            _title.Draw();
            Selector.Draw();
            _hint.Draw();
        }

        public override void Blank()
        {
            _title.Blank();
            Selector.Blank();
            _hint.Blank();
        }

        public override bool ProcessAction(UIAction action)
        {
            switch (action)
            {
                case NewGameAction:
                    ui.ShowNewGameScreen();
                    ui.Select(ui.NewGame!.LeftSelector);
                    return true;

                case LoadGameAction:
                    ShowLoadList();
                    return true;

                case LoadSaveAction loadSave:
                    StepByStepBattleEngine engine = GameStateSerializer.Load(loadSave.Path);
                    ui.ShowFightScreen(engine);
                    return true;

                case EscapeAction when _loadListVisible:
                    HideLoadList();
                    return true;
            }

            return false;
        }

        private void ShowLoadList()
        {
            _loadListVisible = true;
            Selector.Blank();
            LoadSelector.Model = GameStateSerializer.GetLoadActions();
            ui.Select(LoadSelector);
        }

        private void HideLoadList()
        {
            _loadListVisible = false;
            LoadSelector.Blank();
            ui.Select(Selector);
        }
    }
}
