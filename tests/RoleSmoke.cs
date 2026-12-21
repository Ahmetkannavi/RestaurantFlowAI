#:project ../RestaurantFlowAI.UI/RestaurantFlowAI.UI.csproj
#:property TargetFramework=net10.0-windows
#:property UseWindowsForms=true
#:property PublishAot=false
#:property OutputType=Exe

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
        bool manual = args.Contains("--preview");
        using var roles = new RoleSelectionForm();
        if (!manual) roles.Shown += async (_, _) =>
        {
            await Task.Yield();
            var buttons = roles.Controls.OfType<Button>().Where(b => b.Visible).OrderBy(b => b.TabIndex).ToArray();
            var registration = roles.Controls.OfType<LinkLabel>().Single();
            var heading = roles.Controls.OfType<Label>().Single(l => l.Text == "Hoş Geldiniz");
            if (roles.Text != "RestaurantFlow AI" || !registration.Visible ||
                !buttons.Select(b => b.Text).SequenceEqual(["Yöneticiyim", "Garsonum", "Aşçıyım"]) ||
                buttons.Any(b => !b.Visible || !b.Enabled || !b.TabStop) ||
                buttons.Skip(1).Any(b => b.DialogResult != DialogResult.None))
                throw new Exception("Rol düğmeleri beklenen durumda değil.");
            roles.WindowState = FormWindowState.Normal;
            roles.FormBorderStyle = FormBorderStyle.None;
            roles.MaximumSize = new Size(3000, 1800);
            foreach (var size in new Size[] { new(1366,768), new(1920,1080), roles.MinimumSize })
            {
                roles.ClientSize = size;
                await Task.Delay(150);
                var top = buttons[0].Bounds;
                var left = buttons[1].Bounds;
                var right = buttons[2].Bounds;
                Console.WriteLine($"{roles.ClientSize} {roles.DeviceDpi} DPI {top} {left} {right}");
                if (roles.ClientSize != size || top.Left != left.Left || top.Right != right.Right ||
                    left.Top != right.Top || left.Size != right.Size || left.Right >= right.Left ||
                    top.Height != roles.LogicalToDeviceUnits(54) || left.Height != roles.LogicalToDeviceUnits(48) ||
                    top.Bottom >= left.Top || Math.Abs(size.Width - top.Left - top.Right) > 1 ||
                    Math.Abs(size.Height - heading.Top - roles.Controls.OfType<Label>().Single(l => l.Text.StartsWith("Henüz")).Bottom) > 2)
                    throw new Exception("Rol seçimi hizası veya pencere boyutu yanlış.");
            }
            foreach (var (button, title) in new[] { (buttons[1], "Garson Girişi"), (buttons[2], "Aşçı Girişi"), (buttons[0], "Yönetici Girişi") })
            {
                button.PerformClick();
                if (heading.Text != title || registration.Visible || buttons.Any(b => b.Visible) ||
                    roles.Controls.OfType<Button>().Any(b => b.Visible && b.DialogResult == DialogResult.OK) != (button == buttons[0]))
                    throw new Exception("Rol ekranına geçiş başarısız.");
                roles.Controls.OfType<Button>().Single(b => b.Visible && b.Text == "Geri Dön").PerformClick();
                if (heading.Text != "Hoş Geldiniz" || !registration.Visible || !button.Focused)
                    throw new Exception("Ana ekrana veya klavye odağına dönülemedi.");
            }
            buttons[0].PerformClick();
            roles.Controls.OfType<Button>().Single(b => b.Visible && b.DialogResult == DialogResult.OK).PerformClick();
        };
        if (roles.ShowDialog() != DialogResult.OK)
        {
            if (manual) return;
            throw new Exception("Yönetici geçişi başarısız.");
        }

        string path = Path.Combine(Path.GetTempPath(), $"RestaurantFlowAI-Roles-{Guid.NewGuid():N}.db");
        try
        {
            var cs = new SqliteConnectionStringBuilder { DataSource = path, Pooling = false, ForeignKeys = true };
            var options = new DbContextOptionsBuilder<RestaurantDbContext>().UseSqlite(cs.ToString()).Options;
            var app = new RestaurantServices(() => new RestaurantDbContext(options));
            app.InitializeDatabase();
            using var main = new MainForm(app);
            if (!manual) main.Shown += async (_, _) =>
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
