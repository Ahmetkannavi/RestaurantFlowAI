#:project ../RestaurantFlowAI.UI/RestaurantFlowAI.UI.csproj
#:property TargetFramework=net10.0-windows
#:property UseWindowsForms=true
#:property PublishAot=false
#:property OutputType=Exe

using System.Security.Cryptography;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using RestaurantFlowAI.Business;
using RestaurantFlowAI.Data;
using RestaurantFlowAI.UI;

internal static class RoleSmoke
{
    [STAThread]
    public static void Main(string[] args)
    {
        Application.SetHighDpiMode(args.Contains("--96dpi") ? HighDpiMode.DpiUnaware : HighDpiMode.PerMonitorV2);
        Application.EnableVisualStyles();
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
        string accountPath = Path.Combine(Path.GetTempPath(), $"RestaurantFlowAI-Roles-{Guid.NewGuid():N}.json");
        string[] secrets = Enum.GetValues<StaffRole>().Select(_ => Convert.ToHexString(RandomNumberGenerator.GetBytes(16))).ToArray();
        var accounts = new RoleAccounts(accountPath);
        accounts.Initialize(secrets[0], secrets[1], secrets[2]);
        RestaurantSession? session = null;
        try
        {
            using var roles = new RoleSelectionForm(accounts);
            roles.Shown += async (_, _) =>
            {
                await Task.Yield();
                var buttons = roles.Controls.OfType<Button>().Where(b => b.Visible).OrderBy(b => b.TabIndex).ToArray();
                var heading = roles.Controls.OfType<Label>().Single(l => l.Text == "Hoş Geldiniz");
                if (roles.Controls.OfType<LinkLabel>().Any() ||
                    !buttons.Select(b => b.Text).SequenceEqual(["Yöneticiyim", "Garsonum", "Aşçıyım"]))
                    throw new Exception("Rol seçimi veya kayıt erişimi yanlış.");
                roles.WindowState = FormWindowState.Normal;
                roles.FormBorderStyle = FormBorderStyle.None;
                foreach (var size in new[] { new Size(1366, 768), new Size(1920, 1080), roles.MinimumSize })
                {
                    roles.ClientSize = size;
                    await Task.Delay(100);
                    var top = buttons[0].Bounds;
                    var left = buttons[1].Bounds;
                    var right = buttons[2].Bounds;
                    Console.WriteLine($"{roles.ClientSize} · {roles.DeviceDpi} DPI");
                    if (roles.ClientSize != size || top.Left != left.Left || top.Right != right.Right ||
                        left.Top != right.Top || left.Size != right.Size || left.Right >= right.Left ||
                        top.Height != roles.LogicalToDeviceUnits(54) || left.Height != roles.LogicalToDeviceUnits(48) ||
                        top.Bottom >= left.Top || Math.Abs(size.Width - top.Left - top.Right) > 1 ||
                        Math.Abs(size.Height - heading.Top - left.Bottom) > 2)
                        throw new Exception("Rol seçimi hizası veya pencere boyutu yanlış.");
                }
                foreach (var (button, title) in new[] { (buttons[1], "Garson Girişi"), (buttons[2], "Aşçı Girişi") })
                {
                    button.PerformClick();
                    if (heading.Text != title || roles.Controls.Find("Password", false).Single() is not TextBox { UseSystemPasswordChar: true, Visible: true })
                        throw new Exception("Rol giriş formu açılmadı.");
                    roles.Controls.OfType<Button>().Single(b => b.Visible && b.Text == "Geri Dön").PerformClick();
                    if (heading.Text != "Hoş Geldiniz" || !button.Focused)
                        throw new Exception("Rol seçimine dönülemedi.");
                }
                buttons[0].PerformClick();
                var secret = (TextBox)roles.Controls.Find("Password", false).Single();
                secret.Text = "gecersiz";
                var submit = roles.Controls.OfType<Button>().Single(b => b.Visible && b.Text == "Giriş Yap");
                submit.PerformClick();
                using var timeout = new CancellationTokenSource(10000);
                while (!submit.Enabled) await Task.Delay(30, timeout.Token);
                if (roles.Session != null || !roles.Controls.OfType<Label>().Any(l => l.Text.Contains("geçersiz")))
                    throw new Exception("Yanlış parola reddedilmedi.");
                secret.Text = secrets[0];
                submit.PerformClick();
            };
            if (roles.ShowDialog() != DialogResult.OK || roles.Session is not { Role: StaffRole.Administrator })
                throw new Exception("Yönetici girişi başarısız.");
            session = roles.Session;
        }
        finally { File.Delete(accountPath); }
        using var signedIn = session;
        string path = Path.Combine(Path.GetTempPath(), $"RestaurantFlowAI-Roles-{Guid.NewGuid():N}.db");
        try
        {
            var cs = new SqliteConnectionStringBuilder { DataSource = path, Pooling = false, ForeignKeys = true };
            var options = new DbContextOptionsBuilder<RestaurantDbContext>().UseSqlite(cs.ToString()).Options;
            var app = new RestaurantServices(() => new RestaurantDbContext(options));
            app.InitializeDatabase();
            using var main = new MainForm(signedIn.OpenWorkspace(() => new RestaurantDbContext(options)), signedIn);
            main.Shown += async (_, _) =>
            {
                using var timeout = new CancellationTokenSource(15000);
                var panel = main.Controls.Find("Dashboard", true).Single();
                while (!panel.Visible) await Task.Delay(40, timeout.Token);
                if (!main.Visible || !main.Text.Contains("Kontrol Paneli")) throw new Exception("Panel açılmadı.");
                main.Close();
            };
            Application.Run(main);
            Console.WriteLine("Yalıtılmış yönetim geçişi tamamlandı.");
        }
        finally { File.Delete(path); }
    }
}
