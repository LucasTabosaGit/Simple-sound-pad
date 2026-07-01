namespace SimpleSoundpad;

/// <summary>
/// Barra de progresso clicável: mostra a posição da reprodução (0..1) e
/// permite clicar/arrastar para pular para outro ponto do áudio.
/// </summary>
public sealed class SeekBar : Panel
{
    private double _fraction;

    /// <summary>Posição atual, de 0.0 a 1.0.</summary>
    public double Fraction
    {
        get => _fraction;
        set { _fraction = Math.Clamp(value, 0, 1); Invalidate(); }
    }

    /// <summary>Disparado quando o usuário clica/arrasta para um novo ponto.</summary>
    public event Action<double>? Seeked;

    /// <summary>Verdadeiro enquanto o usuário está arrastando (para não brigar com o timer).</summary>
    public bool IsDragging { get; private set; }

    private static readonly Color ColTrack = Color.FromArgb(224, 227, 231);
    private static readonly Color ColFill = Color.FromArgb(63, 81, 181);

    public SeekBar()
    {
        Height = 18;
        Cursor = Cursors.Hand;
        DoubleBuffered = true;
        SetStyle(ControlStyles.ResizeRedraw, true);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;

        int h = 6;
        int y = (Height - h) / 2;
        using (var track = new SolidBrush(ColTrack))
            g.FillRectangle(track, 0, y, Width, h);

        int fw = (int)(Width * _fraction);
        using (var fill = new SolidBrush(ColFill))
        {
            g.FillRectangle(fill, 0, y, fw, h);
            int hx = Math.Clamp(fw, 6, Math.Max(6, Width - 6));
            g.FillEllipse(fill, hx - 6, (Height - 12) / 2, 12, 12);
        }
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        IsDragging = true;
        Apply(e.X);
        base.OnMouseDown(e);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        if (IsDragging) Apply(e.X);
        base.OnMouseMove(e);
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        IsDragging = false;
        base.OnMouseUp(e);
    }

    private void Apply(int x)
    {
        double f = Width > 0 ? Math.Clamp((double)x / Width, 0, 1) : 0;
        Fraction = f;
        Seeked?.Invoke(f);
    }
}
