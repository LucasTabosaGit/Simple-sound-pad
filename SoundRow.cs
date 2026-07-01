namespace SimpleSoundpad;

/// <summary>
/// Card de um som na lista. Clicar no card toca o som; o botão ⌨ edita o
/// atalho. Tem realce no hover e um "flash" verde quando o som dispara.
/// </summary>
public sealed class SoundRow : Panel
{
    public int Index { get; }
    public event Action<int>? Clicked;
    public event Action<int>? EditHotkey;

    private readonly Label _badge;
    private readonly Label _name;
    private readonly Label _dur;
    private readonly Label _edit;
    private readonly Label _play;
    private readonly System.Windows.Forms.Timer _flashTimer;

    private static readonly Color ColBase = Color.White;
    private static readonly Color ColHover = Color.FromArgb(238, 244, 255);
    private static readonly Color ColFlash = Color.FromArgb(198, 236, 203);
    private static readonly Color ColBadge = Color.FromArgb(63, 81, 181);
    private static readonly Color ColBadgeOff = Color.FromArgb(170, 170, 170);

    private bool _hover;

    public SoundRow(int index, string hotkeyText, string name, string duration)
    {
        Index = index;
        Height = 46;
        Margin = new Padding(0, 0, 0, 6);
        BackColor = ColBase;
        Cursor = Cursors.Hand;
        BorderStyle = BorderStyle.FixedSingle;

        bool hasKey = hotkeyText != "—" && !string.IsNullOrEmpty(hotkeyText);
        _badge = new Label
        {
            Text = hasKey ? hotkeyText : "—",
            Width = 84,
            Height = 24,
            Top = 10,
            Left = 8,
            TextAlign = ContentAlignment.MiddleCenter,
            ForeColor = Color.White,
            BackColor = hasKey ? ColBadge : ColBadgeOff,
            Font = new Font("Segoe UI", 8f, FontStyle.Bold),
            AutoEllipsis = true,
        };

        _name = new Label
        {
            Text = name,
            Top = 0,
            Left = 100,
            Height = 44,
            TextAlign = ContentAlignment.MiddleLeft,
            Font = new Font("Segoe UI", 10f),
            AutoEllipsis = true,
        };

        _dur = new Label
        {
            Text = duration,
            Width = 50,
            Height = 44,
            Top = 0,
            TextAlign = ContentAlignment.MiddleRight,
            ForeColor = Color.Gray,
            Font = new Font("Segoe UI", 9f),
        };

        _edit = new Label
        {
            Text = "⌨",
            Width = 28,
            Height = 44,
            Top = 0,
            TextAlign = ContentAlignment.MiddleCenter,
            ForeColor = Color.Gray,
            Font = new Font("Segoe UI", 11f),
            Cursor = Cursors.Hand,
        };
        new ToolTip().SetToolTip(_edit, "Trocar o atalho deste som");

        _play = new Label
        {
            Text = "▶",
            Width = 26,
            Height = 44,
            Top = 0,
            TextAlign = ContentAlignment.MiddleCenter,
            ForeColor = ColBadge,
            Font = new Font("Segoe UI", 11f),
        };

        Controls.Add(_badge);
        Controls.Add(_name);
        Controls.Add(_dur);
        Controls.Add(_edit);
        Controls.Add(_play);

        _flashTimer = new System.Windows.Forms.Timer { Interval = 260 };
        _flashTimer.Tick += (_, _) =>
        {
            _flashTimer.Stop();
            BackColor = _hover ? ColHover : ColBase;
        };

        // Toca ao clicar em qualquer parte — exceto no botão de editar atalho.
        foreach (Control c in new Control[] { this, _badge, _name, _dur, _play })
            WirePlay(c);
        WireHover(this);
        foreach (Control c in Controls) WireHover(c);

        _edit.Click += (_, _) => EditHotkey?.Invoke(Index);

        LayoutChildren();
    }

    private void WirePlay(Control c) => c.Click += (_, _) => Clicked?.Invoke(Index);

    private void WireHover(Control c)
    {
        c.MouseEnter += (_, _) => SetHover(true);
        c.MouseLeave += (_, _) => OnMaybeLeave();
    }

    private void SetHover(bool on)
    {
        _hover = on;
        if (!_flashTimer.Enabled)
            BackColor = on ? ColHover : ColBase;
    }

    private void OnMaybeLeave()
    {
        Point p = PointToClient(Cursor.Position);
        if (!ClientRectangle.Contains(p))
            SetHover(false);
    }

    public void Flash()
    {
        BackColor = ColFlash;
        _flashTimer.Stop();
        _flashTimer.Start();
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        LayoutChildren();
    }

    private void LayoutChildren()
    {
        if (_play is null || _edit is null || _dur is null || _name is null) return;

        _play.Left = Width - _play.Width - 8;
        _edit.Left = _play.Left - _edit.Width - 2;
        _dur.Left = _edit.Left - _dur.Width - 4;
        _name.Width = Math.Max(40, _dur.Left - _name.Left - 8);
    }
}
