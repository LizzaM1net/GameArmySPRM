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
        private TextView? _hint;
        private bool _loadListVisible;

        public NamedSelector Selector { get; }
        public NamedSelector LoadSelector { get; }

        public MenuScreen(UserInterface userInterface)
            : base(userInterface)
        {
            _title = new(Header);
            _title.SetPosition((Width - _title.Width) / 2, 3);

            Selector = new(BuildMainMenuActions());
            Selector.SetPosition(2, 3 + _title.Height + 2);

            LoadSelector = new();
            LoadSelector.SetPosition(2, 3 + _title.Height + 2);
        }

        public override void OnActivate()
        {
            ResetToMainSelector();
        }

        public void ResetToMainSelector()
        {
            if (_loadListVisible)
            {
                LoadSelector.Blank();
                _loadListVisible = false;
            }

            Selector.Model = BuildMainMenuActions();
            ActivateSelector(Selector);
        }

        public override void Draw()
        {
            _title.Draw();
            _activeSelector?.Draw();
            RefreshHint();
        }

        public override void Blank()
        {
            _title.Blank();
            Selector.Blank();
            _hint?.Blank();
        }

        public override void RegisterKeyActions()
        {
            _activeSelector?.RegisterKeyActions(ui);

            if (_loadListVisible)
                ui.RegisterKeyAction(new BackspaceAction());
        }

        public override bool ProcessAction(UIAction action)
        {
            if (_activeSelector?.ProcessAction(action) == true)
                return true;

            switch (action)
            {
                case NewGameAction:
                    ui.Pages.Push(new NewGameScreen(ui));
                    return true;

                case LoadGameAction:
                    ShowLoadList();
                    return true;

                case LoadSaveAction loadSave:
                    BattleEngine engine = GameStateSerializer.Load(loadSave.Path);
                    ui.Pages.Push(new FightScreen(ui, engine, ui.Theme));
                    return true;

                case BackspaceAction when _loadListVisible:
                    DeleteSelectedSave();
                    return true;

                case EscapeAction when _loadListVisible:
                    HideLoadList();
                    return true;
            }

            return false;
        }

        private void RefreshHint()
        {
            _hint?.Blank();

            string text = _loadListVisible
                ? "↑↓ navigate   Enter load   Backspace delete   Esc back"
                : "↑↓ navigate   Enter confirm   Esc exit";

            _hint = new TextView(new[] { text });
            _hint.SetPosition((Width - _hint.Width) / 2, Height - 2);
            _hint.Draw();
        }

        private static NamedAction[] BuildMainMenuActions() => new NamedAction[]
        {
            new NewGameAction(),
            new LoadGameAction(GameStateSerializer.HasSaves()),
            new ExitAction()
        };

        private void ShowLoadList()
        {
            _loadListVisible = true;
            Selector.Blank();
            LoadSelector.Model = GameStateSerializer.GetLoadActions();
            ActivateSelector(LoadSelector);
            LoadSelector.Draw();
            RefreshHint();
        }

        private void HideLoadList()
        {
            _loadListVisible = false;
            LoadSelector.Blank();
            Selector.Model = BuildMainMenuActions();
            ActivateSelector(Selector);
            Selector.Draw();
            RefreshHint();
        }

        private void DeleteSelectedSave()
        {
            if (LoadSelector.Length == 0)
                return;

            if (LoadSelector[LoadSelector.DefaultPosition] is not LoadSaveAction save)
                return;

            File.Delete(save.Path);

            LoadSelector.Blank();
            LoadSelector.Model = GameStateSerializer.GetLoadActions();

            if (LoadSelector.Length == 0)
                HideLoadList();
            else
                LoadSelector.Draw();
        }
    }
}
