namespace CockroachGame.TUI.Items
{
    internal sealed class TextView : InterfaceItem
    {
        private string[] _model = Array.Empty<string>();
        public string[] Model
        {
            get => _model;
            set
            {
                _model = value;
                Width = _model.Length == 0 ? 0 : _model.Select(x => x.Length).Max();
                Height = _model.Length;
            }
        }

        public TextView(string[] model)
        {
            Model = model;
        }

        public void SetPosition(int x, int y)
        {
            X = x;
            Y = y;
        }

        public void Draw()
        {
            for (int i = 0; i < Model.Length; i++)
            {
                Console.SetCursorPosition(X, Y + i);
                Console.Write(Model[i]);
            }
        }
    }
}
