using CockroachGame.TUI.Items;

namespace CockroachGame.TUI.Screens
{
    internal class NewGameScreen : Screen
    {
        private static readonly IArmyBuilder[] Builders =
        {
            new RandomArmyBuilder(500),
            new ManualArmyBuilder(500),
        };

        // Public selectors so UserInterface.Select() can activate them
        public readonly NamedSelector LeftSelector;
        public readonly NamedSelector RightSelector;

        public int ActiveSide { get; private set; } = 0;   // 0 = A, 1 = B
        public ISelector ActiveSelector => _manualMode ? _manualUnitSelector : ActiveSide == 0 ? LeftSelector : RightSelector;

        public List<IUnit>? ArmyA { get; private set; }
        public List<IUnit>? ArmyB { get; private set; }
        public bool BothArmiesReady => ArmyA != null && ArmyB != null;

        // Layout helpers
        private int HalfWidth => Width / 2;
        private int PanelLeft => 2;
        private int PanelRight => HalfWidth + 2;
        private int TopY => 5;

        // Visual elements
        private readonly TextView _title;
        private readonly TextView _leftHeader;
        private readonly TextView _rightHeader;
        private TextView _leftStatus;
        private TextView _rightStatus;
        private readonly TextView _hint;

        // Manual selector
        private bool _manualMode = false;
        private ManualArmyBuilder? _activeManualBuilder;
        private NamedSelector? _manualUnitSelector;
        private TextView? _manualSelectedView;
        private TextView? _manualProgressBar;

        public NewGameScreen(UserInterface newUi)
            : base(newUi)
        {
            _title = new(new[] { $"── Create armies ──" });
            _title.SetPosition((Width - _title.Width) / 2, 1);

            _leftHeader = new(new[]
            {
                "Army A",
            });
            _leftHeader.SetPosition(PanelLeft + 4, TopY);

            _rightHeader = new(new[]
            {
                "Army B",
            });
            _rightHeader.SetPosition(PanelRight + 4, TopY);

            _leftStatus = BuildStatusView("[ awaiting selection... ]");
            _rightStatus = BuildStatusView("[ awaiting selection... ]");
            _leftStatus.SetPosition(PanelLeft + 2, TopY + 5);
            _rightStatus.SetPosition(PanelRight + 2, TopY + 5);

            var entries = Builders.Select(b => (NamedAction)new ArmyBuildAction(b)).ToArray();
            LeftSelector = new NamedSelector(entries);
            RightSelector = new NamedSelector(entries);
            LeftSelector.SetPosition(PanelLeft + 2, TopY + 2);
            RightSelector.SetPosition(PanelRight + 2, TopY + 2);

            _hint = new(new[] { "↑↓ navigate   Enter confirm   Esc back" });
            _hint.SetPosition((Width - _hint.Width) / 2, Height - 2);
        }

        // Call after an army is confirmed; updates status text and moves focus
        public void ConfirmArmy(int side, List<IUnit> army)
        {
            string summary = DescribeArmy(army);

            if (side == 0)
            {
                ArmyA = army;
                _leftStatus.Blank();
                _leftStatus = BuildStatusView(summary);
                _leftStatus.SetPosition(PanelLeft + 2, TopY + 5);
                _leftStatus.Draw();
                ActiveSide = 1;
            }
            else
            {
                ArmyB = army;
                _rightStatus.Blank();
                _rightStatus = BuildStatusView(summary);
                _rightStatus.SetPosition(PanelRight + 2, TopY + 5);
                _rightStatus.Draw();
                ActiveSide = -1;
            }
        }

        public void StartManualMode(ManualArmyBuilder builder)
        {
            _manualMode = true;
            _activeManualBuilder = builder;
            builder.Clear();

            List<UnitType> types = UnitFactory.EnumerateUnits();
            List<NamedAction> unitEntries = types.Select(x => (NamedAction)new NewUnitAction(x)).ToList();
            unitEntries.Add(new DoneAction());

            _manualUnitSelector = new NamedSelector(unitEntries.ToArray());

            // Position inside active half
            int baseX = ActiveSide == 0 ? PanelLeft : PanelRight;

            _manualSelectedView = new TextView(new[] { "[ empty ]" });

            if (ActiveSide == 0)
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

            _manualSelectedView.SetPosition(baseX + 2, TopY + 2);
            _manualUnitSelector.SetPosition(baseX + 2, TopY + _manualSelectedView.Height + 4);

            _manualProgressBar = new TextView(new[] { BuildProgressBar(_activeManualBuilder.CurrentPrice, _activeManualBuilder.MaxPrice) });
            _manualProgressBar.SetPosition(baseX + 2, TopY + _manualSelectedView.Height + _manualUnitSelector.Height + 6);
            _manualProgressBar.Draw();

            _manualSelectedView?.Draw();
            _manualUnitSelector?.Draw();
            _manualProgressBar?.Draw();
        }

        public void AddUnit(Unit unit)
        {
            if (_manualUnitSelector != null)
            {
                if (unit is Warrior) _manualUnitSelector.DefaultPosition = 0;
                else if (unit is Archer) _manualUnitSelector.DefaultPosition = 1;
                else if (unit is Wizard) _manualUnitSelector.DefaultPosition = 2;
                else if (unit is Healer) _manualUnitSelector.DefaultPosition = 3;
            }

            _activeManualBuilder!.Add(unit);
            UpdateManualSelectedView();
        }

        public void FinishManualMode()
        {
            _manualMode = false;

            _manualSelectedView?.Blank();
            _manualUnitSelector?.Blank();
            _manualProgressBar?.Blank();

            var army = _activeManualBuilder!.Build();
            ConfirmArmy(ActiveSide, army);

            if (ActiveSide == 0)
            {
                LeftSelector.Draw();
                _leftHeader.Draw();
                _leftStatus.Draw();
            }
            else
            {
                RightSelector.Draw();
                _rightHeader.Draw();
                _rightStatus.Draw();
            }
        }

        private void UpdateManualSelectedView()
        {
            var army = _activeManualBuilder!.Build();

            if (army.Count == 0)
            {
                _manualSelectedView = new TextView(new[] { "[ empty ]" });
            }
            else
            {
                var lines = new List<string>();

                string? currentName = null;
                int count = 0;

                foreach (var unit in army)
                {
                    if (currentName == null)
                    {
                        currentName = unit.Name;
                        count = 1;
                    }
                    else if (unit.Name == currentName)
                    {
                        count++;
                    }
                    else
                    {
                        lines.Add($"{count}x {currentName}");
                        currentName = unit.Name;
                        count = 1;
                    }
                }

                // flush last group
                if (currentName != null)
                    lines.Add($"{count}x {currentName}");

                _manualSelectedView = new TextView(lines.ToArray());
            }

            int baseX = ActiveSide == 0 ? PanelLeft : PanelRight;

            _manualSelectedView.SetPosition(baseX + 2, TopY + 2);
            _manualSelectedView.Draw();
            _manualUnitSelector!.Blank();
            _manualUnitSelector.SetPosition(baseX + 2, TopY + _manualSelectedView.Height + 4);
            _manualUnitSelector.Draw();
            _manualProgressBar?.Blank();
            _manualProgressBar = new TextView(new[] { BuildProgressBar(_activeManualBuilder.CurrentPrice, _activeManualBuilder.MaxPrice) });
            _manualProgressBar.SetPosition(baseX + 2, TopY + _manualSelectedView.Height + _manualUnitSelector.Height + 6);
            _manualProgressBar.Draw();
        }

        private static string BuildProgressBar(int current, int max)
        {
            int totalBlocks = 20;
            int filled = (int)Math.Round((double)current / max * totalBlocks);
            filled = Math.Min(filled, totalBlocks);

            string bar = "[" + new string('█', filled) + new string('-', totalBlocks - filled) + $"] {current} / {max}";
            return bar;
        }

        // ── Screen overrides ──────────────────────────────

        public override void Draw()
        {
            _title.Draw();
            if (_manualMode)
            {
                _manualSelectedView?.Draw();
                _manualUnitSelector?.Draw();
                _manualProgressBar?.Draw();
            }
            else
            {
                _leftHeader.Draw();
                _rightHeader.Draw();
                _leftStatus.Draw();
                _rightStatus.Draw();
                LeftSelector.Draw();
                RightSelector.Draw();
            }
            _hint.Draw();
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
            _hint.Blank();
        }

        private void HandleArmyBuild(ArmyBuildAction action)
        {
            if (action.Builder is ManualArmyBuilder manual)
            {
                StartManualMode(manual);
                ui.Select(ActiveSelector);
                return;
            }
            else
            {
                var army = action.Builder.Build();
                ConfirmArmy(ActiveSide, army);
            }

            if (BothArmiesReady)
                StartFight();
            else
                ui.Select(ActiveSelector);
        }

        void StartFight()
        {
            StepByStepBattleEngine engine = new(ArmyA!, ArmyB!);
            ui.ShowFightScreen(engine);
            var screen = ui.Fight!;

            screen.DrawChrome();
            screen.HighlightPending();
        }

        public override bool ProcessAction(UIAction action)
        {
            switch (action)
            {
                case EscapeAction:
                    ui.ShowMenuScreen();
                    ui.Select(ui.Menu!.Selector);
                    return true;

                case ArmyBuildAction a:
                    HandleArmyBuild(a);
                    return true;

                case DoneAction:
                    FinishManualMode();
                    if (BothArmiesReady)
                        StartFight();
                    else
                        ui.Select(ActiveSelector);
                    return true;

                case NewUnitAction a:
                    AddUnit(a.Type.Create());
                    ui.Select(ActiveSelector);
                    return true;
            }
            return false;
        }

        private static TextView BuildStatusView(string text) =>
            new(new[] { text });

        private static string DescribeArmy(List<IUnit> army)
        {
            var groups = army
                .GroupBy(u => u.Name)
                .Select(g => $"{g.Count()}x {g.Key}");
            return "✓ " + string.Join(", ", groups);
        }
    }
}

