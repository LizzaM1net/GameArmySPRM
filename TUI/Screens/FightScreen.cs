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
        private TextView? _hint;
        private bool _subscribed;
        private int _highlightSide = -1;
        private int _highlightIndex = -1;

        // ── Layout ───────────────────────────────────────────────────────────
        private int HalfWidth      => Width / 2;
        private const int HeaderRow    = 1;
        private const int TopSepRow    = 2;
        private const int ContentTop   = 3;
        private int ContentBottom  => Height - 3;   // exclusive: separator drawn here
        private int ArmySplitSep   => (ContentTop + ContentBottom) / 2 - 1;
        private int ArmyBHeaderRow => ArmySplitSep + 1;
        private int ArmyBStartY    => ArmySplitSep + 2;
        private int RightPanelX    => HalfWidth + 2;
        private int LogWidth       => Width - HalfWidth - 3;
        private int LogCapacity    => ContentBottom - ContentTop;

        public StepByStepBattleEngine BattleEngine { get; }
        private Frame? _selectorFrame;

        public FightScreen(UserInterface userInterface, StepByStepBattleEngine engine, IColorTheme theme)
            : base(userInterface)
        {
            _theme = theme;
            BattleEngine = engine;

            SyncArmy(_rowsA, BattleEngine.ArmyA);
            SyncArmy(_rowsB, BattleEngine.ArmyB);

            BattleEngine.EventStream.Add(this);
            _subscribed = true;
        }

        // ── Screen overrides ─────────────────────────────────────────────────

        public override void Draw()
        {
            DrawChrome();
            RedrawArmyPanels();
            RedrawBattleLog();
            RefreshHint();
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

            _hint?.Blank();
        }

        public override bool ProcessAction(UIAction action)
        {
            if (_activeSelector?.ProcessAction(action) == true)
                return true;

            switch (action)
            {
                case EscapeAction when _activeSelector is null:
                    OpenMenu();
                    return true;

                case EscapeAction:
                    HideMenu();
                    return true;

                case NextAttackAction:
                    if (HandleSpace())
                        EndFight();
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
                    return true;
            }

            return false;
        }

        public override void RegisterKeyActions()
        {
            if (_activeSelector is not null)
            {
                _activeSelector.RegisterKeyActions(ui);
                return;
            }

            ui.RegisterKeyAction(new NextAttackAction());
            ui.RegisterKeyAction(new SkipToEndAction());
        }

        // ── Battle event observer ─────────────────────────────────────────────

        public void OnEvent(BattleEvent battleEvent)
        {
            RedrawBattleLog();
        }

        // ── Battle step logic ────────────────────────────────────────────────

        private bool HandleSpace()
        {
            if (BattleEngine.IsQueueEmpty)
            {
                Thread.Sleep(450);
                BattleEngine.FinalizeTurn();
                SyncUnitsFromEngine();
                RemoveDeadUnits();

                if (BattleEngine.IsBattleOver)
                    return true;

                HighlightPending();
                return false;
            }

            ClearHighlight();
            BattleEngine.ExecuteNextStep();
            SyncUnitsFromEngine();
            RefreshAllUnits();

            if (BattleEngine.IsBattleOver)
                return true;

            if (!BattleEngine.IsQueueEmpty)
                HighlightPending();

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
        }

        // ── Menu overlay ──────────────────────────────────────────────────────

        private void OpenMenu()
        {
            NamedSelector menuSelector = new(new NamedAction[]
            {
                new SaveGameAction(),
                new ExitAction(),
                new DoneAction()
            });

            int y = (Height - menuSelector.Height) / 2;
            int x = (Width - menuSelector.Width) / 2;

            _selectorFrame = new Frame(menuSelector.Width + 4, menuSelector.Height + 2, x - 2, y - 1);
            menuSelector.SetPosition(x, y);

            _selectorFrame.Draw();
            menuSelector.Draw();
            ActivateSelector(menuSelector);
            RefreshHint();
        }

        private void HideMenu()
        {
            _activeSelector?.Blank();
            _selectorFrame?.Blank();
            _selectorFrame = null;
            DeactivateSelector();
            Draw();
        }

        private void RefreshHint()
        {
            _hint?.Blank();

            string text = _activeSelector is null
                ? "Space attack   Enter finish   Esc pause"
                : "↑↓ navigate   Enter confirm   Esc continue";

            _hint = new TextView(new[] { text });
            _hint.SetPosition((Width - _hint.Width) / 2, Height - 2);
            _hint.Draw();
        }

        // ── Chrome ────────────────────────────────────────────────────────────

        private void DrawChrome()
        {
            // Headers
            Console.SetCursorPosition(2, HeaderRow);
            Console.Write($"{_theme.BoldFormat}⚔  ARMY A{_theme.ResetColor}");

            Console.SetCursorPosition(RightPanelX, HeaderRow);
            Console.Write($"{_theme.BoldFormat}BATTLE LOG{_theme.ResetColor}");

            // Top separator  ─────────┼─────────
            Console.SetCursorPosition(0, TopSepRow);
            Console.Write(new string('─', HalfWidth));
            Console.Write('┼');
            Console.Write(new string('─', Width - HalfWidth - 2));

            // Army B header
            Console.SetCursorPosition(2, ArmySplitSep);
            Console.Write($"{_theme.BoldFormat}⚔  ARMY B{_theme.ResetColor}");

            // Army A/B mid separator  ─────────┤  (right side open for log)
            Console.SetCursorPosition(0, ArmyBHeaderRow);
            Console.Write(new string('─', HalfWidth));
            Console.Write('┤');

            // Bottom separator  ─────────┴─────────
            Console.SetCursorPosition(0, ContentBottom);
            Console.Write(new string('─', HalfWidth));
            Console.Write('┴');
            Console.Write(new string('─', Width - HalfWidth - 2));

            // Vertical divider │ — all rows from HeaderRow to ContentBottom,
            // except where junction chars were already placed
            for (int y = HeaderRow; y <= ContentBottom; y++)
            {
                if (y == TopSepRow || y == ArmyBHeaderRow || y == ContentBottom)
                    continue;

                Console.SetCursorPosition(HalfWidth, y);
                Console.Write('│');
            }
        }

        // ── Army panels ───────────────────────────────────────────────────────

        private void RedrawArmyPanels()
        {
            // Clear Army A rows
            for (int y = ContentTop; y < ArmySplitSep; y++)
            {
                Console.SetCursorPosition(0, y);
                Console.Write(new string(' ', HalfWidth));
            }

            // Clear Army B rows
            for (int y = ArmyBStartY; y < ContentBottom; y++)
            {
                Console.SetCursorPosition(0, y);
                Console.Write(new string(' ', HalfWidth));
            }

            for (int i = 0; i < _rowsA.Count; i++) DrawUnitRow(0, i);
            for (int i = 0; i < _rowsB.Count; i++) DrawUnitRow(1, i);
        }

        private void DrawUnitRow(int side, int index)
        {
            List<UnitRow> rows = side == 0 ? _rowsA : _rowsB;
            if (index >= rows.Count)
                return;

            int startY = side == 0 ? ContentTop : ArmyBStartY;
            int endY   = side == 0 ? ArmySplitSep : ContentBottom;
            int y = startY + index;
            if (y >= endY)
                return;

            const int x = 2;
            int colWidth = HalfWidth - 4;

            Console.SetCursorPosition(x, y);
            Console.Write(new string(' ', colWidth));
            Console.SetCursorPosition(x, y);

            IUnit unit = rows[index].Unit;
            bool highlighted = _highlightSide == side && _highlightIndex == index;
            bool dead = !unit.IsAlive;

            string marker = highlighted ? "> " : "  ";
            string name   = unit.Name.PadRight(10);
            string hp     = $"{unit.HP,3}/{unit.MaxHP}";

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

        private void RefreshAllUnits()
        {
            for (int i = 0; i < _rowsA.Count; i++) DrawUnitRow(0, i);
            for (int i = 0; i < _rowsB.Count; i++) DrawUnitRow(1, i);
        }

        private void RemoveDeadUnits()
        {
            _rowsA.RemoveAll(row => !row.Unit.IsAlive);
            _rowsB.RemoveAll(row => !row.Unit.IsAlive);
            _highlightSide = -1;
            _highlightIndex = -1;
            RedrawArmyPanels();
        }

        private void SyncUnitsFromEngine()
        {
            SyncArmy(_rowsA, BattleEngine.ArmyA);
            SyncArmy(_rowsB, BattleEngine.ArmyB);
            RedrawArmyPanels();
        }

        private static void SyncArmy(List<UnitRow> rows, List<IUnit> army)
        {
            rows.Clear();
            foreach (IUnit unit in army)
                rows.Add(new UnitRow(unit));
        }

        // ── Battle log ────────────────────────────────────────────────────────

        private void RedrawBattleLog()
        {
            List<BattleEvent> events = BattleEngine.LogObserver.Events;
            int capacity   = LogCapacity;
            int startIndex = Math.Max(0, events.Count - capacity);
            string red     = FindForegroundColor("Red");

            for (int i = 0; i < capacity; i++)
            {
                int y = ContentTop + i;
                Console.SetCursorPosition(RightPanelX, y);
                Console.Write(new string(' ', LogWidth));

                int eventIndex = startIndex + i;
                if (eventIndex < events.Count)
                {
                    BattleEvent e    = events[eventIndex];
                    string      line = FormatEvent(e);
                    if (line.Length > LogWidth)
                        line = line[..LogWidth];

                    Console.SetCursorPosition(RightPanelX, y);
                    if (e.IsKill)
                        Console.Write($"{red}{line}{_theme.ResetColor}");
                    else
                        Console.Write(line);
                }
            }

            UserInterface.ResetCursor();
        }

        private static string FormatEvent(BattleEvent e)
        {
            string kill   = e.IsKill ? " ☠" : string.Empty;
            string hpText = e.Damage >= 0
                ? $"-{e.Damage} HP"
                : $"+{Math.Abs(e.Damage)} HP";
            return $"T{e.Turn} {e.Attacker} → {e.Target} {hpText}{kill}";
        }

        private string FindForegroundColor(string name)
        {
            for (int i = 0; i < _theme.ColorCount; i++)
            {
                if (_theme.GetColorName(i).Equals(name, StringComparison.OrdinalIgnoreCase))
                    return _theme.GetForegroundColor(i);
            }

            return string.Empty;
        }

        // ── Highlight ─────────────────────────────────────────────────────────

        private void HighlightPending()
        {
            PendingStep? next = BattleEngine.PeekNextStep();
            if (next is PendingStep step)
                HighlightNextAttacker((int)step.Side, step.Index);
        }

        private void HighlightNextAttacker(int side, int index)
        {
            int prevSide  = _highlightSide;
            int prevIndex = _highlightIndex;

            _highlightSide  = side;
            _highlightIndex = index;

            if (prevSide >= 0)
                DrawUnitRow(prevSide, prevIndex);

            DrawUnitRow(side, index);
        }

        private void ClearHighlight()
        {
            if (_highlightSide < 0)
                return;

            int side  = _highlightSide;
            int index = _highlightIndex;
            _highlightSide  = -1;
            _highlightIndex = -1;
            DrawUnitRow(side, index);
        }

        // ── Misc ──────────────────────────────────────────────────────────────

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
