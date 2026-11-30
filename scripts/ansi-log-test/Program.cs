using System;
using System.Collections.Generic;
using System.Linq;

namespace ZevnShell;

// Stub minimal supaya TerminalThemes.Get(null) bisa dipanggil tanpa aplikasi WinUI.
internal sealed class Model
{
    internal bool IsDark => true;
}

internal static class App
{
    internal static Model Model { get; } = new();
}

internal static class Program
{
    private static int _failed;

    private static int Main()
    {
        // Palet Zevn Night: merah #F0616D, hijau #8BD450, biru #5B9CF5.
        Check("SGR 31 + reset", "\u001b[31mERROR\u001b[0m teks",
            [("ERROR", "#F0616D"), (" teks", null)]);
        Check("SGR 90 (abu terang)", "\u001b[90mwaktu\u001b[0m",
            [("waktu", "#4B5563")]);
        Check("SGR 1;34 (bold + biru)", "\u001b[1;34mINFO\u001b[0m",
            [("INFO", "#5B9CF5")]);
        Check("SGR 39 kembali ke bawaan", "\u001b[31mmerah\u001b[39m biasa",
            [("merah", "#F0616D"), (" biasa", null)]);
        Check("256 warna (38;5;208)", "\u001b[38;5;208mjingga\u001b[0m",
            [("jingga", "#FF8700")]);
        Check("RGB (38;2;120;200;255)", "\u001b[38;2;120;200;255mlangit\u001b[0m",
            [("langit", "#78C8FF")]);
        Check("CSI non-SGR dibuang", "\u001b[2Kteks", [("teks", null)]);
        Check("judul OSC dibuang", "\u001b]0;judul\a\u001b[32misi\u001b[0m",
            [("isi", "#8BD450")]);
        Check("tanpa kode = satu potongan", "baris biasa", [("baris biasa", null)]);
        Check("baris kosong = tanpa potongan", "", []);

        Equal("Plain membuang semua kode", "ERROR teks\nINFO siap",
            AnsiLog.Plain("\u001b[31mERROR\u001b[0m teks\n\u001b[32mINFO\u001b[0m siap"));
        Equal("Plain mempertahankan baris kosong", "a\n\nb", AnsiLog.Plain("a\n\nb"));
        Equal("Plain tanpa kode tidak berubah", "halo", AnsiLog.Plain("halo"));

        Level("ERROR di awal", "ERROR pembayaran ditolak", "ERROR");
        Level("ERROR di tengah", "25 Nov 19:04:15 ERROR gateway 502", "ERROR");
        Level("FATAL masuk ERROR", "FATAL tidak bisa membuka port", "ERROR");
        Level("errors bukan ERROR", "ada beberapa errors kecil", "ERROR", false);
        Level("WARN token", "25 Nov 19:04:09 WARN  cache hangat", "WARN");
        Level("WARNING masuk WARN", "WARNING: disk hampir penuh", "WARN");
        Level("warna bukan WARN", "25 Nov 19:04:20 warna 256 (38;5;208)", "WARN", false);
        Level("16 warna bukan WARN", "\u25A0\u25A0\u25A0 16 warna", "WARN", false);

        Console.WriteLine(_failed == 0
            ? "OK: semua tes AnsiLog dan LogFilter lulus"
            : $"GAGAL: {_failed} tes");
        return _failed == 0 ? 0 : 1;
    }

    private static void Check(string name, string line, (string Text, string? Color)[] want)
    {
        var got = AnsiLog.Segments(line).ToArray();
        if (got.Length == want.Length && got.Zip(want).All(p => p.First == p.Second))
        {
            Console.WriteLine($"ok   {name}");
            return;
        }
        _failed++;
        Console.WriteLine($"GAGAL {name}");
        Console.WriteLine($"  harap: {Show(want)}");
        Console.WriteLine($"  dapat: {Show(got)}");
    }

    private static void Equal(string name, string want, string got)
    {
        if (want == got)
        {
            Console.WriteLine($"ok   {name}");
            return;
        }
        _failed++;
        Console.WriteLine($"GAGAL {name}");
        Console.WriteLine($"  harap: {Esc(want)}");
        Console.WriteLine($"  dapat: {Esc(got)}");
    }

    private static void Level(string name, string plain, string level, bool want = true)
    {
        var got = LogFilter.HasLevel(plain, level);
        if (got == want)
        {
            Console.WriteLine($"ok   {name}");
            return;
        }
        _failed++;
        Console.WriteLine($"GAGAL {name}: harap {want}, dapat {got} untuk \"{plain}\" ({level})");
    }

    private static string Show(IEnumerable<(string Text, string? Color)> parts) =>
        "[" + string.Join(", ", parts.Select(p => $"({Esc(p.Text)}, {p.Color ?? "null"})")) + "]";

    private static string Esc(string s) => "\"" + s.Replace("\u001b", "\\u001b").Replace("\n", "\\n") + "\"";
}
