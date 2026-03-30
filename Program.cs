using CockroachGame.TUI;
using CockroachGame.TUI.Screens;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using static CockroachGame.Archer;

namespace CockroachGame
{
    public class BattleEvent
    {
        public int Turn { get; set; }
        public string Attacker { get; set; }
        public string Target { get; set; }
        public int Damage { get; set; }
        public bool IsKill { get; set; }
    }

    public class BattleLog
    {
        public List<BattleEvent> Events { get; } = new();
        public string EndReason { get; set; }

        public void AddEvent(BattleEvent e)
        {
            Events.Add(e);
        }
    }

    public class BattleState
    {
        public int TurnNumber { get; set; }
        public List<UnitDto> ArmyA { get; set; }
        public List<UnitDto> ArmyB { get; set; }
    }

    public class UnitDto
    {
        public string Type { get; set; }
        public int HP { get; set; }
    }

    public static class BattlePersistence
    {
        public static void Save(string path,
                                //BattleEngine engine,
                                StepByStepBattleEngine engine,
                                List<Unit> armyA,
                                List<Unit> armyB)
        {
            var state = new BattleState
            {
                TurnNumber = engine.TurnNumber,
                ArmyA = armyA.Select(ToDto).ToList(),
                ArmyB = armyB.Select(ToDto).ToList()
            };

            File.WriteAllText(path,
                JsonSerializer.Serialize(state,
                new JsonSerializerOptions { WriteIndented = true }));
        }

        public static BattleState Load(string path)
        {
            return JsonSerializer.Deserialize<BattleState>(
                File.ReadAllText(path));
        }

        private static UnitDto ToDto(Unit unit)
        {
            return new UnitDto
            {
                Type = unit.GetType().Name,
                HP = unit.HP
            };
        }
    }

    class Program
    {
        static void Main(string[] args)
        {
            IColorTheme theme = new TokyoMoonTheme();
            UserInterface ui = new(theme);

            ui.ShowMenuScreen();
            ui.Select(ui.Menu!.Selector);

            while (true)
            {
                switch (ui.Update())
                {
                    // ── Main menu ──────────────────────────
                    case NewGameAction:
                        ui.ShowNewGameScreen();
                        ui.Select(ui.NewGame!.LeftSelector);
                        break;

                    case EscapeAction when ui.CurrentScreen == ui.NewGame:
                        ui.ShowMenuScreen();
                        ui.Select(ui.Menu!.Selector);
                        break;

                    case EscapeAction when ui.CurrentScreen == ui.Menu:
                        return;

                    case EscapeAction when ui.Fight != null:
                        ui.Fight.OpenMenu();
                        ui.Select(ui.Fight.MenuSelector);
                        break;

                    // ── Army creation ──────────────────────
                    case ArmyBuildAction action when ui.NewGame != null:
                        HandleArmyBuild(action, ui);
                        break;

                    // ── Fight screen ───────────────────────
                    case NextAttackAction when ui.Fight != null:
                        {
                            bool battleOver = HandleSpace(ui.Fight.BattleEngine, ui.Fight);
                            if (battleOver) EndFight(ui, ui.Fight.BattleEngine);
                            break;
                        }

                    case SkipToEndAction when ui.Fight != null:
                        HandleSkipToEnd(ui.Fight.BattleEngine!, ui.Fight);
                        EndFight(ui, ui.Fight.BattleEngine);
                        break;

                    case SaveGameAction when ui.Fight != null:
                        GameStateSerializer.Save(ui.Fight.BattleEngine);
                        ui.Fight.HideMenu();
                        break;

                    case LoadGameAction when ui.CurrentScreen == ui.Menu:
                        ui.Menu!.Selector.Blank();
                        ui.Menu!.Selector.Model = GameStateSerializer.GetLoadActions();
                        ui.Select(ui.Menu!.Selector);
                        break;

                    case LoadSaveAction a:
                        StepByStepBattleEngine engine = GameStateSerializer.Load(a.Path);
                        ui.ShowFightScreen(engine);
                        break;

                    case DoneAction when ui.Fight != null:
                        ui.Fight.HideMenu();
                        break;

                    case WarriorUnitAction when ui.NewGame != null:
                        ui.NewGame.AddUnit(new Warrior());
                        ui.Select(ui.NewGame.ActiveSelector);
                        break;

                    case ArcherUnitAction when ui.NewGame != null:
                        ui.NewGame.AddUnit(new Archer());
                        ui.Select(ui.NewGame.ActiveSelector);
                        break;

                    case DoneAction when ui.NewGame != null:
                        ui.NewGame.FinishManualMode();
                        ui.Select(ui.NewGame.ActiveSelector);
                        break;

                    case HealerUnitAction when ui.NewGame != null:
                        ui.NewGame.AddUnit(new Healer());
                        ui.Select(ui.NewGame.ActiveSelector);
                        break;

                    case WizardUnitAction when ui.NewGame != null:
                        ui.NewGame.AddUnit(new Wizard());
                        ui.Select(ui.NewGame.ActiveSelector);
                        break;

                    // ── Fallback ───────────────────────────
                    case ExitAction:
                        return;
                }
            }
        }

        // ── Army build handler ─────────────────────────────────────────────────

        static void HandleArmyBuild(ArmyBuildAction action, UserInterface ui)
        {
            var screen = ui.NewGame!;

            if (action.Builder is ManualArmyBuilder manual)
            {
                screen.StartManualMode(manual);
                ui.Select(screen.ActiveSelector);
                return;
            }
            else
            {
                var army = action.Builder.Build();
                screen.ConfirmArmy(screen.ActiveSide, army);
            }

            if (screen.BothArmiesReady)
                StartFight(screen.ArmyA!, screen.ArmyB!, ui);
            else
                ui.Select(screen.ActiveSelector);
        }

        static void StartFight(List<Unit> armyA, List<Unit> armyB, UserInterface ui)
        {
            StepByStepBattleEngine engine = new(armyA, armyB);
            ui.ShowFightScreen(engine);
            var screen = ui.Fight!;

            screen.DrawChrome();
            HighlightPending(screen.BattleEngine, screen);
        }

        static bool HandleSpace(StepByStepBattleEngine engine, FightScreen screen)
        {
            if (engine.IsQueueEmpty)
            {
                Thread.Sleep(450);
                engine.FinalizeTurn();
                screen.RemoveDeadUnits();

                if (engine.IsBattleOver) return true;

                screen.SetTurnNumber(engine.TurnNumber);
                HighlightPending(engine, screen);
                return false;
            }

            screen.ClearHighlight();
            BattleEvent? evt = engine.ExecuteNextStep();
            screen.RefreshAllUnits();
            screen.SetLastEvent(evt, engine.TurnNumber);

            if (engine.IsBattleOver) return true;

            if (!engine.IsQueueEmpty)
                HighlightPending(engine, screen);

            return false;
        }

        static void HandleSkipToEnd(StepByStepBattleEngine engine, FightScreen screen)
        {
            screen.ClearHighlight();
            engine.RunToEnd();

            screen.RefreshAllUnits();
            screen.SetLastEvent(engine.Log.Events.LastOrDefault(), engine.TurnNumber - 1);
            Thread.Sleep(450);
            screen.RemoveDeadUnits();
        }

        static void EndFight(UserInterface ui, StepByStepBattleEngine engine)
        {
            ShowBattleResult(engine);
            Console.ReadKey(true);
            ui.ShowMenuScreen();
            ui.Select(ui.Menu!.Selector);
        }

        // ── Helpers ────────────────────────────────────────────────────────────

        static void HighlightPending(StepByStepBattleEngine engine, FightScreen screen)
        {
            var next = engine.PeekNextStep();
            if (next != null)
                screen.HighlightNextAttacker(next.Side, next.Index);
        }

        static void ShowBattleResult(StepByStepBattleEngine engine)
        {
            bool aAlive = engine.ArmyA.Any(u => u.IsAlive);
            bool bAlive = engine.ArmyB.Any(u => u.IsAlive);

            string result = (aAlive, bAlive) switch
            {
                (true, false) => "⚔  Army A wins!",
                (false, true) => "⚔  Army B wins!",
                _ => "⚔  Draw!"
            };

            UserInterface.PrintStatus($"{result}   Press any key to return to menu...");
        }
    }
}