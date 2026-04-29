using CockroachGame.TUI.Items;

namespace CockroachGame.TUI.Screens
{
    internal class FightScreen : Screen
    {
        private readonly IColorTheme _theme;

        // ── Display unit wrapper ───────────────────────────────────────────────
        // Holds a reference to the live Unit so HP is always current.
        // Dead = unit.IsAlive == false. Removed from list on cleanup.
        private class UnitRow
        {
            public IUnit Unit { get; }
            public UnitRow(IUnit u) => Unit = u;
        }

        private readonly List<UnitRow> _rowsA = new();
        private readonly List<UnitRow> _rowsB = new();

        private int _highlightSide = -1;
        private int _highlightIndex = -1;
        private string _statusText = string.Empty;

        // ── Layout ─────────────────────────────────────────────────────────────
        private int HalfWidth => Width / 2;
        private const int UnitsStartY = 5;
        private int UnitsEndY => Height - 5;   // rows reserved at bottom

        public StepByStepBattleEngine BattleEngine;


        private readonly TextView _hint;

        // ── Construction ───────────────────────────────────────────────────────

        public FightScreen(UserInterface newUi, StepByStepBattleEngine engine, IColorTheme theme)
            : base(newUi)
        {
            List<IUnit> armyA = engine.ArmyA;
            List<IUnit> armyB = engine.ArmyB;
            _theme = theme;
            BattleEngine = engine;
            foreach (var u in armyA) _rowsA.Add(new UnitRow(u));
            foreach (var u in armyB) _rowsB.Add(new UnitRow(u));

            _hint = new(new[] { "Space attack   Enter finish" });
            _hint.SetPosition((Width - _hint.Width) / 2, Height - 2);
        }

        // ── Public API used by Program.cs ──────────────────────────────────────

        /// <summary>Mark a unit as the one about to attack (shows ">").</summary>
        private void HighlightNextAttacker(int side, int index)
        {
            int prevSide = _highlightSide;
            int prevIndex = _highlightIndex;

            _highlightSide = side;
            _highlightIndex = index;

            // Redraw old cell first to remove stale ">"
            if (prevSide >= 0)
                DrawUnitRow(prevSide, prevIndex);

            DrawUnitRow(side, index);
        }

        /// <summary>Remove ">" without setting a new one.</summary>
        public void ClearHighlight()
        {
            if (_highlightSide < 0) return;
            int s = _highlightSide, i = _highlightIndex;
            _highlightSide = -1;
            _highlightIndex = -1;
            DrawUnitRow(s, i);
        }

        /// <summary>
        /// Redraws all unit rows — call after executing any step so HP
        /// values and strikethroughs (for freshly-dead units) update.
        /// </summary>
        public void RefreshAllUnits()
        {
            for (int i = 0; i < _rowsA.Count; i++) DrawUnitRow(0, i);
            for (int i = 0; i < _rowsB.Count; i++) DrawUnitRow(1, i);
        }

        /// <summary>
        /// Remove dead units from display rows after FinalizeTurn().
        /// Clears the whole units area and redraws remaining units cleanly.
        /// </summary>
        public void RemoveDeadUnits()
        {
            _rowsA.RemoveAll(r => !r.Unit.IsAlive);
            _rowsB.RemoveAll(r => !r.Unit.IsAlive);
            _highlightSide = -1;
            _highlightIndex = -1;
            RedrawUnitsArea();
        }

        /// <summary>Update the status bar after a step.</summary>
        public void SetLastEvent(BattleEvent? evt, int turnNumber)
        {
            if (evt == null)
            {
                _statusText = $"Turn {turnNumber}";
            }
            else
            {
                string kill = evt.IsKill ? " ☠ KILL" : "";
                string hpText = evt.Damage >= 0
                    ? $"-{evt.Damage} HP"
                    : $"+{Math.Abs(evt.Damage)} HP";

                _statusText = $"Turn {turnNumber} {evt.Attacker} → {evt.Target} {hpText}{kill}";
            }

            DrawStatusBar();
        }

        public void ShowTurnNumber()
        {
            _statusText = $"Turn {BattleEngine.TurnNumber}";
            DrawStatusBar();
        }

        // -- Menu

        public NamedSelector MenuSelector;
        private Frame _selectorFrame;
        public void OpenMenu()
        {
            var unitEntries = new NamedAction[]
            {
                new SaveGameAction(),
                new ExitAction(),
                new DoneAction(),
            };
            MenuSelector = new NamedSelector(unitEntries);

            var y = (Height - MenuSelector.Height) / 2;
            var x = (Width - MenuSelector.Width) / 2;

            _selectorFrame = new Frame(MenuSelector.Width + 4, MenuSelector.Height + 2, x - 2, y - 1);
            MenuSelector.SetPosition(x, y);

            _selectorFrame.Draw();
            MenuSelector.Draw();
        }
        public void HideMenu()
        {
            _selectorFrame.Blank();
            MenuSelector.Blank();
            Draw();
        }

        // ── Screen overrides ───────────────────────────────────────────────────

        public override void Draw()
        {
            DrawChrome();
            RedrawUnitsArea();
            DrawStatusBar();
            _hint.Draw();
        }

        public override void Blank()
        {
            for (int y = 0; y < Height - 1; y++)
            {
                Console.SetCursorPosition(0, y);
                Console.Write(new string(' ', Width - 1));
            }
            _hint.Blank();
        }

        public override bool ProcessAction(UIAction action)
        {
            switch (action)
            {
                case EscapeAction:
                    OpenMenu();
                    ui.Select(MenuSelector);
                    return true;

                case NextAttackAction:
                    bool battleOver = HandleSpace();
                    if (battleOver) EndFight();
                    return true;

                case SkipToEndAction:
                    HandleSkipToEnd();
                    EndFight();
                    return true;

                case SaveGameAction:
                    GameStateSerializer.Save(BattleEngine);
                    HideMenu();
                    return true;

                case DoneAction:
                    HideMenu();
                    return true;

                case ExitAction:
                    return true;
            }

            return false;
        }

        bool HandleSpace()
        {
            if (BattleEngine.IsQueueEmpty)
            {
                Thread.Sleep(450);
                BattleEngine.FinalizeTurn();
                SyncUnitsFromEngine();
                RemoveDeadUnits();

                if (BattleEngine.IsBattleOver) return true;

                ShowTurnNumber();
                HighlightPending();
                return false;
            }

            ClearHighlight();

            BattleEvent? evt = BattleEngine.ExecuteNextStep();
            SyncUnitsFromEngine();
            RefreshAllUnits();
            SetLastEvent(evt, BattleEngine.TurnNumber);

            if (BattleEngine.IsBattleOver) return true;

            if (!BattleEngine.IsQueueEmpty)
                HighlightPending();

            return false;
        }

        void HandleSkipToEnd()
        {
            ClearHighlight();
            BattleEngine.RunToEnd();

            RefreshAllUnits();
            SetLastEvent(BattleEngine.Log.Events.LastOrDefault(), BattleEngine.TurnNumber - 1);
            Thread.Sleep(450);
            RemoveDeadUnits();
        }

        void EndFight()
        {
            bool aAlive = BattleEngine.ArmyA.Any(u => u.IsAlive);
            bool bAlive = BattleEngine.ArmyB.Any(u => u.IsAlive);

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

        // ── Private drawing helpers ────────────────────────────────────────────

        /// Draw static chrome: headers, separator line, vertical divider.
        internal void DrawChrome()
        {
            // Headers
            Console.SetCursorPosition(2, 2);
            Console.Write($"{_theme.BoldFormat}⚔  ARMY A{_theme.ResetColor}");

            Console.SetCursorPosition(HalfWidth + 2, 2);
            Console.Write($"{_theme.BoldFormat}ARMY B  ⚔{_theme.ResetColor}");

            // Horizontal separator (row 3)
            Console.SetCursorPosition(0, 3);
            Console.Write(new string('─', HalfWidth));
            Console.Write('┼');
            Console.Write(new string('─', Width - HalfWidth - 2));

            // Vertical divider across unit rows
            for (int y = 2; y < UnitsEndY; y++)
            {
                Console.SetCursorPosition(HalfWidth, y);
                Console.Write("│");
            }

            // Bottom separator above status
            Console.SetCursorPosition(0, UnitsEndY);
            Console.Write(new string('─', Width - 1));
        }

        /// Clear and redraw just the unit rows (keeps chrome intact).
        private void RedrawUnitsArea()
        {
            for (int y = UnitsStartY; y < UnitsEndY; y++)
            {
                // Clear left column
                Console.SetCursorPosition(0, y);
                Console.Write(new string(' ', HalfWidth));
                // Restore divider
                Console.SetCursorPosition(HalfWidth, y);
                Console.Write("│");
                // Clear right column
                Console.SetCursorPosition(HalfWidth + 1, y);
                Console.Write(new string(' ', Width - HalfWidth - 2));
            }

            for (int i = 0; i < _rowsA.Count; i++) DrawUnitRow(0, i);
            for (int i = 0; i < _rowsB.Count; i++) DrawUnitRow(1, i);
        }

        private void DrawUnitRow(int side, int index)
        {
            var rows = side == 0 ? _rowsA : _rowsB;
            if (index >= rows.Count) return;

            int y = UnitsStartY + index;
            if (y >= UnitsEndY) return;

            // Left col starts at 2, right col starts at HalfWidth + 2
            int x = side == 0 ? 2 : HalfWidth + 2;
            int colWidth = HalfWidth - 4;   // usable width per column

            Console.SetCursorPosition(x, y);
            Console.Write(new string(' ', colWidth));   // clear cell
            Console.SetCursorPosition(x, y);

            var row = rows[index];
            var unit = row.Unit;
            bool highlighted = (_highlightSide == side && _highlightIndex == index);
            bool dead = !unit.IsAlive;

            // HP indicator: right-sized bar placeholder then numbers
            string marker = highlighted ? "> " : "  ";
            string name = unit.Name.PadRight(10);
            string hp = $"{unit.HP,3}/{unit.MaxHP}";

            if (dead)
            {
                // Dim + strikethrough — unit about to be cleaned up
                Console.Write($"  {_theme.DimFormat}{_theme.StrikethroughFormat}{name}  {hp}{_theme.ResetColor}");
            }
            else if (highlighted)
            {
                Console.Write($"{_theme.BoldFormat}{marker}{name}  {hp}{_theme.ResetColor}");
            }
            else
            {
                Console.Write($"{marker}{name}  {hp}");
            }
        }
        public void SyncUnitsFromEngine()
        {
            SyncArmy(_rowsA, BattleEngine.ArmyA);
            SyncArmy(_rowsB, BattleEngine.ArmyB);

            RedrawUnitsArea();
            DrawStatusBar();
        }

        private void SyncArmy(List<UnitRow> rows, List<IUnit> army)
        {
            rows.Clear();

            foreach (var unit in army)
                rows.Add(new UnitRow(unit));
        }

        public void HighlightPending()
        {
            var next = BattleEngine.PeekNextStep();
            if (next != null)
                HighlightNextAttacker(next.Side, next.Index);
        }

        private void DrawStatusBar()
        {
            int y = UnitsEndY + 1;
            Console.SetCursorPosition(0, y);
            Console.Write(new string(' ', Width - 1));
            Console.SetCursorPosition(2, y);
            Console.Write($"{_theme.DimFormat}{_statusText}{_theme.ResetColor}");
        }
    }
}