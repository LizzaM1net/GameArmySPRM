namespace CockroachGame.TUI
{
    public interface IColorTheme
    {
        string Name { get; }
        int ColorCount { get; }
        string GetForegroundColor(int index);
        string GetBackgroundColor(int index);
        string GetColorName(int index);
        string ResetColor { get; }
        string WindowColor { get; }
        string BoldFormat { get; }
        string DimFormat { get; }
        string ItalicFormat { get; }
        string UnderlineFormat { get; }
        string StrikethroughFormat { get; }
    }

    internal sealed class AnsiColorTheme : IColorTheme
    {
        private readonly record struct ColorEntry(string Name, string Foreground, string Background);

        private static readonly ColorEntry[] Colors =
        {
            new("Red", "\x1b[91m", "\x1b[101m"),
            new("Green", "\x1b[92m", "\x1b[102m"),
            new("Yellow", "\x1b[93m", "\x1b[103m"),
            new("Blue", "\x1b[94m", "\x1b[104m"),
            new("Violet", "\x1b[95m", "\x1b[105m"),
            new("Cyan", "\x1b[96m", "\x1b[106m")
        };

        public string Name => "Ansi";
        public int ColorCount => Colors.Length;
        public string ResetColor => "\x1b[0m";
        public string WindowColor => string.Empty;
        public string BoldFormat => "\x1b[1m";
        public string DimFormat => "\x1b[2m";
        public string ItalicFormat => "\x1b[3m";
        public string UnderlineFormat => "\x1b[4m";
        public string StrikethroughFormat => "\x1b[9m";

        public string GetForegroundColor(int index) => Colors[index].Foreground;

        public string GetBackgroundColor(int index) => Colors[index].Background;

        public string GetColorName(int index) => Colors[index].Name;
    }

    internal abstract class FullColorTheme : IColorTheme
    {
        protected readonly record struct ColorEntry(string Name, int Red, int Green, int Blue)
        {
            public string Foreground => $"\x1b[38;2;{Red};{Green};{Blue}m";
            public string Background => $"\x1b[48;2;{Red};{Green};{Blue}m";
            public string Window => $"\x1b]Ph{Red:X2}{Green:X2}{Blue:X2}";
        }

        protected abstract ColorEntry[] Colors { get; }
        protected abstract ColorEntry TextColor { get; }
        protected abstract ColorEntry BackgroundColor { get; }

        public abstract string Name { get; }
        public int ColorCount => Colors.Length;
        public string ResetColor => "\x1b[0m" + TextColor.Foreground + BackgroundColor.Background;
        public string WindowColor => BackgroundColor.Window;
        public string BoldFormat => "\x1b[1m";
        public string DimFormat => "\x1b[2m";
        public string ItalicFormat => "\x1b[3m";
        public string UnderlineFormat => "\x1b[4m";
        public string StrikethroughFormat => "\x1b[9m";

        public string GetForegroundColor(int index) => Colors[index].Foreground;

        public string GetBackgroundColor(int index) => Colors[index].Background;

        public string GetColorName(int index) => Colors[index].Name;
    }

    internal sealed class TokyoNightTheme : FullColorTheme
    {
        private static readonly ColorEntry[] Palette =
        {
            new("Blue", 0x7a, 0xa2, 0xf7),
            new("Green", 0x9e, 0xce, 0x6a),
            new("Magenta", 0xbb, 0x9a, 0xf7),
            new("Orange", 0xff, 0x9e, 0x64),
            new("Red", 0xf7, 0x76, 0x8e),
            new("Yellow", 0xe0, 0xaf, 0x68)
        };

        public override string Name => "Tokyo Night";
        protected override ColorEntry[] Colors => Palette;
        protected override ColorEntry TextColor => new("fg", 0xc0, 0xca, 0xf5);
        protected override ColorEntry BackgroundColor => new("bg", 0x1a, 0x1b, 0x2b);
    }

    internal sealed class TokyoDayTheme : FullColorTheme
    {
        private static readonly ColorEntry[] Palette =
        {
            new("Blue", 0x82, 0xaa, 0xff),
            new("Green", 0xc3, 0xe8, 0x8d),
            new("Magenta", 0xc0, 0x99, 0xff),
            new("Orange", 0xff, 0x96, 0x6c),
            new("Red", 0xff, 0x75, 0x7f),
            new("Yellow", 0xff, 0xc7, 0x77)
        };

        public override string Name => "Tokyo Day";
        protected override ColorEntry[] Colors => Palette;
        protected override ColorEntry TextColor => new("fg", 0x37, 0x60, 0x9f);
        protected override ColorEntry BackgroundColor => new("bg", 0xf1, 0xf2, 0xf7);
    }

    internal sealed class TokyoMoonTheme : FullColorTheme
    {
        private static readonly ColorEntry[] Palette =
        {
            new("Blue", 0x82, 0xaa, 0xff),
            new("Green", 0xc3, 0xe8, 0x8d),
            new("Magenta", 0xc0, 0x99, 0xff),
            new("Orange", 0xff, 0x96, 0x6c),
            new("Red", 0xff, 0x75, 0x7f),
            new("Yellow", 0xff, 0xc7, 0x77)
        };

        public override string Name => "Tokyo Moon";
        protected override ColorEntry[] Colors => Palette;
        protected override ColorEntry TextColor => new("fg", 0xc8, 0xd3, 0xf5);
        protected override ColorEntry BackgroundColor => new("bg", 0x22, 0x24, 0x36);
    }

    internal sealed class TokyoStormTheme : FullColorTheme
    {
        private static readonly ColorEntry[] Palette =
        {
            new("Blue", 0x7a, 0xa2, 0xf7),
            new("Green", 0x9e, 0xce, 0x6a),
            new("Magenta", 0xbb, 0x9a, 0xf7),
            new("Orange", 0xff, 0x9e, 0x64),
            new("Red", 0xf7, 0x76, 0x8e),
            new("Yellow", 0xe0, 0xaf, 0x68)
        };

        public override string Name => "Tokyo Storm";
        protected override ColorEntry[] Colors => Palette;
        protected override ColorEntry TextColor => new("fg", 0xc0, 0xca, 0xf5);
        protected override ColorEntry BackgroundColor => new("bg", 0x24, 0x28, 0x3b);
    }
}
