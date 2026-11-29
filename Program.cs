namespace FaceRecognition;

/// <summary>Uygulamanın giriş noktası.</summary>
internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();

        Application.ThreadException += (_, e) => BeklenmeyenHata(e.Exception);
        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
        {
            if (e.ExceptionObject is Exception hata)
            {
                BeklenmeyenHata(hata);
            }
        };

        Application.Run(new AnaForm());
    }

    private static void BeklenmeyenHata(Exception hata)
    {
        MessageBox.Show(
            $"Beklenmeyen bir hata oluştu, uygulama çalışmaya devam ediyor.\n\n{hata.Message}",
            "Hata",
            MessageBoxButtons.OK,
            MessageBoxIcon.Warning);
    }
}
