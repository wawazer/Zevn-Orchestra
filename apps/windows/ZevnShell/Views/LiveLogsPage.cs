using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.UI.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Documents;
using Microsoft.UI.Xaml.Media;
using uniffi.zevn_core;

namespace ZevnShell.Views;

/// <summary>
/// Panel log per project: jalankan perintah yang mengikuti log service di server
/// (journalctl, docker logs, tail -F) dan tampilkan keluarannya langsung. Kode warna
/// ANSI dari server ikut ditampilkan, pencarian menyaring baris yang tampil, dan isi
/// buffer bisa diekspor ke berkas.
/// </summary>
internal sealed class LiveLogsPage : PageBase
{
    private readonly LogModel L = App.Model.LiveLogs;
    private readonly ComboBox _host = new() { HorizontalAlignment = HorizontalAlignment.Stretch, Header = "Host" };
    private readonly TextBox _command = Ui.Field("journalctl -u toko -f -n 200 --no-pager", mono: true);
    private readonly TextBox _search = Ui.Field("Cari di log…", width: 220);
    private readonly TextBlock _log;
    private readonly ScrollViewer _logScroll;
    private readonly Border _statusHost = new() { VerticalAlignment = VerticalAlignment.Center };
    private readonly Border _matchHost = new() { VerticalAlignment = VerticalAlignment.Center, Visibility = Visibility.Collapsed };
    private readonly ToggleSwitch _follow = new() { IsOn = true, OnContent = "", OffContent = "", MinWidth = 0 };
    private readonly StackPanel _levelHost = new() { Orientation = Orientation.Horizontal, Spacing = 8, Width = 210 };
    private readonly Button _start;
    private readonly Button _stop;
    private readonly Button _jump;
    private readonly StackPanel _body;
    private readonly UIElement _empty;
    private string _filter = "";
    private string _level = "";
    private string? _shownText;
    private string _shownFilter = "\0";
    private string _shownLevel = "\0";
    private string _matchText = "";
    private string? _shownProjectId;
    private bool _hooked;

    public LiveLogsPage() : base("data")
    {
        _command.Header = "Perintah";
        _start = Ui.Primary("Mulai", G.Play, () => _ = Start());
        _stop = Ui.Secondary("Hentikan", G.Stop, () => _ = Stop());
        var clear = Ui.Secondary("Bersihkan", G.Delete, () => L.Clear());
        var export = Ui.Secondary("Ekspor", G.Export, () => _ = Export());
        ToolTipService.SetToolTip(export, "Simpan seluruh isi buffer ke berkas (tanpa kode warna)");
        _jump = Ui.Secondary("Ke akhir", G.ChevronDown, ScrollToEnd);
        _jump.Visibility = Visibility.Collapsed;
        ToolTipService.SetToolTip(_jump, "Lompat ke baris terbaru dan lanjutkan gulir otomatis");

        _search.HorizontalAlignment = HorizontalAlignment.Right;
        _search.VerticalAlignment = VerticalAlignment.Center;
        ToolTipService.SetToolTip(_search, "Menyaring baris yang tampil; tidak peka huruf besar/kecil");
        _search.TextChanged += (_, _) =>
        {
            _filter = _search.Text.Trim();
            Render();
        };

        _log = new TextBlock
        {
            FontFamily = Theme.MonoFont, FontSize = 11.5, Foreground = Theme.Text,
            IsTextSelectionEnabled = true, TextWrapping = TextWrapping.NoWrap, Text = ""
        };
        _logScroll = new ScrollViewer
        {
            Content = _log, Height = 380, Padding = new Thickness(12),
            Background = Theme.Ink(0.04), CornerRadius = new CornerRadius(8),
            HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto
        };
        _logScroll.ViewChanged += (_, _) => UpdateJump();

        var header = Ui.Header("Live Logs",
            "Ikuti log service di server untuk project aktif — journalctl, docker logs, atau tail -F.",
            export, clear, _stop, _start);

        var quick = Ui.Row(7,
            Ui.Caps("Cepat"),
            Preset("systemd", "journalctl -u toko -f -n 200 --no-pager"),
            Preset("docker", "docker logs -f --tail 200 toko"),
            Preset("berkas", "tail -n 200 -F /var/log/toko.log"));

        var target = Ui.Card(Ui.Col(10,
            Ui.Columns("220,*", 10, _host, _command),
            quick,
            Ui.Secondary("Perintah dijalankan di server dengan akun host ini. Host dan perintah disimpan di project, jadi ikut tersinkron ke perangkat lain.", 11.5, true)), 14);

        var logHead = Ui.Columns("Auto,Auto,*,Auto,Auto,Auto,Auto", 10,
            Ui.Caps("Keluaran"), _levelHost, _matchHost, _search, _jump,
            Ui.Text("Ikuti", 11.5, fg: Theme.Text2), _follow);
        _matchHost.HorizontalAlignment = HorizontalAlignment.Left;
        BuildLevel();
        var logCard = Ui.Card(Ui.Col(8, logHead, Ui.Divider(), _logScroll), 12);

        _body = Ui.Col(18, header, target, logCard);
        _empty = Ui.Scroll(Ui.Col(22,
            Ui.EmptyState(G.Terminal, "Belum ada project aktif",
                "Live Logs mengikuti log service milik satu project. Aktifkan project dulu, lalu pilih host dan perintah lognya.",
                Ui.Primary("Buka Projects", G.Apps, () => M.Navigate(Section.Projects)))));
        _empty.Visibility = Visibility.Collapsed;

        Children.Add(_body);
        Children.Add(_empty);

        Loaded += (_, _) => Hook(true);
        Unloaded += (_, _) => Hook(false);
        Render();
    }

    protected override void Render()
    {
        var p = M.ActiveProject;
        if (p == null && _shownProjectId != null)
        {
            var busy = L.Busy;
            _shownProjectId = null;
            if (busy) { _ = L.StopAsync(); L.Clear(); }
        }
        _empty.Visibility = p == null ? Visibility.Visible : Visibility.Collapsed;
        _body.Visibility = p == null ? Visibility.Collapsed : Visibility.Visible;
        if (p != null && p.Id != _shownProjectId)
        {
            // Log milik project lama tidak boleh terus berjalan di konteks baru.
            var switched = _shownProjectId != null;
            _shownProjectId = p.Id;
            if (switched && L.Busy) { _ = L.StopAsync(); L.Clear(); }
            FillHosts(p);
            _command.Text = p.LogCommand ?? "";
        }
        UpdateStatus();

        var lines = L.Lines;
        var text = string.Join('\n', lines);
        if (text != _shownText || _filter != _shownFilter || _level != _shownLevel)
        {
            // Posisi dibaca sebelum isi baru masuk: gulir otomatis hanya berlanjut
            // bila pengguna memang sedang di dasar, bukan sedang membaca ke atas.
            var atBottom = AtBottom();
            _shownText = text;
            _shownFilter = _filter;
            _shownLevel = _level;
            Paint(lines, text);
            if (_follow.IsOn && atBottom && text.Length > 0) ScrollToEnd();
        }
    }

    /// <summary>
    /// Isi panel log: jalur cepat untuk log tanpa warna (satu teks biasa), atau baris
    /// dipecah per potongan warna ANSI. Pencarian menyaring baris dan menandai yang cocok.
    /// </summary>
    private void Paint(string[] lines, string text)
    {
        var q = _filter;
        var level = _level;
        if (q.Length == 0 && level.Length == 0 && !lines.Any(l => l.Contains('\u001b')))
        {
            _log.Text = lines.Length == 0 ? "Menunggu keluaran…" : text;
            _log.Foreground = lines.Length == 0 ? Theme.Text3 : Theme.Text;
            ShowMatches(0, false);
            return;
        }

        _log.Inlines.Clear();
        _log.Foreground = Theme.Text;
        var shown = 0;
        foreach (var raw in lines)
        {
            // Parse sekali per baris: potongan dipakai untuk warna, teks gabungannya
            // untuk filter tingkat dan pencarian.
            var segs = AnsiLog.Segments(raw).ToList();
            var plain = string.Concat(segs.Select(s => s.Text));
            if (level.Length > 0 && !LogFilter.HasLevel(plain, level)) continue;
            if (q.Length > 0 && plain.IndexOf(q, StringComparison.OrdinalIgnoreCase) < 0) continue;
            if (shown > 0) _log.Inlines.Add(new Run { Text = "\n" });
            shown++;
            foreach (var (part, color) in segs)
                AddRuns(part, color, q);
        }
        if (shown == 0)
        {
            var message = lines.Length == 0
                ? "Menunggu keluaran…"
                : q.Length > 0
                    ? (level.Length > 0
                        ? $"Tidak ada baris {level} yang cocok dengan “{q}”"
                        : $"Tidak ada baris yang cocok dengan “{q}”")
                    : $"Tidak ada baris {level}";
            _log.Inlines.Add(new Run { Text = message, Foreground = Theme.Text3 });
        }
        ShowMatches(shown, q.Length > 0 || level.Length > 0);
    }

    /// <summary>Satu potongan teks; bagian yang cocok dengan pencarian diberi aksen.</summary>
    private void AddRuns(string text, string? color, string q)
    {
        if (text.Length == 0) return;
        if (q.Length == 0)
        {
            _log.Inlines.Add(Tinted(text, color));
            return;
        }
        var at = 0;
        while (true)
        {
            var hit = text.IndexOf(q, at, StringComparison.OrdinalIgnoreCase);
            if (hit < 0) break;
            if (hit > at) _log.Inlines.Add(Tinted(text[at..hit], color));
            _log.Inlines.Add(new Run
            {
                Text = text.Substring(hit, q.Length),
                Foreground = Theme.AccentBrush,
                FontWeight = FontWeights.SemiBold
            });
            at = hit + q.Length;
        }
        if (at < text.Length) _log.Inlines.Add(Tinted(text[at..], color));
    }

    /// <summary>
    /// Teks dengan warna ANSI; tanpa warna, Run dibiarkan tanpa Foreground supaya
    /// mewarisi warna panel (Foreground null jatuh ke hitam dan tak terlihat di tema gelap).
    /// </summary>
    private static Run Tinted(string text, string? color) =>
        color == null ? new Run { Text = text } : new Run { Text = text, Foreground = Theme.Brush(color) };

    private void ShowMatches(int count, bool visible)
    {
        _matchHost.Visibility = visible ? Visibility.Visible : Visibility.Collapsed;
        if (!visible) return;
        var label = count == 1 ? "1 baris cocok" : $"{count} baris cocok";
        if (label == _matchText) return;
        _matchText = label;
        _matchHost.Child = Ui.Badge(label, Theme.Accent2);
    }

    private void FillHosts(Project p)
    {
        var pick = p.LogHostId ?? p.DeployHostId ?? p.HostIds.FirstOrDefault();
        _host.Items.Clear();
        foreach (var h in M.Hosts.Where(h => p.HostIds.Contains(h.Id)))
            _host.Items.Add(new ComboBoxItem { Content = h.Title(), Tag = h.Id });
        _host.SelectedItem = _host.Items.OfType<ComboBoxItem>().FirstOrDefault(i => (string)i.Tag == pick)
            ?? (_host.Items.Count > 0 ? _host.Items[0] : null);
        _host.IsEnabled = _host.Items.Count > 0;
    }

    private void UpdateStatus()
    {
        (string text, string color) = L.State switch
        {
            LogModel.Status.Connecting => ("Menghubungkan…", Theme.Orange),
            LogModel.Status.Running => ("Mengikuti", Theme.Accent),
            LogModel.Status.Ended => (L.ExitCode is > 0 ? $"Berhenti ({L.ExitCode})" : "Berhenti", "#94A3B8"),
            LogModel.Status.Failed => ("Gagal", Theme.Red),
            _ => ("Siap", "#94A3B8"),
        };
        _statusHost.Child = Ui.Badge(text, color);
        ToolTipService.SetToolTip(_statusHost, L.Error ?? text);
        _start.IsEnabled = !L.Busy && M.ActiveProject != null;
        _stop.IsEnabled = L.Busy;
    }

    /// <summary>Simpan seluruh buffer ke berkas pilihan pengguna, tanpa kode warna.</summary>
    private async Task Export()
    {
        var lines = L.Lines;
        if (lines.Length == 0)
        {
            M.Flash("Belum ada log untuk diekspor");
            return;
        }
        var name = (M.ActiveProject?.Name ?? "zevn").Trim();
        var picker = new Windows.Storage.Pickers.FileSavePicker
        {
            SuggestedFileName = $"log-{Slug(name)}-{DateTime.Now:yyyyMMdd-HHmm}"
        };
        WinRT.Interop.InitializeWithWindow.Initialize(picker, App.Window!.Hwnd);
        picker.FileTypeChoices.Add("Berkas log", [".log"]);
        picker.FileTypeChoices.Add("Teks", [".txt"]);
        var f = await picker.PickSaveFileAsync();
        if (f == null) return;
        await File.WriteAllTextAsync(f.Path, AnsiLog.Plain(string.Join('\n', lines)) + "\n");
        M.Flash($"Log disimpan ke {f.Name}");
    }

    private static string Slug(string name)
    {
        var s = string.Concat(name.ToLowerInvariant().Select(c => char.IsLetterOrDigit(c) ? c : '-')).Trim('-');
        return s.Length == 0 ? "zevn" : s;
    }

    private async Task Start()
    {
        var p = M.ActiveProject;
        if (p == null) return;
        if ((_host.SelectedItem as ComboBoxItem)?.Tag is not string hostId)
        {
            M.Flash("Pilih host dulu");
            return;
        }
        if (M.SshTarget(hostId) is not { } target)
        {
            M.Flash("Host untuk log tidak ditemukan");
            return;
        }
        var command = _command.Text.Trim();
        if (command.Length == 0)
        {
            M.Flash("Perintah log belum diisi");
            return;
        }
        M.Save(p with { LogHostId = hostId, LogCommand = command });
        _shownProjectId = p.Id;
        await L.StartAsync(target, command);
    }

    private async Task Stop() => await L.StopAsync();

    /// <summary>Segmen tingkat log; klik ulang segmen aktif tidak mengubah apa pun.</summary>
    private void BuildLevel()
    {
        _levelHost.Children.Clear();
        _levelHost.Children.Add(Ui.Segmented(["Semua", "ERROR", "WARN"],
            _level == "ERROR" ? 1 : _level == "WARN" ? 2 : 0,
            i =>
            {
                var next = i switch { 1 => "ERROR", 2 => "WARN", _ => "" };
                if (next == _level) return;
                _level = next;
                BuildLevel();
                Render();
            }));
    }

    private bool AtBottom() =>
        _logScroll.ScrollableHeight <= 0 ||
        _logScroll.VerticalOffset >= _logScroll.ScrollableHeight - 4;

    private void ScrollToEnd() => _logScroll.ChangeView(null, double.MaxValue, null, true);

    /// <summary>Tombol "Ke akhir" hanya muncul saat tampilan tidak berada di dasar.</summary>
    private void UpdateJump() =>
        _jump.Visibility = AtBottom() ? Visibility.Collapsed : Visibility.Visible;


    private Button Preset(string label, string command)
    {
        var b = Ui.Secondary(label, null, () => _command.Text = command);
        b.Padding = new Thickness(8, 3, 8, 3);
        return b;
    }

    private void Hook(bool on)
    {
        if (on == _hooked) return;
        _hooked = on;
        if (on) L.Changed += OnLog; else L.Changed -= OnLog;
    }

    private void OnLog() => Render();
}
