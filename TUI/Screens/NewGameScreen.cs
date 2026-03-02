using System;
using CockroachGame.TUI;
using CockroachGame.TUI.Items;

namespace CockroachGame.TUI.Screens
{
    internal class NewGameScreen : Screen
    {
        private static readonly IArmyBuilder[] Builders =
        {
            new RandomArmyBuilder(),
            new ManualArmyBuilder(),
        };

        // Public selectors so UserInterface.Select() can activate them
        public readonly NamedSelector LeftSelector;
        public readonly NamedSelector RightSelector;

        public int ActiveSide { get; private set; } = 0;   // 0 = A, 1 = B
        public ISelector ActiveSelector => _manualMode ? _manualUnitSelector : ActiveSide == 0 ? LeftSelector : RightSelector;

        public List<Unit>? ArmyA { get; private set; }
        public List<Unit>? ArmyB { get; private set; }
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

        public NewGameScreen()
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
        public void ConfirmArmy(int side, List<Unit> army)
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
                ActiveSide = -1;  // done
            }
        }

        public void StartManualMode(ManualArmyBuilder builder)
        {
            _manualMode = true;
            _activeManualBuilder = builder;
            builder.Clear();

            var unitEntries = new NamedAction[]
            {
                new WarriorUnitAction(),
                new ArcherUnitAction(),
                new DoneAction(),
            };
            _manualUnitSelector = new NamedSelector(unitEntries);

            // Position inside active half
            int baseX = ActiveSide == 0 ? PanelLeft : PanelRight;

            _manualSelectedView = new TextView(new[] { "[ empty ]" });

            _manualSelectedView.SetPosition(baseX + 2, TopY + 2);
            _manualUnitSelector.SetPosition(baseX + 2, TopY + 6);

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
            _manualSelectedView?.Draw();
            _manualUnitSelector?.Draw();
        }

        public void AddUnit(Unit unit)
        {
            _activeManualBuilder!.Add(unit);
            UpdateManualSelectedView();
        }

        public void FinishManualMode()
        {
            _manualMode = false;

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
            _manualSelectedView?.Blank();
            _manualUnitSelector?.Blank();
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
                var lines = army
                    .GroupBy(u => u.Name)
                    .Select(g => $"{g.Count()}x {g.Key}")
                    .ToArray();

                _manualSelectedView = new TextView(lines);
            }

            int baseX = ActiveSide == 0 ? PanelLeft : PanelRight;
            _manualSelectedView.SetPosition(baseX + 2, TopY + 2);
            _manualSelectedView.Draw();
        }

        // ── Screen overrides ──────────────────────────────

        public override void Draw()
        {
            _title.Draw();
            if (_manualMode)
            {
                _manualSelectedView?.Draw();
                _manualUnitSelector?.Draw();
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

        private static TextView BuildStatusView(string text) =>
            new(new[] { text });

        private static string DescribeArmy(List<Unit> army)
        {
            var groups = army
                .GroupBy(u => u.Name)
                .Select(g => $"{g.Count()}x {g.Key}");
            return "✓ " + string.Join(", ", groups);
        }
    }
}

