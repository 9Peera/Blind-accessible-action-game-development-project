using SilentCity.Game;

[assembly: System.Runtime.Versioning.SupportedOSPlatform("windows")]

internal static class Program
{
    [STAThread]
    private static int Main()
    {
        NativeResolver.Register();
        try
        {
            using var app = new GameApp();
            app.Run();
            return 0;
        }
        catch (Exception ex)
        {
            try
            {
                File.WriteAllText(Path.Combine(AppContext.BaseDirectory, "error.log"), ex.ToString());
            }
            catch
            {
                // nothing more we can do
            }
            User32.MessageBoxW(IntPtr.Zero, ex.Message + "\n\n(error.log)", "Silent City", 0x10);
            return 1;
        }
    }
}
