using System;

namespace CockroachGame.TUI
{
    public interface IColorTheme
    {
        public string Name { get; }
        public int    ColorCount { get; }
        public string GetForegroundColor(int index);
        public string GetBackgroundColor(int index);
        public string GetColorName(int index);
        public string ResetColor { get; }
        public string WindowColor { get; }

        public string BoldFormat => String.Empty;
        public string DimFormat => String.Empty;
        public string ItalicFormat => String.Empty;
        public string UnderlineFormat => String.Empty;
        public string StrikethroughFormat => String.Empty;
    }

    internal class AnsiColorTheme : IColorTheme
    {
        private struct Color
        {
            public string Name;
            public string Foreground;
            public string Background;
        };

        public string Name => "Ansi";
        public int ColorCount => Colors.Length;

        public string GetForegroundColor(int index)
        {
            return Colors[index].Foreground;
        }

        public string GetBackgroundColor(int index)
        {
            return Colors[index].Background;
        }

        public string GetColorName(int index)
        {
            return Colors[index].Name;
        }

        public string ResetColor => "\x1b[0m";
        public string WindowColor => "";

        private readonly Color[] Colors =
        {
            new Color { Name = "Red", Foreground = "\x1b[91m", Background = "\x1b[101m" },
            new Color { Name = "Green", Foreground = "\x1b[92m", Background = "\x1b[102m" },
            new Color { Name = "Yellow", Foreground = "\x1b[93m", Background = "\x1b[103m" },
            new Color { Name = "Blue", Foreground = "\x1b[94m", Background = "\x1b[103m" },
            new Color { Name = "Violet", Foreground = "\x1b[95m", Background = "\x1b[104m" },
            new Color { Name = "Cyan", Foreground = "\x1b[96m", Background = "\x1b[105m" },
        };
    }

    internal class FullColorTheme : IColorTheme
    {
        public virtual string Name => "Some FullColor theme";

        protected struct Color
        {
            public string Name;
            public int Red;
            public int Green;
            public int Blue;

            public readonly string Foreground => $"\x1b[38;2;{Red};{Green};{Blue}m";
            public readonly string Background => $"\x1b[48;2;{Red};{Green};{Blue}m";
            public readonly string Window => $"\x1b]Ph{Red:X2}{Green:X2}{Blue:X2}";
        };

        public int ColorCount => Colors.Length;

        public string GetForegroundColor(int index)
        {
            return Colors[index].Foreground;
        }

        public string GetBackgroundColor(int index)
        {
            return Colors[index].Background;
        }

        public string GetColorName(int index)
        {
            return Colors[index].Name;
        }

        public string ResetColor => "\x1b[0m" + TextColor.Foreground + BackgroundColor.Background;
        public string WindowColor => BackgroundColor.Window;

        protected virtual Color[] Colors { get; } = Array.Empty<Color>();
        protected virtual Color TextColor { get; }
        protected virtual Color BackgroundColor { get; }

        public string Bold => "\x1b[1m";
        public string Dim => "\x1b[2m";
        public string Italic => "\x1b[3m";
        public string Underline => "\x1b[4m";
        public string Strikethrough => "\x1b[9m";
    }

    internal class TokyoNightTheme : FullColorTheme
    {
        public override string Name => "Tokyo Night";

        protected override Color[] Colors { get; } = new Color[]
        {
            new Color { Name = "Blue",    Red = 0x7a, Green = 0xa2, Blue = 0xf7 },
            new Color { Name = "Green",   Red = 0x9e, Green = 0xce, Blue = 0x6a },
            new Color { Name = "Magenta", Red = 0xbb, Green = 0x9a, Blue = 0xf7 },
            new Color { Name = "Orange",  Red = 0xff, Green = 0x9e, Blue = 0x64 },
            new Color { Name = "Red",     Red = 0xf7, Green = 0x76, Blue = 0x8e },
            new Color { Name = "Yellow",  Red = 0xe0, Green = 0xaf, Blue = 0x68 },
        };

        protected override Color TextColor { get; } = new() { Name = "fg", Red = 0xc0, Green = 0xca, Blue = 0xf5 };
        protected override Color BackgroundColor { get; } = new() { Name = "bg", Red = 0x1a, Green = 0x1b, Blue = 0x2b };
    }

    internal class TokyoDayTheme : FullColorTheme
    {
        public override string Name => "Tokyo Day";

        protected override Color[] Colors { get; } = new Color[]
        {
            new Color { Name = "Blue",    Red = 0x82, Green = 0xaa, Blue = 0xff },
            new Color { Name = "Green",   Red = 0xc3, Green = 0xe8, Blue = 0x8d },
            new Color { Name = "Magenta", Red = 0xc0, Green = 0x99, Blue = 0xff },
            new Color { Name = "Orange",  Red = 0xff, Green = 0x96, Blue = 0x6c },
            new Color { Name = "Red",     Red = 0xff, Green = 0x75, Blue = 0x7f },
            new Color { Name = "Yellow",  Red = 0xff, Green = 0xc7, Blue = 0x77 },
        };

        protected override Color TextColor { get; } = new() { Name = "fg", Red = 0x37, Green = 0x60, Blue = 0x9f };
        protected override Color BackgroundColor { get; } = new() { Name = "bg", Red = 0xf1, Green = 0xf2, Blue = 0xf7 };
    }

    internal class TokyoMoonTheme : FullColorTheme
    {
        public override string Name => "Tokyo Moon";

        protected override Color[] Colors { get; } = new Color[]
        {
            new Color { Name = "Blue",    Red = 0x82, Green = 0xaa, Blue = 0xff },
            new Color { Name = "Green",   Red = 0xc3, Green = 0xe8, Blue = 0x8d },
            new Color { Name = "Magenta", Red = 0xc0, Green = 0x99, Blue = 0xff },
            new Color { Name = "Orange",  Red = 0xff, Green = 0x96, Blue = 0x6c },
            new Color { Name = "Red",     Red = 0xff, Green = 0x75, Blue = 0x7f },
            new Color { Name = "Yellow",  Red = 0xff, Green = 0xc7, Blue = 0x77 },
        };

        protected override Color TextColor { get; } = new() { Name = "fg", Red = 0xc8, Green = 0xd3, Blue = 0xf5 };
        protected override Color BackgroundColor { get; } = new() { Name = "bg", Red = 0x22, Green = 0x24, Blue = 0x36 };
    }

    internal class TokyoStormTheme : FullColorTheme
    {
        public override string Name => "Tokyo Storm";

        protected override Color[] Colors { get; } = new Color[]
        {
            new Color { Name = "Blue",    Red = 0x7a, Green = 0xa2, Blue = 0xf7 },
            new Color { Name = "Green",   Red = 0x9e, Green = 0xce, Blue = 0x6a },
            new Color { Name = "Magenta", Red = 0xbb, Green = 0x9a, Blue = 0xf7 },
            new Color { Name = "Orange",  Red = 0xff, Green = 0x9e, Blue = 0x64 },
            new Color { Name = "Red",     Red = 0xf7, Green = 0x76, Blue = 0x8e },
            new Color { Name = "Yellow",  Red = 0xe0, Green = 0xaf, Blue = 0x68 },
        };

        protected override Color TextColor { get; } = new() { Name = "fg", Red = 0xc0, Green = 0xca, Blue = 0xf5 };
        protected override Color BackgroundColor { get; } = new() { Name = "bg", Red = 0x24, Green = 0x28, Blue = 0x3b };
    }
}

