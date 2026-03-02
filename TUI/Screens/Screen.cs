using System;

namespace CockroachGame.TUI.Screens
{
    public abstract class Screen
    {
        public int Width = Console.WindowWidth;
        public int Height = Console.WindowHeight;
        public abstract void Blank();
        public abstract void Draw();
    }
}

