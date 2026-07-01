using System.Windows.Forms;

namespace SimpleSoundpad;

public static class Program
{
    private static string LogPath =>
        Path.Combine(AppContext.BaseDirectory, "soundpad-error.log");

    [STAThread]
    public static void Main()
    {
        // Captura qualquer erro de inicialização e grava num arquivo de log,
        // pra diagnosticar quando a janela "não abre".
        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
            WriteLog("UnhandledException", e.ExceptionObject as Exception);
        Application.ThreadException += (_, e) =>
            WriteLog("ThreadException", e.Exception);
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);

        try
        {
            ApplicationConfiguration.Initialize();
            Application.Run(new MainForm());
        }
        catch (Exception ex)
        {
            WriteLog("Startup", ex);
            MessageBox.Show(
                "O Simple Soundpad encontrou um erro ao iniciar:\n\n" + ex.Message +
                "\n\nDetalhes salvos em:\n" + LogPath,
                "Erro", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private static void WriteLog(string where, Exception? ex)
    {
        try
        {
            File.AppendAllText(LogPath,
                $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {where}\n{ex}\n\n");
        }
        catch { /* nada a fazer */ }
    }
}
