namespace CockroachGame.TUI.Screens
{
    internal abstract class Screen
    {
        protected int Width { get; } = Console.WindowWidth;
        protected int Height { get; } = Console.WindowHeight;
        protected readonly UserInterface ui;
        public abstract void Blank();
        public abstract void Draw();
        public abstract bool ProcessAction(UIAction action);

        protected Screen(UserInterface userInterface)
        {
            ui = userInterface;
        }
    }
}
