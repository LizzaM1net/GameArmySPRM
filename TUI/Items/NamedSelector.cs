namespace CockroachGame.TUI.Items
{
    internal sealed class NamedSelector : InterfaceItem, ISelector
    {
        private NamedAction[] _model = Array.Empty<NamedAction>();
        private int _selectedIndex;
        private Action<UIAction>? _onConfirm;

        public NamedAction[] Model
        {
            get => _model;
            set
            {
                _model = value;
                Width = _model.Length == 0 ? 0 : _model.Select(x => x.Name.Length).Max() + 2;
                Height = _model.Length;
                _selectedIndex = _model.Length == 0 ? 0 : Math.Clamp(_selectedIndex, 0, _model.Length - 1);
            }
        }

        public int Length => _model.Length;
        public UIAction this[int index] => _model[index];

        public int DefaultPosition
        {
            get => _selectedIndex;
            set => _selectedIndex = _model.Length == 0 ? 0 : Math.Clamp(value, 0, _model.Length - 1);
        }

        public NamedSelector(NamedAction[] model)
        {
            Model = model;
        }

        public NamedSelector() { }

        public void Attach(Action<UIAction> onConfirm)
        {
            _onConfirm = onConfirm;
        }

        public void RegisterKeyActions(UserInterface ui)
        {
            ui.RegisterKeyAction(new NavigateUpAction());
            ui.RegisterKeyAction(new NavigateDownAction());
            ui.RegisterKeyAction(new ConfirmAction());
        }

        public bool ProcessAction(UIAction action)
        {
            switch (action)
            {
                case NavigateUpAction:
                    if (_selectedIndex > 0)
                        Draw(--_selectedIndex);
                    else
                        Console.Write("\a");
                    return true;

                case NavigateDownAction:
                    if (_selectedIndex < Length - 1)
                        Draw(++_selectedIndex);
                    else
                        Console.Write("\a");
                    return true;

                case ConfirmAction when Length > 0:
                    UIAction selected = _model[_selectedIndex];
                    Draw(-1);
                    _onConfirm?.Invoke(selected);
                    return true;

                default:
                    return false;
            }
        }

        public void SetPosition(int x, int y)
        {
            X = x;
            Y = y;
        }

        public void Draw()
        {
            Draw(_selectedIndex);
        }

        public void Draw(int current)
        {
            for (int i = 0; i < Model.Length; i++)
            {
                Console.SetCursorPosition(X, Y + i);
                string prefix = i == current ? "> " : "  ";

                if (!Model[i].IsAvailable)
                    Console.Write($"\x1b[2m{prefix}{Model[i].Name}\x1b[22m");
                else
                    Console.Write($"{prefix}{Model[i].Name}");
            }

            UserInterface.ResetCursor();
        }
    }
}
