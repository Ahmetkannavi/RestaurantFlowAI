namespace RestaurantFlowAI.UI;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        using var icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        Application.Run(new MainForm { Icon = icon });
    }
}
