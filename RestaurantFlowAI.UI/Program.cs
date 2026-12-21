namespace RestaurantFlowAI.UI;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        using (var roles = new RoleSelectionForm())
            if (roles.ShowDialog() != DialogResult.OK) return;

        using var icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        Application.Run(new MainForm { Icon = icon });
    }
}
