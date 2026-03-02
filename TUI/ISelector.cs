using System;

namespace CockroachGame.TUI
{
    internal interface ISelector
    {
        public void Draw(int selected = -1);
        public int Length { get; }
        public UIAction this[int index] { get; }
        public int DefaultPosition => 0;
    }
}

