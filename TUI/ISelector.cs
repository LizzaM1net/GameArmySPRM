namespace CockroachGame.TUI
{
    internal interface ISelector
    {
        void Draw(int selected = -1);
        int Length { get; }
        UIAction this[int index] { get; }
        int DefaultPosition { get; set; }
    }
}
