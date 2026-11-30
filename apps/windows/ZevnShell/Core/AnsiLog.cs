using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace ZevnShell;

/// <summary>
/// Parser kode escape ANSI pada keluaran log: memecah satu baris menjadi potongan
/// berwarna dan membuang kode kontrol lain (gerak kursor, judul jendela) supaya yang
/// terlihat hanya teksnya. Palet 16 warna mengikuti tema terminal yang aktif.
/// </summary>
internal static class AnsiLog
{
    private static readonly string[] Palette = TerminalThemes.Get(null).Ansi;

    /// <summary>Potongan teks beserta warna hex-nya (`null` = warna bawaan log).</summary>
    public static IEnumerable<(string Text, string? Color)> Segments(string line)
    {
        var parts = new List<(string, string?)>();
        var sb = new StringBuilder();
        string? color = null;
        var i = 0;

        void Flush()
        {
            if (sb.Length == 0) return;
            parts.Add((sb.ToString(), color));
            sb.Clear();
        }

        while (i < line.Length)
        {
            if (line[i] != '\u001b')
            {
                sb.Append(line[i]);
                i++;
                continue;
            }

            // ESC [ … huruf: urutan kontrol CSI. Hanya `m` (SGR/warna) yang dipakai.
            if (i + 1 < line.Length && line[i + 1] == '[')
            {
                var j = i + 2;
                while (j < line.Length && !char.IsLetter(line[j])) j++;
                if (j >= line.Length) break;
                if (line[j] == 'm')
                {
                    Flush();
                    color = Sgr(line[(i + 2)..j], color);
                }
                i = j + 1;
                continue;
            }

            // ESC ] … BEL / ESC \ : judul jendela dan sejenisnya — dibuang.
            if (i + 1 < line.Length && line[i + 1] == ']')
            {
                var j = i + 2;
                while (j < line.Length && line[j] != '\a' && !(line[j] == '\u001b' && j + 1 < line.Length && line[j + 1] == '\\')) j++;
                i = j;
                if (i < line.Length && line[i] == '\a') i++;
                else if (i + 1 < line.Length) i += 2;
                else i = line.Length;
                continue;
            }

            // Escape lain (dua karakter): dibuang.
            i += Math.Min(2, line.Length - i);
        }

        Flush();
        return parts;
    }

    /// <summary>Teks tanpa kode escape/warna, untuk ekspor dan pencarian.</summary>
    public static string Plain(string text) =>
        string.Join('\n', text.Split('\n').Select(l => string.Concat(Segments(l).Select(s => s.Text))));

    private static string? Sgr(string args, string? current)
    {
        var codes = args.Length == 0 ? ["0"] : args.Split(';');
        for (var k = 0; k < codes.Length; k++)
        {
            if (!int.TryParse(codes[k], out var n)) continue;
            switch (n)
            {
                case 0 or 39:
                    current = null;
                    break;
                case >= 30 and <= 37:
                    current = Palette[n - 30];
                    break;
                case >= 90 and <= 97:
                    current = Palette[n - 90 + 8];
                    break;
                case 38 when k + 2 < codes.Length && codes[k + 1] == "5" && int.TryParse(codes[k + 2], out var idx):
                    current = Cube(idx);
                    k += 2;
                    break;
                case 38 when k + 4 < codes.Length && codes[k + 1] == "2"
                    && byte.TryParse(codes[k + 2], out var r) && byte.TryParse(codes[k + 3], out var g) && byte.TryParse(codes[k + 4], out var b):
                    current = $"#{r:X2}{g:X2}{b:X2}";
                    k += 4;
                    break;
            }
        }
        return current;
    }

    /// <summary>Warna ANSI 256: 0–15 palet, 16–231 kubus 6×6×6, 232–255 abu-abu.</summary>
    private static string Cube(int n)
    {
        n = Math.Clamp(n, 0, 255);
        if (n < 16) return Palette[n];
        if (n >= 232)
        {
            var v = 8 + (n - 232) * 10;
            return $"#{v:X2}{v:X2}{v:X2}";
        }
        n -= 16;
        static int Level(int v) => v == 0 ? 0 : 55 + v * 40;
        return $"#{Level(n / 36):X2}{Level(n / 6 % 6):X2}{Level(n % 6):X2}";
    }
}
