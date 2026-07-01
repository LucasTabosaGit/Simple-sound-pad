namespace SimpleSoundpad;

/// <summary>
/// Um atalho de teclado: tecla principal (virtual-key) + modificadores.
/// Usado para disparar um som de qualquer lugar (atalho global).
/// </summary>
public sealed class Hotkey
{
    public int Vk { get; set; }
    public bool Ctrl { get; set; }
    public bool Alt { get; set; }
    public bool Shift { get; set; }

    public bool IsEmpty => Vk == 0;

    public bool Matches(int vk, bool ctrl, bool alt, bool shift)
        => Vk == vk && Ctrl == ctrl && Alt == alt && Shift == shift;

    /// <summary>Assinatura única para detectar conflitos.</summary>
    public string Signature => $"{Vk}|{(Ctrl ? 1 : 0)}|{(Alt ? 1 : 0)}|{(Shift ? 1 : 0)}";

    public string Display()
    {
        if (IsEmpty) return "—";
        var parts = new List<string>(4);
        if (Ctrl) parts.Add("Ctrl");
        if (Alt) parts.Add("Alt");
        if (Shift) parts.Add("Shift");
        parts.Add(KeyName(Vk));
        return string.Join("+", parts);
    }

    private static string KeyName(int vk)
    {
        var k = (Keys)vk;
        string s = k.ToString();

        // D1..D0 -> 1..0
        if (s.Length == 2 && s[0] == 'D' && char.IsDigit(s[1])) return s[1].ToString();
        if (s.StartsWith("NumPad", StringComparison.Ordinal)) return "Num" + s[6..];

        return k switch
        {
            Keys.Space => "Espaço",
            Keys.Oemcomma => ",",
            Keys.OemPeriod => ".",
            Keys.OemQuestion => "/",
            Keys.OemMinus => "-",
            Keys.Oemplus => "+",
            Keys.OemSemicolon => ";",
            Keys.Oemtilde => "~",
            _ => s,
        };
    }
}
