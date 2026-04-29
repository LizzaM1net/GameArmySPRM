using System;

namespace CockroachGame.TUI
{
    public abstract class UIAction { }

    abstract class NamedAction : UIAction
    {
        public abstract string Name { get; }
    }

    class NewGameAction : NamedAction
    {
        public override string Name => "New Game";
    }

    class LoadGameAction : NamedAction
    {
        public override string Name => "Load Game";
    }

    class ExitAction : NamedAction
    {
        public override string Name => "Exit";
    }

    class EscapeAction : UIAction { }

    class ColorAction : UIAction
    {
        public int Color { get; }
        public ColorAction(int color)
        {
            Color = color;
        }
    }

    class ResumeAction : NamedAction
    {
        public override string Name => "Resume";
    }

    class UndoAction : NamedAction
    {
        public override string Name => "Undo";
    }

    class SaveGameAction : NamedAction
    {
        public override string Name => "Save game";
    }

    class ExitGameAction : NamedAction
    {
        public override string Name => "Exit game";
    }

    class LoadSaveAction : NamedAction
    {
        public string Path { get; }
        public override string Name { get; }
        public LoadSaveAction(string name, string path)
        {
            Name = name;
            Path = path;
        }
    }



    // Cockroach part
    class ArmyBuildAction : NamedAction
    {
        public IArmyBuilder Builder { get; }
        public override string Name => Builder.DisplayName;

        public ArmyBuildAction(IArmyBuilder builder) => Builder = builder;
    }

    class NextAttackAction : UIAction { }
    class SkipToEndAction : UIAction { }

    class NewUnitAction : NamedAction
    {
        public UnitType Type;
        public override string Name => Type.Name;

        public NewUnitAction(UnitType unitType) => Type = unitType;
    }

    class DoneAction : NamedAction
    {
        public override string Name => "Done";
    }
}

