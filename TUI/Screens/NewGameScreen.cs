using CockroachGame.TUI.Items;

namespace CockroachGame.TUI.Screens
{
    internal sealed class NewGameScreen : Screen
    {
        private const int ArmyBudget = 500;

        private readonly TextView _title;
        private readonly TextView _leftHeader;
        private readonly TextView _rightHeader;
        private readonly TextView _hint;

        private TextView _leftStatus;
        private TextView _rightStatus;

        private bool _manualMode;
        private int _activeSide;
        private ManualArmyBuilder? _activeManualBuilder;
        private NamedSelector? _manualUnitSelector;
        private TextView? _manualSelectedView;
        private TextView? _manualProgressBar;

        public NamedSelector LeftSelector { get; }
        public NamedSelector RightSelector { get; }
        public List<IUnit>? ArmyA { get; private set; }
        public List<IUnit>? ArmyB { get; private set; }

        private int HalfWidth => Width / 2;
        private int LeftPanelX => 2;
        private int RightPanelX => HalfWidth + 2;
        private int TopY => 5;
        private bool BothArmiesReady => ArmyA is not null && ArmyB is not null;

        public NewGameScreen(UserInterface userInterface)
            : base(userInterface)
        {
            _title = new TextView(new[] { "── Create armies ──" });
            _title.SetPosition((Width - _title.Width) / 2, 1);

            _leftHeader = new TextView(new[] { "Army A" });
            _leftHeader.SetPosition(LeftPanelX + 4, TopY);

            _rightHeader = new TextView(new[] { "Army B" });
            _rightHeader.SetPosition(RightPanelX + 4, TopY);

            _leftStatus = BuildStatusView("[ awaiting selection... ]");
            _rightStatus = BuildStatusView("[ awaiting selection... ]");
            _leftStatus.SetPosition(LeftPanelX + 2, TopY + 5);
            _rightStatus.SetPosition(RightPanelX + 2, TopY + 5);

            LeftSelector = new NamedSelector(CreateBuildActions());
            LeftSelector.SetPosition(LeftPanelX + 2, TopY + 2);

            RightSelector = new NamedSelector(CreateBuildActions());
            RightSelector.SetPosition(RightPanelX + 2, TopY + 2);

            _hint = new TextView(new[] { "↑↓ navigate   Enter confirm   Esc back" });
            _hint.SetPosition((Width - _hint.Width) / 2, Height - 2);

            ActivateSelector(LeftSelector);
        }

        public override void Draw()
        {
            _title.Draw();
            _hint.Draw();

            if (_manualMode)
            {
                _manualSelectedView?.Draw();
                _manualUnitSelector?.Draw();
                _manualProgressBar?.Draw();
                return;
            }

            _leftHeader.Draw();
            _rightHeader.Draw();
            _leftStatus.Draw();
            _rightStatus.Draw();
            DrawSelector(LeftSelector);
            DrawSelector(RightSelector);
        }

        public override void Blank()
        {
            _title.Blank();
            _leftHeader.Blank();
            _rightHeader.Blank();
            _leftStatus.Blank();
            _rightStatus.Blank();
            LeftSelector.Blank();
            RightSelector.Blank();
            _manualSelectedView?.Blank();
            _manualUnitSelector?.Blank();
            _manualProgressBar?.Blank();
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
                case EscapeAction:
                    ui.ShowMenuScreen();
                    return true;

                case ArmyBuildAction buildAction:
                    HandleArmyBuild(buildAction);
                    return true;

                case NewUnitAction unitAction:
                    AddManualUnit(unitAction);
                    return true;

                case DoneAction:
                    FinishManualMode();
                    return true;
            }

            return false;
        }

        private static NamedAction[] CreateBuildActions()
        {
            return new NamedAction[]
            {
                new ArmyBuildAction(new RandomArmyBuilder(ArmyBudget)),
                new ArmyBuildAction(new ManualArmyBuilder(ArmyBudget))
            };
        }

        private void HandleArmyBuild(ArmyBuildAction action)
        {
            if (action.Builder is ManualArmyBuilder manualBuilder)
            {
                StartManualMode(manualBuilder);
                return;
            }

            ConfirmArmy(_activeSide, action.Builder.Build());

            if (BothArmiesReady)
                StartFight();
            else
            {
                ActivateSelector(_activeSide == 0 ? LeftSelector : RightSelector);
                DrawSelector(LeftSelector);
                DrawSelector(RightSelector);
            }
        }

        private static NamedAction[] BuildUnitActions(int remainingBudget)
        {
            List<NamedAction> actions = UnitFactory
                .EnumerateUnits()
                .Select((unitType, index) => (NamedAction)new NewUnitAction(
                    unitType, index,
                    available: unitType.Price <= remainingBudget))
                .ToList();
            actions.Add(new DoneAction());
            return actions.ToArray();
        }

        private void StartManualMode(ManualArmyBuilder builder)
        {
            _manualMode = true;
            _activeManualBuilder = builder;
            _activeManualBuilder.Clear();

            NamedAction[] actions = BuildUnitActions(builder.MaxPrice);

            _manualUnitSelector = new NamedSelector(actions);
            _manualSelectedView = new TextView(new[] { "[ empty ]" });
            _manualProgressBar = new TextView(new[] { BuildProgressBar(0, _activeManualBuilder.MaxPrice) });

            HideActiveSidePanel();
            DrawManualWidgets();
            ActivateSelector(_manualUnitSelector);
        }

        private void FinishManualMode()
        {
            if (!_manualMode || _activeManualBuilder is null)
                return;

            _manualMode = false;
            DeactivateSelector();
            _manualSelectedView?.Blank();
            _manualUnitSelector?.Blank();
            _manualProgressBar?.Blank();
            _manualUnitSelector = null;

            ConfirmArmy(_activeSide, _activeManualBuilder.Build());

            if (BothArmiesReady)
            {
                StartFight();
                return;
            }

            DrawNormalPanels();
            ActivateSelector(_activeSide == 0 ? LeftSelector : RightSelector);
        }

        private void AddManualUnit(NewUnitAction action)
        {
            if (_activeManualBuilder is null)
                return;

            bool added = _activeManualBuilder.Add(action.UnitType.Create());
            if (!added) { Console.Write("\a"); return; }

            if (_manualUnitSelector is not null)
            {
                _manualUnitSelector.DefaultPosition = action.SelectorIndex;
                int remaining = _activeManualBuilder.MaxPrice - _activeManualBuilder.CurrentPrice;
                _manualUnitSelector.Model = BuildUnitActions(remaining);
            }

            UpdateManualWidgets();
        }

        private void ConfirmArmy(int side, List<IUnit> army)
        {
            string summary = DescribeArmy(army);

            if (side == 0)
            {
                ArmyA = army;
                ReplaceStatus(ref _leftStatus, LeftPanelX + 2, TopY + 5, summary);
                _activeSide = 1;
            }
            else
            {
                ArmyB = army;
                ReplaceStatus(ref _rightStatus, RightPanelX + 2, TopY + 5, summary);
                _activeSide = -1;
            }
        }

        private void ReplaceStatus(ref TextView statusView, int x, int y, string text)
        {
            statusView.Blank();
            statusView = BuildStatusView(text);
            statusView.SetPosition(x, y);
            statusView.Draw();
        }

        private void HideActiveSidePanel()
        {
            if (_activeSide == 0)
            {
                LeftSelector.Blank();
                _leftHeader.Blank();
                _leftStatus.Blank();
            }
            else
            {
                RightSelector.Blank();
                _rightHeader.Blank();
                _rightStatus.Blank();
            }
        }

        private void DrawNormalPanels()
        {
            _leftHeader.Draw();
            _rightHeader.Draw();
            _leftStatus.Draw();
            _rightStatus.Draw();
            DrawSelector(LeftSelector);
            DrawSelector(RightSelector);
        }

        private void UpdateManualWidgets()
        {
            if (_manualUnitSelector is null || _activeManualBuilder is null)
                return;

            _manualSelectedView?.Blank();
            _manualUnitSelector.Blank();
            _manualProgressBar?.Blank();
            DrawManualWidgets();
        }

        private void DrawManualWidgets()
        {
            if (_manualUnitSelector is null || _activeManualBuilder is null)
                return;

            int panelX = _activeSide == 0 ? LeftPanelX : RightPanelX;
            List<IUnit> selectedArmy = _activeManualBuilder.Build();

            _manualSelectedView = new TextView(BuildManualSummaryLines(selectedArmy));
            _manualSelectedView.SetPosition(panelX + 2, TopY + 2);
            _manualSelectedView.Draw();

            _manualUnitSelector.SetPosition(panelX + 2, TopY + _manualSelectedView.Height + 4);
            _manualUnitSelector.Draw();

            string progress = BuildProgressBar(_activeManualBuilder.CurrentPrice, _activeManualBuilder.MaxPrice);
            _manualProgressBar = new TextView(new[] { progress });
            _manualProgressBar.SetPosition(panelX + 2, TopY + _manualSelectedView.Height + _manualUnitSelector.Height + 6);
            _manualProgressBar.Draw();
        }

        private static string[] BuildManualSummaryLines(List<IUnit> army)
        {
            if (army.Count == 0)
                return new[] { "[ empty ]" };

            return army
                .GroupBy(unit => unit.Name)
                .Select(group => $"{group.Count()}x {group.Key}")
                .ToArray();
        }

        private static string BuildProgressBar(int current, int max)
        {
            const int blocks = 20;
            int filled = Math.Clamp((int)Math.Round((double)current / max * blocks), 0, blocks);
            return $"[{new string('█', filled)}{new string('-', blocks - filled)}] {current} / {max}";
        }

        private static TextView BuildStatusView(string text) => new(new[] { text });

        private static string DescribeArmy(List<IUnit> army)
        {
            if (army.Count == 0)
                return "✓ empty army";

            string summary = string.Join(", ", army
                .GroupBy(unit => unit.Name)
                .Select(group => $"{group.Count()}x {group.Key}"));
            return $"✓ {summary}";
        }

        private void StartFight()
        {
            BattleEngine engine = new(ArmyA!, ArmyB!);
            ui.ShowFightScreen(engine);
        }
    }
}
