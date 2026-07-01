namespace SimpleSoundpad;

/// <summary>
/// Janelinha que captura a próxima combinação de teclas para definir
/// o atalho de um som. ESC cancela; Backspace remove o atalho.
/// </summary>
public sealed class HotkeyCaptureForm : Form
{
    public Hotkey? Result { get; private set; }

    public HotkeyCaptureForm(string soundName)
    {
        Text = "Definir atalho";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterParent;
        MaximizeBox = false;
        MinimizeBox = false;
        ClientSize = new Size(380, 130);
        KeyPreview = true;
        BackColor = Color.White;
        Font = new Font("Segoe UI", 9f);

        var info = new Label
        {
            Text = $"Pressione a combinação de teclas para:\n\n“{soundName}”",
            Dock = DockStyle.Top,
            Height = 70,
            TextAlign = ContentAlignment.MiddleCenter,
            Font = new Font("Segoe UI", 10f),
        };
        var hint = new Label
        {
            Text = "ESC = cancelar     •     Backspace = remover atalho",
            Dock = DockStyle.Bottom,
            Height = 40,
            TextAlign = ContentAlignment.MiddleCenter,
            ForeColor = Color.Gray,
        };
        Controls.Add(info);
        Controls.Add(hint);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        e.SuppressKeyPress = true;
        e.Handled = true;

        if (e.KeyCode == Keys.Escape)
        {
            DialogResult = DialogResult.Cancel;
            Close();
            return;
        }

        if (e.KeyCode == Keys.Back)
        {
            Result = new Hotkey(); // vazio = remover
            DialogResult = DialogResult.OK;
            Close();
            return;
        }

        // Ignora quando só um modificador foi pressionado (espera a tecla principal).
        if (e.KeyCode is Keys.ControlKey or Keys.Menu or Keys.ShiftKey or Keys.LWin or Keys.RWin)
            return;

        Result = new Hotkey
        {
            Vk = (int)e.KeyCode,
            Ctrl = e.Control,
            Alt = e.Alt,
            Shift = e.Shift,
        };
        DialogResult = DialogResult.OK;
        Close();
    }
}
