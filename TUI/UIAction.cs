namespace CockroachGame.TUI
{
    internal interface UIAction { }

    internal interface IKeyAction : UIAction
    {
        ConsoleKey Key { get; }
    }

    internal interface IUndoable : UIAction { }
    internal interface IRedoable : UIAction { }

    internal interface IActionAvailability
    {
        bool IsAvailable { get; }
    }

    internal abstract class NamedAction : UIAction
    {
        public abstract string Name { get; }
    }

    internal sealed class NewGameAction : NamedAction
    {
        public override string Name => "New Game";
    }

    internal sealed class LoadGameAction : NamedAction, IActionAvailability
    {
        public override string Name => "Load Game";
        public bool IsAvailable { get; }
        public LoadGameAction(bool available = true) => IsAvailable = available;
    }

    internal sealed class ExitAction : NamedAction
    {
        public override string Name => "Exit";
    }

    internal sealed class EscapeAction : IKeyAction
    {
        public ConsoleKey Key => ConsoleKey.Escape;
    }

    internal sealed class BackspaceAction : IKeyAction
    {
        public ConsoleKey Key => ConsoleKey.Backspace;
    }

    internal sealed class ColorAction : UIAction
    {
        public int Color { get; }
        public ColorAction(int color) => Color = color;
    }

    internal sealed class ResumeAction : NamedAction
    {
        public override string Name => "Resume";
    }

    internal sealed class UndoAction : NamedAction, IActionAvailability
    {
        public override string Name => "Undo";
        public bool IsAvailable { get; }
        public UndoAction(bool available = false) => IsAvailable = available;
    }

    internal sealed class RedoAction : NamedAction, IActionAvailability
    {
        public override string Name => "Redo";
        public bool IsAvailable { get; }
        public RedoAction(bool available = false) => IsAvailable = available;
    }

    internal sealed class SaveGameAction : NamedAction
    {
        public override string Name => "Save game";
    }

    internal sealed class ExitGameAction : NamedAction
    {
        public override string Name => "Exit game";
    }

    internal sealed class LoadSaveAction : NamedAction
    {
        public string Path { get; }
        public override string Name { get; }

        public LoadSaveAction(string name, string path)
        {
            Name = name;
            Path = path;
        }
    }

    internal sealed class ArmyBuildAction : NamedAction
    {
        public IArmyBuilder Builder { get; }
        public override string Name => Builder.DisplayName;
        public ArmyBuildAction(IArmyBuilder builder) => Builder = builder;
    }

    internal sealed class NavigateUpAction : IKeyAction
    {
        public ConsoleKey Key => ConsoleKey.UpArrow;
    }

    internal sealed class NavigateDownAction : IKeyAction
    {
        public ConsoleKey Key => ConsoleKey.DownArrow;
    }

    internal sealed class ConfirmAction : IKeyAction
    {
        public ConsoleKey Key => ConsoleKey.Enter;
    }

    internal sealed class NextAttackAction : IKeyAction, IUndoable, IRedoable
    {
        public ConsoleKey Key => ConsoleKey.Spacebar;
    }

    internal sealed class SkipToEndAction : IKeyAction, IUndoable, IRedoable
    {
        public ConsoleKey Key => ConsoleKey.Enter;
    }

    internal sealed class NewUnitAction : NamedAction, IActionAvailability
    {
        public UnitType UnitType { get; }
        public int SelectorIndex { get; }
        public override string Name => UnitType.Name;
        public bool IsAvailable { get; }

        public NewUnitAction(UnitType unitType, int selectorIndex, bool available = true)
        {
            UnitType = unitType;
            SelectorIndex = selectorIndex;
            IsAvailable = available;
        }
    }

    internal sealed class DoneAction : NamedAction
    {
        public override string Name => "Done";
    }
}
