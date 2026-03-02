using System;
using System.Drawing;
using System.Text;

namespace CockroachGame.TUI.Items
{
    internal class InterfaceItem
    {
        public int X { get; protected set; }
        public int Y { get; protected set; }
        public int Width { get; protected set; }
        public int Height { get; protected set; }

        public virtual void Blank()
        {
            for (int i = 0; i < Height; i++)
            {
                Console.SetCursorPosition(X, Y + i);
                Console.Out.Write(new string(' ', Width));
            }
            Console.Out.Flush();
        }
    }
}

