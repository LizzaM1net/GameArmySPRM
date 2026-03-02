using System;
namespace CockroachGame.TUI.Items
{
    internal class Frame : InterfaceItem
    {
        public Frame(int width, int height, int x, int y)
        {
            Width = width;
            Height = height;
            X = x;
            Y = y;
        }

        public void Draw()
        {
            if (Width < 2 || Height < 2)
                return; // cannot draw a proper frame

            string top = "╔" + new string('═', Width - 2) + "╗";
            string middle = "║" + new string(' ', Width - 2) + "║";
            string bottom = "╚" + new string('═', Width - 2) + "╝";

            // Draw top
            Console.SetCursorPosition(X, Y);
            Console.Write(top);

            // Draw sides
            for (int i = 1; i < Height - 1; i++)
            {
                Console.SetCursorPosition(X, Y + i);
                Console.Write(middle);
            }

            // Draw bottom
            Console.SetCursorPosition(X, Y + Height - 1);
            Console.Write(bottom);

            Console.Out.Flush();
        }
    }
}

