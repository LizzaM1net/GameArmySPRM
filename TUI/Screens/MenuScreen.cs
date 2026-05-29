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

        public void ResetToMainSelector()
        {
            if (_loadListVisible)
            {
                LoadSelector.Blank();
                _loadListVisible = false;
            }

            ActivateSelector(Selector);
        }

        public override void Draw()
        {
            _title.Draw();
            _activeSelector?.Draw();
            _hint.Draw();
        }

        public override void Blank()
        {
            _title.Blank();
            Selector.Blank();
            _hint.Blank();
        }

        public override void RegisterKeyActions()
        {
            _activeSelector?.RegisterKeyActions(ui);
        }

        public override bool ProcessAction(UIAction action)
        {
            if (_activeSelector?.ProcessAction(action) == true)
                return true;

            switch (action)
            {
                case NewGameAction:
                    ui.ShowNewGameScreen();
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
            ActivateSelector(LoadSelector);
            LoadSelector.Draw();
        }

        private void HideLoadList()
        {
            _loadListVisible = false;
            LoadSelector.Blank();
            ActivateSelector(Selector);
            Selector.Draw();
        }
    }
}
