using CockroachGame.TUI.Items;

namespace CockroachGame.TUI.Screens
{
    internal sealed class FightScreen : Screen
    {
        private readonly BattleEngine _engine;
        private readonly List<BattleSnapshot> _history = new();
        private int _historyIndex = -1;
        private TextView? _hint;

        // ── Layout ────────────────────────────────────────────────────────────
        private int HalfWidth      => Width / 2;
        private const int HeaderRow    = 1;
        private const int TopSepRow    = 2;
        private const int ContentTop   = 3;
        private int ContentBottom  => Height - 3;
        private int ArmySplitSep   => (ContentTop + ContentBottom) / 2 - 1;
        private int ArmyBHeaderRow => ArmySplitSep + 1;
        private int ArmyBStartY    => ArmySplitSep + 2;
        private int RightPanelX    => HalfWidth + 2;
        private int LogWidth       => Width - HalfWidth - 3;
        private int LogCapacity    => ContentBottom - ContentTop;

        private bool CanUndo => _historyIndex > 0;
        private bool CanRedo => _historyIndex < _history.Count - 1;

        private Frame? _selectorFrame;

        public FightScreen(BattleEngine engine)
        {
            _engine = engine;

            _history.Add(_engine.TakeSnapshot());
            _historyIndex = 0;
        }

        // ── Screen overrides ──────────────────────────────────────────────────

        public override void Draw()
        {
            DrawChrome();
            RedrawArmyPanels();
            RedrawBattleLog();
            RefreshHint();
        }

        public override void Blank()
        {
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

                case NextAttackAction when !_engine.IsBattleOver:
                    HandleRound();
                    RefreshHint();
                    return true;

                case SkipToEndAction when !_engine.IsBattleOver:
                    HandleSkipToEnd();
                    RefreshHint();
                    return true;

                case UndoAction when _activeSelector is not null:
                    HandleUndo();
                    return true;

                case RedoAction when _activeSelector is not null:
                    HandleRedo();
                    return true;

                case SaveGameAction:
                    _ = GameStateSerializer.Save(_engine);
                    HideMenu();
                    return true;

                case DoneAction:
                    HideMenu();
                    return true;

                case ExitAction:
                    ShowResultAndExit();
                    return true;
            }

            return false;
        }

        public override void RegisterKeyActions()
        {
            if (_activeSelector is not null)
            {
                _activeSelector.RegisterKeyActions();
                return;
            }

            if (!_engine.IsBattleOver)
            {
                UserInterface.Instance.RegisterKeyAction(new NextAttackAction());
                UserInterface.Instance.RegisterKeyAction(new SkipToEndAction());
            }
        }

        // ── Battle logic ──────────────────────────────────────────────────────

        private void HandleRound()
        {
            _engine.ExecuteRound();
            PushHistory();
            RedrawArmyPanels();
            RedrawBattleLog();
        }

        private void HandleSkipToEnd()
        {
            _engine.RunToEnd();
            PushHistory();
            RedrawArmyPanels();
            RedrawBattleLog();
        }

        private void HandleUndo()
        {
            if (!CanUndo) { HideMenu(); return; }
            _historyIndex--;
            _engine.LoadSnapshot(_history[_historyIndex]);
            HideMenu();
        }

        private void HandleRedo()
        {
            if (!CanRedo) { HideMenu(); return; }
            _historyIndex++;
            _engine.LoadSnapshot(_history[_historyIndex]);
            HideMenu();
        }

        private void PushHistory()
        {
            if (_historyIndex < _history.Count - 1)
                _history.RemoveRange(_historyIndex + 1, _history.Count - _historyIndex - 1);
            _history.Add(_engine.TakeSnapshot());
            _historyIndex++;
        }

        private void ShowResultAndExit()
        {
            if (_engine.IsBattleOver)
            {
                string result = (_engine.ArmyA.Count > 0, _engine.ArmyB.Count > 0) switch
                {
                    (true, false) => "⚔  Army A wins!",
                    (false, true) => "⚔  Army B wins!",
                    _ => "⚔  Draw!"
                };

                UserInterface.PrintStatus($"{result}   Press any key to return to menu...");
                Console.ReadKey(true);
                UserInterface.ClearStatus();
            }

            UserInterface.Instance.Pages.PopToRoot();
        }

        // ── Menu overlay ──────────────────────────────────────────────────────

        private void OpenMenu()
        {
            NamedSelector menuSelector = new(new NamedAction[]
            {
                new SaveGameAction(),
                new UndoAction(CanUndo),
                new RedoAction(CanRedo),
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

            string text;
            if (_activeSelector is not null)
                text = "↑↓ navigate   Enter confirm   Esc continue";
            else if (_engine.IsBattleOver)
                text = "⚔ Battle over!   Esc for options";
            else
                text = "Space next round   Enter skip to end   Esc pause";

            _hint = new TextView(new[] { text });
            _hint.SetPosition((Width - _hint.Width) / 2, Height - 2);
            _hint.Draw();
        }

        // ── Chrome ────────────────────────────────────────────────────────────

        private void DrawChrome()
        {
            Console.SetCursorPosition(2, HeaderRow);
            Console.Write($"{UserInterface.Theme.BoldFormat}⚔  ARMY A{UserInterface.Theme.ResetColor}");

            Console.SetCursorPosition(RightPanelX, HeaderRow);
            Console.Write($"{UserInterface.Theme.BoldFormat}BATTLE LOG{UserInterface.Theme.ResetColor}");

            Console.SetCursorPosition(0, TopSepRow);
            Console.Write(new string('─', HalfWidth));
            Console.Write('┼');
            Console.Write(new string('─', Width - HalfWidth - 2));

            Console.SetCursorPosition(2, ArmySplitSep);
            Console.Write($"{UserInterface.Theme.BoldFormat}⚔  ARMY B{UserInterface.Theme.ResetColor}");

            Console.SetCursorPosition(0, ArmyBHeaderRow);
            Console.Write(new string('─', HalfWidth));
            Console.Write('┤');

            Console.SetCursorPosition(0, ContentBottom);
            Console.Write(new string('─', HalfWidth));
            Console.Write('┴');
            Console.Write(new string('─', Width - HalfWidth - 2));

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
            for (int y = ContentTop; y < ArmySplitSep; y++)
            {
                Console.SetCursorPosition(0, y);
                Console.Write(new string(' ', HalfWidth));
            }
            for (int y = ArmyBStartY; y < ContentBottom; y++)
            {
                Console.SetCursorPosition(0, y);
                Console.Write(new string(' ', HalfWidth));
            }

            for (int i = 0; i < _engine.ArmyA.Count; i++) DrawUnitRow(0, i);
            for (int i = 0; i < _engine.ArmyB.Count; i++) DrawUnitRow(1, i);
        }

        private void DrawUnitRow(int side, int index)
        {
            List<IUnit> army = side == 0 ? _engine.ArmyA : _engine.ArmyB;
            if (index >= army.Count) return;

            int startY = side == 0 ? ContentTop : ArmyBStartY;
            int endY   = side == 0 ? ArmySplitSep : ContentBottom;
            int y = startY + index;
            if (y >= endY) return;

            const int x = 2;
            int colWidth = HalfWidth - 4;
            IUnit unit = army[index];

            Console.SetCursorPosition(x, y);
            Console.Write(new string(' ', colWidth));
            Console.SetCursorPosition(x, y);
            Console.Write($"  {unit.Name.PadRight(10)}  {unit.HP,3}/{unit.MaxHP}");
        }

        // ── Battle log ────────────────────────────────────────────────────────

        private void RedrawBattleLog()
        {
            List<BattleEvent> events = _engine.LogObserver.Events;
            int capacity   = LogCapacity;
            int startIndex = Math.Max(0, events.Count - capacity);
            string red     = FindForegroundColor("Red");

            for (int i = 0; i < capacity; i++)
            {
                int y = ContentTop + i;
                Console.SetCursorPosition(RightPanelX, y);
                Console.Write(new string(' ', LogWidth));

                int eventIndex = startIndex + i;
                if (eventIndex >= events.Count) continue;

                BattleEvent e    = events[eventIndex];
                string      line = FormatEvent(e);
                if (line.Length > LogWidth) line = line[..LogWidth];

                Console.SetCursorPosition(RightPanelX, y);
                if (e.IsKill)
                    Console.Write($"{red}{line}{UserInterface.Theme.ResetColor}");
                else
                    Console.Write(line);
            }

            UserInterface.ResetCursor();
        }

        private static string FormatEvent(BattleEvent e)
        {
            string kill   = e.IsKill ? " ☠" : string.Empty;
            string hpText = e.Damage >= 0 ? $"-{e.Damage} HP" : $"+{Math.Abs(e.Damage)} HP";
            return $"T{e.Turn} {e.Attacker} → {e.Target} {hpText}{kill}";
        }

        private string FindForegroundColor(string name)
        {
            for (int i = 0; i < UserInterface.Theme.ColorCount; i++)
            {
                if (UserInterface.Theme.GetColorName(i).Equals(name, StringComparison.OrdinalIgnoreCase))
                    return UserInterface.Theme.GetForegroundColor(i);
            }
            return string.Empty;
        }
    }
}
