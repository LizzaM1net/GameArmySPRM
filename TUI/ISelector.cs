namespace CockroachGame.TUI
{
    internal interface ISelector
    {
        void Draw();
        void Draw(int current);
        int Length { get; }
        UIAction this[int index] { get; }
        int DefaultPosition { get; set; }
        bool ProcessAction(UIAction action);
        void RegisterKeyActions(UserInterface ui);
    }
}
