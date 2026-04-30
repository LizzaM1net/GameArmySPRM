namespace CockroachGame.TUI.Items
{
    internal sealed class Frame : InterfaceItem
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
                return;

            string top = "╔" + new string('═', Width - 2) + "╗";
            string middle = "║" + new string(' ', Width - 2) + "║";
            string bottom = "╚" + new string('═', Width - 2) + "╝";

            Console.SetCursorPosition(X, Y);
            Console.Write(top);

            for (int i = 1; i < Height - 1; i++)
            {
                Console.SetCursorPosition(X, Y + i);
                Console.Write(middle);
            }

            Console.SetCursorPosition(X, Y + Height - 1);
            Console.Write(bottom);
        }
    }
}
