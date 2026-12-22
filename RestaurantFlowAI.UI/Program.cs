using RestaurantFlowAI.Business;

namespace RestaurantFlowAI.UI;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        ApplicationConfiguration.Initialize();
        if (args.SequenceEqual(["--akademik-gosterimi-hazirla"]))
        {
            new AcademicDemo().Provision(
                Environment.GetEnvironmentVariable("RESTAURANTFLOW_DEMO_ADMIN") ?? "",
                Environment.GetEnvironmentVariable("RESTAURANTFLOW_DEMO_WAITER") ?? "",
                Environment.GetEnvironmentVariable("RESTAURANTFLOW_DEMO_COOK") ?? "");
            return;
        }
        var permanentAccounts = new RoleAccounts();
        if (args.SequenceEqual(["--hesaplari-kur"]))
        {
            Setup(permanentAccounts);
            return;
        }
        var academic = new AcademicDemo();
        bool demo = args.SequenceEqual(["--akademik-gosterim"]) ||
            (args.Length == 0 && !permanentAccounts.IsConfigured && academic.IsAvailable);
        var accounts = demo ? academic.Accounts : permanentAccounts;
        using var icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        while (true)
        {
            RestaurantSession? session;
            using (var roles = new RoleSelectionForm(accounts)
            {
                Text = demo ? "RestaurantFlow AI — Akademik Gösterim" : "RestaurantFlow AI"
            })
            {
                if (roles.ShowDialog() != DialogResult.OK) return;
                session = roles.Session;
            }
            if (session is null) return;
            using (session)
            using (var workspace = new MainForm(session.OpenWorkspace(), session) { Icon = icon })
            {
                workspace.ShowDialog();
                if (!workspace.LogOutRequested) return;
            }
        }
    }

    private static void Setup(RoleAccounts accounts)
    {
        if (accounts.IsConfigured)
        {
            MessageBox.Show("Rol hesapları zaten kuruldu.", "Yerel Hesap Kurulumu", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        using var setup = new EditDialog("Yerel Hesap Kurulumu", "Her rol için en az 12 karakterli farklı bir parola belirleyin.");
        TextBox Field(string name) => setup.Field(name,
            new TextBox { UseSystemPasswordChar = true, MaxLength = 128 });
        var administrator = Field("Yönetici (yonetici)");
        var waiter = Field("Garson (garson)");
        var cook = Field("Aşçı (asci)");
        setup.Submit(null, () =>
        {
            var a = administrator.Text;
            var w = waiter.Text;
            var c = cook.Text;
            return () => accounts.Initialize(a, w, c);
        });
    }
}
