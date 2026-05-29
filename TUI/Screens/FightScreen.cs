using CockroachGame.TUI.Items;

namespace CockroachGame.TUI.Screens
{
    internal sealed class FightScreen : Screen, IBattleEventObserver
    {
        private sealed class UnitRow
        {
            public IUnit Unit { get; }

            public UnitRow(IUnit unit) => Unit = unit;
        }

        private readonly IColorTheme _theme;
        private readonly List<UnitRow> _rowsA = new();
        private readonly List<UnitRow> _rowsB = new();
        private readonly TextView _hint;
        private bool _subscribed;
        private int _highlightSide = -1;
        private int _highlightIndex = -1;
        private string _statusText = string.Empty;

        private int HalfWidth => Width / 2;
        private const int UnitsStartY = 5;
        private int UnitsEndY => Height - 5;

        public StepByStepBattleEngine BattleEngine { get; }
        public NamedSelector? MenuSelector { get; private set; }

        private Frame? _selectorFrame;

        public FightScreen(UserInterface userInterface, StepByStepBattleEngine engine, IColorTheme theme)
            : base(userInterface)
        {
            _theme = theme;
            BattleEngine = engine;

            SyncArmy(_rowsA, BattleEngine.ArmyA);
            SyncArmy(_rowsB, BattleEngine.ArmyB);

            _hint = new TextView(new[] { "Space attack   Enter finish" });
            _hint.SetPosition((Width - _hint.Width) / 2, Height - 2);

            BattleEngine.EventStream.Add(this);
            _subscribed = true;

            RegisterKeyActions();
        }

        public override void Draw()
        {
            DrawChrome();
            RedrawUnitsArea();
            DrawStatusBar();
            _hint.Draw();
            HighlightPending();
        }

        public override void Blank()
        {
            Unsubscribe();

            for (int y = 0; y < Height - 1; y++)
            {
                Console.SetCursorPosition(0, y);
                Console.Write(new string(' ', Width - 1));
            }

            _hint.Blank();
        }

        public override bool ProcessAction(UIAction action)
        {
            try
            {
                switch (action)
                {
                    case EscapeAction when MenuSelector is null:
                        OpenMenu();
                        ui.Select(MenuSelector!);
                        return true;

                    case EscapeAction:
                        HideMenu();
                        return true;

                    case NextAttackAction:
                        if (HandleSpace())
                        {
                            EndFight();
                            return true;
                        }
                        return true;

                    case SkipToEndAction:
                        HandleSkipToEnd();
                        EndFight();
                        return true;

                    case SaveGameAction:
                        _ = GameStateSerializer.Save(BattleEngine);
                        HideMenu();
                        return true;

                    case DoneAction:
                        HideMenu();
                        return true;

                    case ExitAction:
                        ui.ShowMenuScreen();
                        ui.Select(ui.Menu!.Selector);
                        return true;
                }
            }
            finally
            {
                if (ui.CurrentScreen == this)
                    RegisterKeyActions();
            }

            return false;
        }

        private void RegisterKeyActions()
        {
            if (MenuSelector is not null)
                return;

            ui.RegisterKeyAction(new NextAttackAction());
            ui.RegisterKeyAction(new SkipToEndAction());
        }

        public void OnEvent(BattleEvent battleEvent)
        {
            string kill = battleEvent.IsKill ? " ☠ KILL" : string.Empty;
            string hpText = battleEvent.Damage >= 0
                ? $"-{battleEvent.Damage} HP"
                : $"+{Math.Abs(battleEvent.Damage)} HP";

            _statusText = $"Turn {BattleEngine.TurnNumber} {battleEvent.Attacker} → {battleEvent.Target} {hpText}{kill}";
            DrawStatusBar();
        }

        private bool HandleSpace()
        {
            if (BattleEngine.IsQueueEmpty)
            {
                Thread.Sleep(450);
                BattleEngine.FinalizeTurn();
                SyncUnitsFromEngine();
                RemoveDeadUnits();

                if (BattleEngine.IsBattleOver)
                {
                    return true;
                }

                ShowTurnNumber();
                HighlightPending();
                return false;
            }

            ClearHighlight();
            BattleEngine.ExecuteNextStep();
            SyncUnitsFromEngine();
            RefreshAllUnits();

            if (BattleEngine.IsBattleOver)
            {
                return true;
            }

            if (!BattleEngine.IsQueueEmpty)
            {
                HighlightPending();
            }

            return false;
        }

        private void HandleSkipToEnd()
        {
            ClearHighlight();
            BattleEngine.RunToEnd();
            RefreshAllUnits();
            Thread.Sleep(450);
            RemoveDeadUnits();
        }

        private void EndFight()
        {
            bool aAlive = BattleEngine.ArmyA.Any(unit => unit.IsAlive);
            bool bAlive = BattleEngine.ArmyB.Any(unit => unit.IsAlive);

            string result = (aAlive, bAlive) switch
            {
                (true, false) => "⚔  Army A wins!",
                (false, true) => "⚔  Army B wins!",
                _ => "⚔  Draw!"
            };

            UserInterface.PrintStatus($"{result}   Press any key to return to menu...");
            Console.ReadKey(true);
            UserInterface.ClearStatus();
            ui.ShowMenuScreen();
            ui.Select(ui.Menu!.Selector);
        }

        private void OpenMenu()
        {
            MenuSelector = new NamedSelector(new NamedAction[]
            {
                new SaveGameAction(),
                new ExitAction(),
                new DoneAction()
            });

            int y = (Height - MenuSelector.Height) / 2;
            int x = (Width - MenuSelector.Width) / 2;

            _selectorFrame = new Frame(MenuSelector.Width + 4, MenuSelector.Height + 2, x - 2, y - 1);
            MenuSelector.SetPosition(x, y);

            _selectorFrame.Draw();
            MenuSelector.Draw();
        }

        private void HideMenu()
        {
            _selectorFrame?.Blank();
            MenuSelector?.Blank();
            _selectorFrame = null;
            MenuSelector = null;
            Draw();
        }

        private void HighlightPending()
        {
            PendingStep? next = BattleEngine.PeekNextStep();
            if (next is PendingStep step)
            {
                HighlightNextAttacker((int)step.Side, step.Index);
            }
        }

        private void HighlightNextAttacker(int side, int index)
        {
            int prevSide = _highlightSide;
            int prevIndex = _highlightIndex;

            _highlightSide = side;
            _highlightIndex = index;

            if (prevSide >= 0)
            {
                DrawUnitRow(prevSide, prevIndex);
            }

            DrawUnitRow(side, index);
        }

        private void ClearHighlight()
        {
            if (_highlightSide < 0)
            {
                return;
            }

            int side = _highlightSide;
            int index = _highlightIndex;
            _highlightSide = -1;
            _highlightIndex = -1;
            DrawUnitRow(side, index);
        }

        private void ShowTurnNumber()
        {
            _statusText = $"Turn {BattleEngine.TurnNumber}";
            DrawStatusBar();
        }

        private void RefreshAllUnits()
        {
            for (int i = 0; i < _rowsA.Count; i++)
            {
                DrawUnitRow(0, i);
            }

            for (int i = 0; i < _rowsB.Count; i++)
            {
                DrawUnitRow(1, i);
            }
        }

        private void RemoveDeadUnits()
        {
            _rowsA.RemoveAll(row => !row.Unit.IsAlive);
            _rowsB.RemoveAll(row => !row.Unit.IsAlive);
            _highlightSide = -1;
            _highlightIndex = -1;
            RedrawUnitsArea();
        }

        private void DrawChrome()
        {
            Console.SetCursorPosition(2, 2);
            Console.Write($"{_theme.BoldFormat}⚔  ARMY A{_theme.ResetColor}");

            Console.SetCursorPosition(HalfWidth + 2, 2);
            Console.Write($"{_theme.BoldFormat}ARMY B  ⚔{_theme.ResetColor}");

            Console.SetCursorPosition(0, 3);
            Console.Write(new string('─', HalfWidth));
            Console.Write('┼');
            Console.Write(new string('─', Width - HalfWidth - 2));

            for (int y = 2; y < UnitsEndY; y++)
            {
                Console.SetCursorPosition(HalfWidth, y);
                Console.Write("│");
            }

            Console.SetCursorPosition(0, UnitsEndY);
            Console.Write(new string('─', Width - 1));
        }

        private void RedrawUnitsArea()
        {
            for (int y = UnitsStartY; y < UnitsEndY; y++)
            {
                Console.SetCursorPosition(0, y);
                Console.Write(new string(' ', HalfWidth));
                Console.SetCursorPosition(HalfWidth, y);
                Console.Write("│");
                Console.SetCursorPosition(HalfWidth + 1, y);
                Console.Write(new string(' ', Width - HalfWidth - 2));
            }

            for (int i = 0; i < _rowsA.Count; i++)
            {
                DrawUnitRow(0, i);
            }

            for (int i = 0; i < _rowsB.Count; i++)
            {
                DrawUnitRow(1, i);
            }
        }

        private void DrawUnitRow(int side, int index)
        {
            List<UnitRow> rows = side == 0 ? _rowsA : _rowsB;
            if (index >= rows.Count)
            {
                return;
            }

            int y = UnitsStartY + index;
            if (y >= UnitsEndY)
            {
                return;
            }

            int x = side == 0 ? 2 : HalfWidth + 2;
            int colWidth = HalfWidth - 4;

            Console.SetCursorPosition(x, y);
            Console.Write(new string(' ', colWidth));
            Console.SetCursorPosition(x, y);

            IUnit unit = rows[index].Unit;
            bool highlighted = _highlightSide == side && _highlightIndex == index;
            bool dead = !unit.IsAlive;

            string marker = highlighted ? "> " : "  ";
            string name = unit.Name.PadRight(10);
            string hp = $"{unit.HP,3}/{unit.MaxHP}";

            if (dead)
            {
                Console.Write($"  {_theme.DimFormat}{_theme.StrikethroughFormat}{name}  {hp}{_theme.ResetColor}");
                return;
            }

            if (highlighted)
            {
                Console.Write($"{_theme.BoldFormat}{marker}{name}  {hp}{_theme.ResetColor}");
                return;
            }

            Console.Write($"{marker}{name}  {hp}");
        }

        private void SyncUnitsFromEngine()
        {
            SyncArmy(_rowsA, BattleEngine.ArmyA);
            SyncArmy(_rowsB, BattleEngine.ArmyB);
            RedrawUnitsArea();
            DrawStatusBar();
        }

        private static void SyncArmy(List<UnitRow> rows, List<IUnit> army)
        {
            rows.Clear();
            foreach (IUnit unit in army)
            {
                rows.Add(new UnitRow(unit));
            }
        }

        private void DrawStatusBar()
        {
            int y = UnitsEndY + 1;
            Console.SetCursorPosition(0, y);
            Console.Write(new string(' ', Width - 1));
            Console.SetCursorPosition(2, y);
            Console.Write($"{_theme.DimFormat}{_statusText}{_theme.ResetColor}");
        }

        private void Unsubscribe()
        {
            if (_subscribed)
            {
                BattleEngine.EventStream.Remove(this);
                _subscribed = false;
            }
        }
    }
}
