#:project ../RestaurantFlowAI.UI/RestaurantFlowAI.UI.csproj
#:property TargetFramework=net10.0-windows
#:property UseWindowsForms=true
#:property PublishAot=false
#:property OutputType=Exe

using System.Diagnostics;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using RestaurantFlowAI.Business;
using RestaurantFlowAI.Data;
using RestaurantFlowAI.Domain;
using RestaurantFlowAI.UI;

internal static class UiSmoke
{
    [STAThread]
    public static void Main(string[] args)
    {
        Application.SetHighDpiMode(args.Contains("--96dpi") ? HighDpiMode.DpiUnaware : HighDpiMode.PerMonitorV2);
        Application.EnableVisualStyles();
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
        Control.CheckForIllegalCrossThreadCalls = true;
        string path = Path.Combine(Path.GetTempPath(), $"RestaurantFlowAI-UI-{Guid.NewGuid():N}.db");
        try
        {
            var connection = new SqliteConnectionStringBuilder { DataSource = path, Pooling = false, ForeignKeys = true };
            RestaurantDbContext Open() => new(new DbContextOptionsBuilder<RestaurantDbContext>()
                .UseSqlite(connection.ToString()).Options);
            var app = new RestaurantServices(Open, new FixedClock());
            app.InitializeDatabase();
            foreach (var table in app.Tables.List()) app.Tables.Delete(table.Id);
            var dashboard = new TestPanel(app.Dashboard);
            using var form = new MainForm(dashboard);
            Exception? failure = null;
            form.Shown += async (_, _) =>
            {
                try { await CheckWindow(form, app, dashboard); }
                catch (Exception ex) { failure = ex; }
                finally { form.Close(); }
            };
            Application.Run(form);
            if (failure != null) throw new Exception("Arayüz denetimi başarısız.", failure);
            Check(form.IsDisposed, "Ana pencere kapanmadı.");
            Console.WriteLine("Arayüz denetimi ve kapanış başarılı.");
        }
        finally { File.Delete(path); }
    }

    private static async Task CheckWindow(MainForm form, RestaurantServices app, TestPanel service)
    {
        Button Button(string name) => (Button)form.Controls.Find(name, true).Single();
        var reload = Button("Reload");
        var panel = (Panel)form.Controls.Find("Dashboard", true).Single();
        var controls = panel.Controls.Cast<Control>().ToArray();
        var message = form.Controls.Cast<Control>().Single(c => c.Text == "Kontrol paneli yükleniyor");
        var timer = Stopwatch.StartNew();
        await Task.Yield();
        await WaitFor(() => reload.Enabled);
        Console.WriteLine($"Ekran {Screen.FromControl(form).Bounds.Size}, DPI {form.DeviceDpi}, ilk okuma {timer.ElapsedMilliseconds} ms.");
        Check(controls.Length == 8 && controls[4].AccessibleDescription!.Split("₺").Length == 8,
            "Özet bölümleri veya yedi günlük seri eksik.");
        Check(panel.Visible && controls[5].AccessibleDescription == "0 boş masa, 0 dolu masa.", "Boş veritabanı gösterilemedi.");
        Check(controls[0].AccessibleName! == "Günlük Ciro, ₺0,00", "Sıfır tutar yanlış.");
        for (int i = 1; i <= 6; i++)
        {
            Button($"Page{i}").PerformClick();
            Check(message.Visible && !panel.Visible && !reload.Visible && message.Text.Contains("henüz hazır değil"),
                $"Sayfa {i} durumu yanlış.");
        }
        Button("Page0").PerformClick();
        Check(panel.Visible && service.Calls == 1, "Gezinti gereksiz okuma yaptı.");

        var tableId = app.Tables.Create(10, 4);
        app.Tables.Create(20, 4);
        app.Products.SetPrice(1, 19.95m);
        int order = app.Orders.Open(tableId, new NewItem(1, 3));
        app.Kitchen.Start(order);
        app.Kitchen.MarkReady(order);
        app.Payments.Pay(order, PaymentMethod.Card);
        app.Orders.Open(tableId, new NewItem(2, 1));
        using var gate = new ManualResetEventSlim();
        service.Gate = gate;
        reload.PerformClick();
        reload.PerformClick();
        Check(!reload.Enabled, "Yenileme düğmesi kilitlenmedi.");
        Button("Page2").PerformClick();
        gate.Set();
        await WaitFor(() => reload.Enabled);
        Check(service.Calls == 2 && !panel.Visible, "İkinci okuma başladı veya sayfa değişti.");
        Button("Page0").PerformClick();
        Check(controls[0].AccessibleName! == "Günlük Ciro, ₺59,85" && controls[2].AccessibleName! == "Aktif Sipariş, 1",
            "Ödenen ve etkin siparişler karıştı.");
        var grids = controls.SelectMany(c => c.Controls.OfType<DataGridView>()).ToArray();
        Check(grids[0].RowCount == 2 && grids[0][3, 0].Value?.ToString() == "Bekliyor"
            && grids[0][4, 1].Value?.ToString() == "₺59,85"
            && grids[1][0, 0].Value?.ToString() == "Türk Kahvesi" && grids[1][1, 0].Value?.ToString() == "3", "Liste içeriği yanlış.");

        form.WindowState = FormWindowState.Normal;
        foreach (var size in new[] { form.MinimumSize, new Size(1366, 768), new Size(1920, 1080) })
        {
            form.Size = size;
            await Task.Delay(60);
            Console.WriteLine($"Pencere {form.Size}, panel {panel.ClientSize}, dikey kaydırma {panel.VerticalScroll.Visible}.");
            Check(!panel.HorizontalScroll.Visible && controls.All(c => c.Width > 0 && c.Height > 0),
                "Yatay taşma veya kayıp bölüm var.");
            Check(controls.Take(4).All(c => c.Top == controls[0].Top && c.Height == controls[0].Height),
                "Gösterge kartları hizalı değil.");
            foreach (var grid in grids)
                foreach (DataGridViewColumn column in grid.Columns)
                    Check(!column.Visible || column.Width >= column.GetPreferredWidth(DataGridViewAutoSizeColumnMode.ColumnHeader, true),
                        $"Sütun başlığı sığmıyor. {column.HeaderText}");
            foreach (var c in controls)
                Check(!controls.Any(other => c != other && c.Bounds.IntersectsWith(other.Bounds)), "Bölümler örtüşüyor.");
            if (panel.VerticalScroll.Visible)
            {
                panel.ScrollControlIntoView(controls[^1]);
                Check(controls[^1].Bottom <= panel.ClientSize.Height, "Son bölüme kaydırılamadı.");
            }
            else Check(controls[0].Top == 0, "Büyütme sonrasında göstergeler görünmüyor.");
        }
        form.WindowState = FormWindowState.Maximized;
        await Task.Delay(60);
        form.WindowState = FormWindowState.Normal;
        foreach (var error in new Exception[] { new InvalidOperationException("Teknik ayrıntı"), new BusinessException("Örnek iş hatası") })
        {
            service.Error = error;
            reload.PerformClick();
            await WaitFor(() => reload.Enabled);
            Check(!panel.Visible && message.Visible && message.AccessibleName!.Contains(
                error is BusinessException ? "Örnek iş hatası" : "İşlem tamamlanamadı") &&
                !message.AccessibleName.Contains("Teknik ayrıntı"), "Hata güvenli gösterilmedi.");
        }
        service.Error = null;
        reload.PerformClick();
        await WaitFor(() => reload.Enabled);
        Check(panel.Visible && app.Orders.History().Count == 1 && app.Orders.Active().Count == 1, "Yenileme sonrası durum yanlış.");
    }

    private static async Task WaitFor(Func<bool> ready)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        while (!ready()) await Task.Delay(10, timeout.Token);
    }

    private static void Check(bool ok, string message)
    {
        if (!ok) throw new InvalidOperationException(message);
    }

    private sealed class FixedClock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(2026, 12, 20, 10, 0, 0, TimeSpan.Zero);
    }

    private sealed class TestPanel(IDashboardService inner) : IDashboardService
    {
        public int Calls;
        public ManualResetEventSlim? Gate;
        public Exception? Error;
        public DashboardDto Get()
        {
            Interlocked.Increment(ref Calls);
            Gate?.Wait(TimeSpan.FromSeconds(5));
            if (Error != null) throw Error;
            return inner.Get();
        }
    }
}
