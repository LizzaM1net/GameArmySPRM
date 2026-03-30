using System;

namespace CockroachGame.TUI
{
    internal abstract class UIAction { }

    internal abstract class NamedAction : UIAction
    {
        public abstract string Name { get; }
    }

    internal class NewGameAction : NamedAction
    {
        public override string Name => "New Game";
    }

    internal class LoadGameAction : NamedAction
    {
        public override string Name => "Load Game";
    }

    internal class ExitAction : NamedAction
    {
        public override string Name => "Exit";
    }

    internal class EscapeAction : UIAction { }

    internal class ColorAction : UIAction
    {
        public int Color { get; }
        public ColorAction(int color)
        {
            Color = color;
        }
    }

    internal class ResumeAction : NamedAction
    {
        public override string Name => "Resume";
    }

    internal class UndoAction : NamedAction
    {
        public override string Name => "Undo";
    }

    internal class SaveGameAction : NamedAction
    {
        public override string Name => "Save game";
    }

    internal class ExitGameAction : NamedAction
    {
        public override string Name => "Exit game";
    }

    internal class LoadSaveAction : NamedAction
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
    internal class ArmyBuildAction : NamedAction
    {
        public IArmyBuilder Builder { get; }
        public override string Name => Builder.DisplayName;

        public ArmyBuildAction(IArmyBuilder builder) => Builder = builder;
    }

    internal class NextAttackAction : UIAction { }
    internal class SkipToEndAction : UIAction { }

    internal class WarriorUnitAction : NamedAction
    {
        public override string Name => "Warrior";
    }

    internal class ArcherUnitAction : NamedAction
    {
        public override string Name => "Archer";
    }
    internal class WizardUnitAction : NamedAction
    {
        public override string Name => "Wizard";
    }
    internal class HealerUnitAction : NamedAction
    {
        public override string Name => "Healer";
    }
    internal class DoneAction : NamedAction
    {
        public override string Name => "Done";
    }
}

