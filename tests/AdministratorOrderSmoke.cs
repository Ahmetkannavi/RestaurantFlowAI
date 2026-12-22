#:project ../RestaurantFlowAI.UI/RestaurantFlowAI.UI.csproj
#:property TargetFramework=net10.0-windows
#:property UseWindowsForms=true
#:property PublishAot=false
#:property OutputType=Exe
#:property AssemblyName=OperationsSmoke

using System.Globalization;
using System.Reflection;
using Microsoft.EntityFrameworkCore;
using RestaurantFlowAI.Business;
using RestaurantFlowAI.Data;
using RestaurantFlowAI.Domain;
using RestaurantFlowAI.UI;

internal static class AdministratorOrderSmoke
{
    [STAThread]
    private static void Main()
    {
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        Application.EnableVisualStyles();
        Control.CheckForIllegalCrossThreadCalls = true;
        string path = Path.Combine(Path.GetTempPath(), $"RestaurantFlowAI-AdminOrder-{Guid.NewGuid():N}.db");
        var options = new DbContextOptionsBuilder<RestaurantDbContext>().UseSqlite($"Data Source={path};Pooling=False").Options;
        using var session = new RestaurantSession(StaffRole.Administrator);
        var app = new RestaurantServices(() => new RestaurantDbContext(options), session: session);
        app.InitializeDatabase();
        for (int i = 4; i <= 18; i++) app.Tables.Create(i, 4);
        app.Products.SetPrice(1, 19.95m);
        int preparing = app.Orders.Open(2, new NewItem(1, 1));
        app.Kitchen.Start(preparing);
        using var form = new MainForm(app, session);
        Exception? failure = null;
        form.Shown += async (_, _) =>
        {
            try { await Verify(form, app); }
            catch (Exception error) { failure = error; }
            finally { form.Close(); }
        };
        Application.Run(form);
        File.Delete(path);
        if (failure != null) throw failure;
        Console.WriteLine("Yönetici sipariş kartları, adet, kuruş toplamı ve hazırlık kısıtları doğrulandı.");
    }

    private static async Task Verify(Form form, RestaurantServices app)
    {
        await Task.Delay(500);
        ((Button)form.Controls.Find("Page3", true).Single()).PerformClick();
        var page = form.Controls.Find("OrderPage", true).Single();
        Control Field(string name) => (Control)page.GetType().GetField(name, BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(page)!;
        bool Busy() => (bool)page.GetType().GetProperty("Busy")!.GetValue(page)!;
        var tables = (FlowLayoutPanel)Field("tableCards");
        await Wait(() => tables.Controls.Count == 18 && !Busy());
        var table = (Button)tables.Controls.Find("Table1", false).Single();
        Require(table.AccessibleName!.Contains("Müsait"), "Masa durumu eksik.");
        Require(tables.AutoScroll && tables.HorizontalScroll.Visible, "Çok sayıdaki masaya kaydırılamıyor.");
        table.PerformClick();
        await Wait(() => !Busy() && Field("orderContext").Text.Contains("Masa 1"));
        var products = (FlowLayoutPanel)Field("productCards");
        var product = products.Controls.OfType<Button>().Single(b => b.Text == app.Products.List().Single(p => p.Id == 1).Name);
        product.PerformClick();
        var items = (FlowLayoutPanel)Field("itemCards");
        await Wait(() => !Busy() && items.Controls.Count == 1);
        Button Quantity(string label) => items.Controls[0].Controls.OfType<Button>().Single(b => b.AccessibleName!.EndsWith(label));
        Quantity("adedi artır").PerformClick();
        await Wait(() => !Busy());
        Require(Field("totalAmount").Text == 39.90m.ToString("C2", CultureInfo.GetCultureInfo("tr-TR")), "İki adet toplamı yanlış.");
        Quantity("adedi artır").PerformClick();
        await Wait(() => !Busy());
        Require(Field("totalAmount").Text == 59.85m.ToString("C2", CultureInfo.GetCultureInfo("tr-TR")), "Üç adet toplamı yanlış.");
        Quantity("adedi azalt").PerformClick();
        await Wait(() => !Busy());
        Require(Field("totalAmount").Text == 39.90m.ToString("C2", CultureInfo.GetCultureInfo("tr-TR")), "Adet azaltma toplamı yanlış.");
        foreach (bool maximized in new[] { false, true })
        {
            form.WindowState = FormWindowState.Normal;
            form.Size = new Size(1366, 768);
            if (maximized) form.WindowState = FormWindowState.Maximized;
            await Task.Delay(150);
            Require(Field("send").Bottom <= Field("send").Parent!.ClientSize.Height, "Ana eylem pencere dışına taştı.");
            Require(Field("totalAmount").Width > 0 && products.Width > 0, "Özet veya ürünler görünmüyor.");
            Directory.CreateDirectory("artifacts");
            using var image = new Bitmap(form.Width, form.Height);
            form.DrawToBitmap(image, new Rectangle(Point.Empty, image.Size));
            image.Save(Path.Combine("artifacts", maximized ? "admin-order-maximized.png" : "admin-order-small.png"));
            Console.WriteLine($"Pencere {form.Size}, DPI {form.DeviceDpi}, gösterilen toplam {Field("totalAmount").Text}");
        }
        ((Button)Field("send")).PerformClick();
        await Wait(() => !Busy());
        var saved = app.Orders.ActiveForTable(1)!;
        Require(saved.Total == 39.90m && saved.Items.Single().Quantity == 2, "Servise gönderilen toplam yanlış.");
        app.Kitchen.Start(saved.Id);
        ((Button)form.Controls.Find("Reload", true).Single()).PerformClick();
        await Wait(() => !Busy());
        Require(products.Controls.Cast<Control>().All(c => !c.Enabled) && !Field("pay").Enabled,
            "Hazırlanma sırasında yasak eylem açık.");
        Require(Field("productHint").Text.Contains("değiştirilemez"), "Sonraki adım açıklaması eksik.");
        app.Kitchen.MarkReady(saved.Id);
        ((Button)form.Controls.Find("Reload", true).Single()).PerformClick();
        await Wait(() => !Busy());
        Require(Field("pay").Visible && Field("pay").Enabled, "Hazır siparişte hesap açma yok.");
    }

    private static async Task Wait(Func<bool> done)
    {
        using var timeout = new CancellationTokenSource(15000);
        while (!done()) await Task.Delay(25, timeout.Token);
    }

    private static void Require(bool ok, string message)
    {
        if (!ok) throw new InvalidOperationException(message);
    }
}
