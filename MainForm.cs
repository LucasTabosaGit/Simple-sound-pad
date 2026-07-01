using NAudio.CoreAudioApi;
using NAudio.Wave;

namespace SimpleSoundpad;

public sealed class MainForm : Form
{
    private static readonly string[] VirtualKeywords =
        { "cable", "voicemeeter", "vb-audio", "vb audio", "virtual" };

    private const int VkF1 = 0x70;
    private const int VkF12 = 0x7B;
    private const int VkEscape = 0x1B;

    private sealed record SoundItem(string Path, string Name, string Duration);

    // --- UI ---
    private readonly Label _statusPill = new() { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter, Font = new Font("Segoe UI", 8.5f, FontStyle.Bold) };
    private readonly ComboBox _cmbOutput = new() { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };
    private readonly ComboBox _cmbMic = new() { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };
    private readonly Button _btnStart = new() { Text = "▶ Iniciar", Dock = DockStyle.Fill };
    private readonly TrackBar _trkMic = new() { Minimum = 0, Maximum = 200, Value = 100, TickFrequency = 50, AutoSize = false, Dock = DockStyle.Fill };
    private readonly TrackBar _trkFx = new() { Minimum = 0, Maximum = 200, Value = 100, TickFrequency = 50, AutoSize = false, Dock = DockStyle.Fill };
    private readonly Label _lblMicVol = new() { Text = "100%", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleRight };
    private readonly Label _lblFxVol = new() { Text = "100%", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleRight };
    private readonly TextBox _txtSearch = new() { PlaceholderText = "🔎 Buscar som...", Dock = DockStyle.Fill };
    private readonly CheckBox _chkTop = new() { Text = "📌 No topo", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft };
    private readonly FlowLayoutPanel _soundsPanel = new() { AutoScroll = true, WrapContents = false, FlowDirection = FlowDirection.TopDown, Dock = DockStyle.Fill, BackColor = Color.White, BorderStyle = BorderStyle.FixedSingle, Padding = new Padding(8) };
    private readonly Button _btnAdd = new() { Text = "➕ Adicionar", Dock = DockStyle.Fill, FlatStyle = FlatStyle.System };
    private readonly Button _btnFolder = new() { Text = "📂 Pasta", Dock = DockStyle.Fill, FlatStyle = FlatStyle.System };
    private readonly Button _btnReload = new() { Text = "↻ Recarregar", Dock = DockStyle.Fill, FlatStyle = FlatStyle.System };

    // Barra de reprodução
    private readonly Label _lblNowName = new() { Text = "—", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, AutoEllipsis = true };
    private readonly Label _lblNowTime = new() { Text = "0:00 / 0:00", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleRight, ForeColor = Color.Gray };
    private readonly SeekBar _seek = new() { Dock = DockStyle.Fill };
    private readonly Button _btnPause = new() { Text = "⏸ Pausar", Dock = DockStyle.Fill, FlatStyle = FlatStyle.System };
    private readonly Button _btnStopCur = new() { Text = "⏹ Parar", Dock = DockStyle.Fill, FlatStyle = FlatStyle.System };

    private readonly Label _status = new() { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, ForeColor = Color.DimGray };
    private readonly System.Windows.Forms.Timer _uiTimer = new() { Interval = 60 };

    // --- estado ---
    private readonly List<MMDevice> _renderDevices = new();
    private readonly List<SoundItem> _items = new();
    private readonly List<CachedSound?> _sounds = new();
    private readonly List<SoundRow> _rows = new();

    private SoundpadEngine? _engine;
    private GlobalKeyboardHook? _hook;
    private bool _running;
    private readonly AppSettings _settings;
    private readonly Dictionary<string, Hotkey> _hotkeys;
    private NotifyIcon? _tray;
    private bool _trayHintShown;

    private static readonly Color Accent = Color.FromArgb(76, 175, 80);
    private static readonly Color AccentStop = Color.FromArgb(220, 80, 80);
    private static readonly Color Bg = Color.FromArgb(245, 246, 248);
    private static readonly Color CardBorder = Color.FromArgb(222, 226, 230);
    private static readonly Color SectionFg = Color.FromArgb(110, 116, 124);

    public MainForm()
    {
        _settings = AppSettings.Load();
        _hotkeys = _settings.Hotkeys;

        Text = $"Simple Soundpad v{Application.ProductVersion.Split('+')[0]}";
        ClientSize = new Size(600, 820);
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(540, 700);
        Font = new Font("Segoe UI", 9f);
        BackColor = Bg;
        AllowDrop = true;

        BuildLayout();
        WireEvents();

        LoadDevices();
        ApplySavedSelection();
        _trkMic.Value = Clamp(_settings.MicVolume);
        _trkFx.Value = Clamp(_settings.FxVolume);
        _lblMicVol.Text = _trkMic.Value + "%";
        _lblFxVol.Text = _trkFx.Value + "%";
        _chkTop.Checked = _settings.AlwaysOnTop;
        TopMost = _settings.AlwaysOnTop;

        ScanSoundFiles();
        EnsureHotkeys();
        BuildSoundRows();
        SetRunning(false);
        UpdatePlayback();
        BuildTray();
        _uiTimer.Start();
    }

    private void BuildTray()
    {
        _tray = new NotifyIcon
        {
            Icon = System.Drawing.SystemIcons.Application,
            Visible = true,
            Text = "Simple Soundpad",
        };
        var menu = new ContextMenuStrip();
        menu.Items.Add("Abrir", null, (_, _) => RestoreFromTray());
        menu.Items.Add("Sair", null, (_, _) => Close());
        _tray.ContextMenuStrip = menu;
        _tray.DoubleClick += (_, _) => RestoreFromTray();

        Resize += (_, _) =>
        {
            if (WindowState == FormWindowState.Minimized)
            {
                Hide();
                if (!_trayHintShown)
                {
                    _tray!.ShowBalloonTip(2000, "Simple Soundpad",
                        "Rodando em segundo plano — os atalhos continuam funcionando.",
                        ToolTipIcon.Info);
                    _trayHintShown = true;
                }
            }
        };
    }

    private void RestoreFromTray()
    {
        Show();
        WindowState = FormWindowState.Normal;
        Activate();
    }

    // Primeira execução: verifica se o microfone virtual (VB-CABLE) existe.
    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        if (!HasVirtualCable())
            PromptInstallCable();
    }

    private bool HasVirtualCable()
        => _renderDevices.Any(d => VirtualKeywords.Any(k => d.FriendlyName.ToLowerInvariant().Contains(k)));

    private void PromptInstallCable()
    {
        SetStatus("Microfone virtual (VB-CABLE) não encontrado.", true);
        var r = MessageBox.Show(this,
            "Para o som chegar no seu app de voz/jogo, falta um componente gratuito:\n" +
            "o VB-CABLE (microfone virtual). Instala-se uma vez só.\n\n" +
            "Quer abrir a página de download agora?\n\n" +
            "Depois de instalar (e reiniciar o PC), abra o programa de novo.",
            "Falta instalar o VB-CABLE", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);

        if (r == DialogResult.Yes)
        {
            try
            {
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(
                    "https://vb-audio.com/Cable/") { UseShellExecute = true });
            }
            catch { /* sem navegador? ignora */ }
        }
    }

    private static int Clamp(int v) => Math.Max(0, Math.Min(200, v));

    // ---------- Layout ----------

    private void BuildLayout()
    {
        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            Padding = new Padding(14),
            BackColor = Bg,
        };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        Controls.Add(root);

        void AddRow(Control c, int height, bool fill = false)
        {
            root.RowStyles.Add(fill ? new RowStyle(SizeType.Percent, 100) : new RowStyle(SizeType.Absolute, height));
            c.Margin = new Padding(0, 0, 0, 10);
            root.Controls.Add(c);
        }

        AddRow(BuildHeader(), 40);
        AddRow(MakeCard("DISPOSITIVOS", BuildDevices()), 140);
        AddRow(MakeCard("VOLUMES", BuildVolumes()), 154);
        AddRow(BuildStartButton(), 46);
        AddRow(BuildToolbar(), 32);
        AddRow(_soundsPanel, 0, fill: true);
        AddRow(MakeCard("REPRODUÇÃO", BuildPlayback()), 110);
        AddRow(_status, 22);
    }

    private Control BuildHeader()
    {
        var t = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = Bg };
        t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        t.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 120));

        var title = new Label
        {
            Text = "🎵 Simple Soundpad",
            Font = new Font("Segoe UI", 15f, FontStyle.Bold),
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
        };
        _statusPill.Margin = new Padding(0, 6, 0, 6);
        t.Controls.Add(title, 0, 0);
        t.Controls.Add(_statusPill, 1, 0);
        return t;
    }

    private Control BuildDevices()
    {
        var t = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, BackColor = Color.White };
        t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        t.RowStyles.Add(new RowStyle(SizeType.Absolute, 18));
        t.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
        t.RowStyles.Add(new RowStyle(SizeType.Absolute, 18));
        t.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
        t.Controls.Add(Caption("Saída (microfone virtual):"), 0, 0);
        t.Controls.Add(_cmbOutput, 0, 1);
        t.Controls.Add(Caption("Seu microfone físico:"), 0, 2);
        t.Controls.Add(_cmbMic, 0, 3);
        return t;
    }

    private Control BuildVolumes()
    {
        var t = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 4, BackColor = Color.White };
        t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        t.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 60));
        t.RowStyles.Add(new RowStyle(SizeType.Absolute, 20));
        t.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));
        t.RowStyles.Add(new RowStyle(SizeType.Absolute, 20));
        t.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));

        t.Controls.Add(new Label { Text = "🎤 Microfone", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft }, 0, 0);
        t.Controls.Add(_lblMicVol, 1, 0);
        t.Controls.Add(_trkMic, 0, 1);
        t.SetColumnSpan(_trkMic, 2);

        t.Controls.Add(new Label { Text = "🔊 Efeitos", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft }, 0, 2);
        t.Controls.Add(_lblFxVol, 1, 2);
        t.Controls.Add(_trkFx, 0, 3);
        t.SetColumnSpan(_trkFx, 2);
        return t;
    }

    private Control BuildStartButton()
    {
        _btnStart.FlatStyle = FlatStyle.Flat;
        _btnStart.FlatAppearance.BorderSize = 0;
        _btnStart.ForeColor = Color.White;
        _btnStart.Font = new Font("Segoe UI", 11f, FontStyle.Bold);
        _btnStart.Cursor = Cursors.Hand;
        return _btnStart;
    }

    private Control BuildToolbar()
    {
        var t = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 5, RowCount = 1, BackColor = Bg };
        t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        t.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 92));
        t.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 104));
        t.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 86));
        t.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 104));

        _txtSearch.Margin = new Padding(0, 2, 6, 0);
        foreach (var c in new Control[] { _chkTop, _btnAdd, _btnFolder, _btnReload })
            c.Margin = new Padding(3, 0, 0, 0);

        t.Controls.Add(_txtSearch, 0, 0);
        t.Controls.Add(_chkTop, 1, 0);
        t.Controls.Add(_btnAdd, 2, 0);
        t.Controls.Add(_btnFolder, 3, 0);
        t.Controls.Add(_btnReload, 4, 0);
        return t;
    }

    private Control BuildPlayback()
    {
        var t = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 3, BackColor = Color.White };
        t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        t.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110));
        t.RowStyles.Add(new RowStyle(SizeType.Absolute, 20));
        t.RowStyles.Add(new RowStyle(SizeType.Absolute, 18));
        t.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));

        _lblNowName.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
        t.Controls.Add(_lblNowName, 0, 0);
        t.Controls.Add(_lblNowTime, 1, 0);

        _seek.Margin = new Padding(0, 2, 0, 2);
        t.Controls.Add(_seek, 0, 1);
        t.SetColumnSpan(_seek, 2);

        var buttons = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = Color.White, Margin = new Padding(0, 2, 0, 0) };
        buttons.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110));
        buttons.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 100));
        _btnPause.Margin = new Padding(0, 0, 6, 0);
        buttons.Controls.Add(_btnPause, 0, 0);
        buttons.Controls.Add(_btnStopCur, 1, 0);
        t.Controls.Add(buttons, 0, 2);
        t.SetColumnSpan(buttons, 2);
        return t;
    }

    private Control MakeCard(string title, Control inner)
    {
        var outer = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Padding = new Padding(12, 8, 12, 10) };
        outer.Paint += (s, e) =>
        {
            using var pen = new Pen(CardBorder);
            var r = ((Panel)s!).ClientRectangle;
            e.Graphics.DrawRectangle(pen, 0, 0, r.Width - 1, r.Height - 1);
        };

        var cap = new Label
        {
            Text = title,
            Dock = DockStyle.Top,
            Height = 16,
            ForeColor = SectionFg,
            Font = new Font("Segoe UI", 7.5f, FontStyle.Bold),
            TextAlign = ContentAlignment.MiddleLeft,
        };

        inner.Dock = DockStyle.Fill;
        outer.Controls.Add(inner);
        outer.Controls.Add(cap);
        return outer;
    }

    private static Label Caption(string text) => new()
    {
        Text = text,
        Dock = DockStyle.Fill,
        ForeColor = SectionFg,
        TextAlign = ContentAlignment.MiddleLeft,
    };

    // ---------- Eventos ----------

    private void WireEvents()
    {
        _btnStart.Click += (_, _) => { if (_running) StopEngine(); else StartEngine(); };
        _btnReload.Click += (_, _) => { ScanSoundFiles(); EnsureHotkeys(); BuildSoundRows(); if (_running) DecodeSounds(); };
        _btnFolder.Click += (_, _) => OpenSoundsFolder();
        _btnAdd.Click += (_, _) => AddSoundsDialog();

        _txtSearch.TextChanged += (_, _) => BuildSoundRows();
        _soundsPanel.ClientSizeChanged += (_, _) => UpdateRowWidths();

        _chkTop.CheckedChanged += (_, _) => TopMost = _chkTop.Checked;

        _btnPause.Click += (_, _) => { _engine?.TogglePause(); UpdatePlayback(); };
        _btnStopCur.Click += (_, _) => { _engine?.StopCurrent(); UpdatePlayback(); };
        _seek.Seeked += f => _engine?.SeekCurrent(f);
        _uiTimer.Tick += (_, _) => UpdatePlayback();

        _trkMic.Scroll += (_, _) =>
        {
            _lblMicVol.Text = _trkMic.Value + "%";
            if (_engine != null) _engine.MicVolume = _trkMic.Value / 100f;
        };
        _trkFx.Scroll += (_, _) =>
        {
            _lblFxVol.Text = _trkFx.Value + "%";
            if (_engine != null) _engine.EffectsVolume = _trkFx.Value / 100f;
        };

        DragEnter += (_, e) =>
        {
            if (e.Data?.GetDataPresent(DataFormats.FileDrop) == true)
                e.Effect = DragDropEffects.Copy;
        };
        DragDrop += (_, e) =>
        {
            if (e.Data?.GetData(DataFormats.FileDrop) is string[] files)
                ImportFiles(files);
        };
    }

    private void LoadDevices()
    {
        using MMDeviceEnumerator enumerator = new();
        _renderDevices.Clear();
        _cmbOutput.Items.Clear();
        foreach (MMDevice d in enumerator.EnumerateAudioEndPoints(DataFlow.Render, DeviceState.Active))
        {
            _renderDevices.Add(d);
            _cmbOutput.Items.Add(d.FriendlyName);
        }
        int guess = _renderDevices.FindIndex(d =>
            VirtualKeywords.Any(k => d.FriendlyName.ToLowerInvariant().Contains(k)));
        if (_cmbOutput.Items.Count > 0)
            _cmbOutput.SelectedIndex = guess >= 0 ? guess : 0;

        _cmbMic.Items.Clear();
        for (int i = 0; i < WaveIn.DeviceCount; i++)
            _cmbMic.Items.Add(WaveIn.GetCapabilities(i).ProductName);
        if (_cmbMic.Items.Count > 0)
            _cmbMic.SelectedIndex = 0;
    }

    private void ApplySavedSelection()
    {
        if (!string.IsNullOrEmpty(_settings.OutputDeviceName))
        {
            int i = _cmbOutput.Items.IndexOf(_settings.OutputDeviceName);
            if (i >= 0) _cmbOutput.SelectedIndex = i;
        }
        if (!string.IsNullOrEmpty(_settings.MicDeviceName))
        {
            int i = _cmbMic.Items.IndexOf(_settings.MicDeviceName);
            if (i >= 0) _cmbMic.SelectedIndex = i;
        }
    }

    private static string SoundsFolder()
    {
        string folder = Path.Combine(AppContext.BaseDirectory, "sounds");
        Directory.CreateDirectory(folder);
        return folder;
    }

    private void ScanSoundFiles()
    {
        _items.Clear();
        foreach (string file in Directory
                     .EnumerateFiles(SoundsFolder(), "*.mp3", SearchOption.TopDirectoryOnly)
                     .OrderBy(f => f, StringComparer.OrdinalIgnoreCase))
        {
            string dur = "";
            try { using var r = new AudioFileReader(file); var t = r.TotalTime; dur = $"{(int)t.TotalMinutes}:{t.Seconds:00}"; }
            catch { /* arquivo inválido — mostra sem duração */ }
            _items.Add(new SoundItem(file, Path.GetFileNameWithoutExtension(file), dur));
        }
    }

    private Hotkey HotkeyFor(SoundItem item)
        => _hotkeys.TryGetValue(Path.GetFileName(item.Path), out var hk) ? hk : new Hotkey();

    /// <summary>Dá um atalho padrão (F1..F12 livre) aos sons que ainda não têm.</summary>
    private void EnsureHotkeys()
    {
        var used = new HashSet<string>(_hotkeys.Values.Where(h => !h.IsEmpty).Select(h => h.Signature));
        foreach (var item in _items)
        {
            string key = Path.GetFileName(item.Path);
            if (_hotkeys.ContainsKey(key)) continue;

            Hotkey hk = new();
            for (int f = 0; f < 12; f++)
            {
                var cand = new Hotkey { Vk = 0x70 + f }; // F1..F12
                if (!used.Contains(cand.Signature)) { hk = cand; used.Add(cand.Signature); break; }
            }
            _hotkeys[key] = hk;
        }
    }

    private void EditSoundHotkey(int index)
    {
        if (index < 0 || index >= _items.Count) return;
        var item = _items[index];

        using var dlg = new HotkeyCaptureForm(item.Name);
        if (dlg.ShowDialog(this) != DialogResult.OK || dlg.Result is null) return;

        Hotkey hk = dlg.Result;
        string key = Path.GetFileName(item.Path);

        // Remove o mesmo atalho de qualquer outro som (evita conflito).
        if (!hk.IsEmpty)
        {
            foreach (var kv in _hotkeys
                         .Where(k => k.Key != key && !k.Value.IsEmpty && k.Value.Signature == hk.Signature)
                         .ToList())
            {
                _hotkeys[kv.Key] = new Hotkey();
            }
        }

        _hotkeys[key] = hk;
        _settings.Save();
        BuildSoundRows();
        SetStatus(hk.IsEmpty
            ? $"Atalho removido de “{item.Name}”."
            : $"Atalho de “{item.Name}”: {hk.Display()}", false);
    }

    private int FindSoundByCombo(int vk, bool ctrl, bool alt, bool shift)
    {
        for (int i = 0; i < _items.Count; i++)
        {
            string key = Path.GetFileName(_items[i].Path);
            if (_hotkeys.TryGetValue(key, out var hk) && !hk.IsEmpty && hk.Matches(vk, ctrl, alt, shift))
                return i;
        }
        return -1;
    }

    private int RowWidth() =>
        Math.Max(60, _soundsPanel.ClientSize.Width - _soundsPanel.Padding.Horizontal - 4);

    private void UpdateRowWidths()
    {
        int w = RowWidth();
        foreach (var r in _rows) r.Width = w;
    }

    private void BuildSoundRows()
    {
        string filter = _txtSearch.Text.Trim();
        _soundsPanel.SuspendLayout();
        _soundsPanel.Controls.Clear();
        _rows.Clear();

        if (_items.Count == 0)
        {
            _soundsPanel.Controls.Add(new Label
            {
                Text = "Nenhum .mp3 ainda.\nArraste arquivos aqui ou use ➕ Adicionar.",
                AutoSize = true,
                Margin = new Padding(10),
                ForeColor = Color.DimGray,
            });
            _soundsPanel.ResumeLayout();
            return;
        }

        int rowWidth = RowWidth();
        for (int i = 0; i < _items.Count; i++)
        {
            if (filter.Length > 0 && !_items[i].Name.Contains(filter, StringComparison.OrdinalIgnoreCase))
                continue;

            string display = HotkeyFor(_items[i]).Display();
            var row = new SoundRow(i, display, _items[i].Name, _items[i].Duration) { Width = rowWidth };
            row.Clicked += PlayIndex;
            row.EditHotkey += EditSoundHotkey;
            _rows.Add(row);
            _soundsPanel.Controls.Add(row);
        }
        _soundsPanel.ResumeLayout();
    }

    private bool StartEngine()
    {
        if (_cmbOutput.SelectedIndex < 0) { SetStatus("Escolha a saída.", true); return false; }
        if (_cmbMic.SelectedIndex < 0) { SetStatus("Escolha o microfone.", true); return false; }

        try
        {
            MMDevice outDev = _renderDevices[_cmbOutput.SelectedIndex];
            _engine = new SoundpadEngine(outDev, _cmbMic.SelectedIndex)
            {
                MicVolume = _trkMic.Value / 100f,
                EffectsVolume = _trkFx.Value / 100f,
            };
            _engine.Start();

            _hook = new GlobalKeyboardHook();
            _hook.KeyComboDown += OnHotkey;
            _hook.Start();

            DecodeSounds();
            SetRunning(true);
            SetStatus($"Rodando — saída: {outDev.FriendlyName}", false);
            return true;
        }
        catch (Exception ex)
        {
            StopEngine();
            SetStatus("Erro ao iniciar: " + ex.Message, true);
            MessageBox.Show(ex.Message, "Erro ao iniciar", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return false;
        }
    }

    private void DecodeSounds()
    {
        if (_engine == null) return;
        _sounds.Clear();
        foreach (var item in _items)
        {
            try { _sounds.Add(new CachedSound(item.Path, _engine.MixerFormat)); }
            catch { _sounds.Add(null); }
        }
    }

    private void StopEngine()
    {
        if (_hook != null) { _hook.KeyComboDown -= OnHotkey; _hook.Dispose(); _hook = null; }
        _engine?.Dispose();
        _engine = null;
        _sounds.Clear();
        SetRunning(false);
        SetStatus("Parado.", false);
        UpdatePlayback();
    }

    private void SetRunning(bool running)
    {
        _running = running;
        _btnStart.Text = running ? "⏸ Parar" : "▶ Iniciar";
        _btnStart.BackColor = running ? AccentStop : Accent;
        _cmbOutput.Enabled = !running;
        _cmbMic.Enabled = !running;
        _statusPill.Text = running ? "● Rodando" : "● Parado";
        _statusPill.ForeColor = Color.White;
        _statusPill.BackColor = running ? Accent : Color.Gray;
    }

    private void PlayIndex(int index)
    {
        if (!_running && !StartEngine()) return;

        if (index >= 0 && index < _sounds.Count && _sounds[index] != null)
        {
            _engine!.Play(_sounds[index]!);
            _rows.FirstOrDefault(r => r.Index == index)?.Flash();
            UpdatePlayback();
        }
        else
        {
            SetStatus("Esse som não pôde ser carregado.", true);
        }
    }

    private static string Fmt(TimeSpan t) => $"{(int)t.TotalMinutes}:{t.Seconds:00}";

    private void UpdatePlayback()
    {
        bool has = _engine?.HasCurrent == true;
        _btnPause.Enabled = has;
        _btnStopCur.Enabled = has;

        if (!has)
        {
            _lblNowName.Text = "—";
            _lblNowTime.Text = "0:00 / 0:00";
            if (!_seek.IsDragging) _seek.Fraction = 0;
            _btnPause.Text = "⏸ Pausar";
            return;
        }

        var pos = _engine!.CurrentPosition;
        var dur = _engine.CurrentDuration;
        _lblNowName.Text = _engine.CurrentName ?? "—";
        _lblNowTime.Text = $"{Fmt(pos)} / {Fmt(dur)}";
        _btnPause.Text = _engine.IsPaused ? "▶ Continuar" : "⏸ Pausar";
        if (!_seek.IsDragging)
            _seek.Fraction = dur.TotalSeconds > 0 ? pos.TotalSeconds / dur.TotalSeconds : 0;
    }

    private void OnHotkey(int vk, bool ctrl, bool alt, bool shift)
    {
        if (IsDisposed) return;
        try
        {
            BeginInvoke(() =>
            {
                if (vk == VkEscape && !ctrl && !alt && !shift)
                {
                    _engine?.StopAllEffects();
                    UpdatePlayback();
                    return;
                }
                int idx = FindSoundByCombo(vk, ctrl, alt, shift);
                if (idx >= 0) PlayIndex(idx);
            });
        }
        catch (InvalidOperationException) { /* fechando */ }
    }

    private void OpenSoundsFolder()
    {
        try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(SoundsFolder()) { UseShellExecute = true }); }
        catch { /* ignore */ }
    }

    private void AddSoundsDialog()
    {
        using OpenFileDialog dlg = new()
        {
            Filter = "Áudio MP3 (*.mp3)|*.mp3",
            Multiselect = true,
            Title = "Adicionar sons",
        };
        if (dlg.ShowDialog(this) == DialogResult.OK)
            ImportFiles(dlg.FileNames);
    }

    private void ImportFiles(IEnumerable<string> files)
    {
        int added = 0;
        foreach (string f in files)
        {
            if (!f.EndsWith(".mp3", StringComparison.OrdinalIgnoreCase)) continue;
            try
            {
                string dest = Path.Combine(SoundsFolder(), Path.GetFileName(f));
                if (!File.Exists(dest)) { File.Copy(f, dest); added++; }
            }
            catch { /* ignore */ }
        }
        ScanSoundFiles();
        EnsureHotkeys();
        BuildSoundRows();
        if (_running) DecodeSounds();
        SetStatus(added > 0 ? $"{added} som(ns) adicionado(s)." : "Nenhum novo .mp3 adicionado.", false);
    }

    private void SetStatus(string text, bool error)
    {
        _status.Text = text;
        _status.ForeColor = error ? Color.Firebrick : Color.DimGray;
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        _uiTimer.Stop();
        _settings.OutputDeviceName = _cmbOutput.SelectedItem as string;
        _settings.MicDeviceName = _cmbMic.SelectedItem as string;
        _settings.MicVolume = _trkMic.Value;
        _settings.FxVolume = _trkFx.Value;
        _settings.AlwaysOnTop = _chkTop.Checked;
        _settings.Save();

        StopEngine();
        if (_tray != null) { _tray.Visible = false; _tray.Dispose(); _tray = null; }
        base.OnFormClosing(e);
    }
}
