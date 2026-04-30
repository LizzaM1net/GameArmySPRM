namespace CockroachGame.TUI.Items
{
    internal sealed class NamedSelector : InterfaceItem, ISelector
    {
        private NamedAction[] _model = Array.Empty<NamedAction>();
        public NamedAction[] Model
        {
            get => _model;
            set
            {
                _model = value;

                Width = _model.Length == 0 ? 0 : _model.Select(x => x.Name.Length).Max() + 2;
                Height = _model.Length;
                DefaultPosition = _model.Length == 0 ? 0 : Math.Clamp(DefaultPosition, 0, _model.Length - 1);
            }
        }

        public int Length => _model.Length;
        public UIAction this[int index] => _model[index];

        public int DefaultPosition { get; set; }

        public NamedSelector(NamedAction[] model)
        {
            Model = model;
        }

        public NamedSelector() { }

        public void SetPosition(int x, int y)
        {
            X = x;
            Y = y;
        }

        public void Draw(int current = -1)
        {
            for (int i = 0; i < Model.Length; i++)
            {
                if (i == current)
                {
                    Console.SetCursorPosition(X, Y + i);
                    Console.Write($"> {Model[i].Name}");
                }
                else
                {
                    Console.SetCursorPosition(X, Y + i);
                    Console.Write($"  {Model[i].Name}");
                }
            }

            UserInterface.ResetCursor();
        }
    }
}
