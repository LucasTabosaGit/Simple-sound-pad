using System.Text.Json;

namespace SimpleSoundpad;

/// <summary>
/// Configurações simples persistidas em %AppData%\SimpleSoundpad\settings.json
/// para o usuário não reconfigurar dispositivos/volumes toda vez.
/// </summary>
public sealed class AppSettings
{
    public string? OutputDeviceName { get; set; }
    public string? MicDeviceName { get; set; }
    public int MicVolume { get; set; } = 100;
    public int FxVolume { get; set; } = 100;

    /// <summary>Janela sempre por cima das outras.</summary>
    public bool AlwaysOnTop { get; set; }

    /// <summary>Atalho de cada som, por nome de arquivo.</summary>
    public Dictionary<string, Hotkey> Hotkeys { get; set; } = new();

    private static string FilePath
    {
        get
        {
            string dir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "SimpleSoundpad");
            Directory.CreateDirectory(dir);
            return Path.Combine(dir, "settings.json");
        }
    }

    public static AppSettings Load()
    {
        try
        {
            if (File.Exists(FilePath))
            {
                string json = File.ReadAllText(FilePath);
                return JsonSerializer.Deserialize<AppSettings>(json) ?? new AppSettings();
            }
        }
        catch
        {
            // Configuração corrompida -> volta ao padrão.
        }
        return new AppSettings();
    }

    public void Save()
    {
        try
        {
            string json = JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(FilePath, json);
        }
        catch
        {
            // Sem permissão de escrita? Ignora silenciosamente.
        }
    }
}
