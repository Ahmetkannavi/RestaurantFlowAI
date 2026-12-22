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

internal static class ManagementSmoke
{
    [STAThread]
    public static void Main(string[] args)
    {
        Application.SetHighDpiMode(args.Contains("--96dpi") ? HighDpiMode.DpiUnaware : HighDpiMode.PerMonitorV2);
        Application.EnableVisualStyles();
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
        Control.CheckForIllegalCrossThreadCalls = true;
        string path = Path.Combine(Path.GetTempPath(), $"RestaurantFlowAI-Management-{Guid.NewGuid():N}.db");
        try
        {
            var cs = new SqliteConnectionStringBuilder { DataSource = path, Pooling = false, ForeignKeys = true };
            var options = new DbContextOptionsBuilder<RestaurantDbContext>().UseSqlite(cs.ToString()).Options;
            var app = new RestaurantServices(() => new RestaurantDbContext(options));
            app.InitializeDatabase();
            using var form = new MainForm(app);
            Exception? failure = null;
            form.Shown += async (_, _) =>
            {
                try { await Check(form, app); }
                catch (Exception ex) { failure = ex; }
                finally { form.Close(); }
            };
            Application.Run(form);
            if (failure != null) throw failure;
            Console.WriteLine("Yönetim ekranları ve kapanış doğrulandı.");
        }
        finally { File.Delete(path); }
    }

    private static async Task Wait(Func<bool> done)
    {
        using var timeout = new CancellationTokenSource(10000);
        while (!done()) await Task.Delay(20, timeout.Token);
    }

    private static void Require(bool condition, string text)
    {
        if (!condition) throw new InvalidOperationException(text);
    }

    private static async Task Check(Form form, RestaurantServices app)
    {
        Control Get(string name) => form.Controls.Find(name, true).Single(c => c.Visible);
        Button Button(string name) => (Button)Get(name);
        async Task Submit(string action, string? expectedError, params (string Name, string Value)[] fields)
        {
            var button = Button(action);
            Require(button.Enabled, action + " kullanılamıyor.");
            form.BeginInvoke(() => button.PerformClick());
            await Wait(() => Application.OpenForms.Count == 2);
            var dialog = Application.OpenForms.Cast<Form>().Single(f => f != form);
            Control Field(string name) => dialog.Controls.Find(name, true).Single();
            try
            {
                if (dialog.Controls.Find("Information", true).Length > 0)
                    Require(!((TextBox)Field("Number")).ReadOnly && Field("Number").Focused, "Dolu masa düzenleme alanları yanlış.");
                foreach (var (name, value) in fields)
                {
                    if (Field(name) is ComboBox list) list.SelectedIndex = list.FindStringExact(value);
                    else Field(name).Text = value;
                }
                ((Button)Field("Save")).PerformClick();
                await Wait(() => !dialog.Visible || Field("Validation").Text != "");
                if (expectedError == null)
                    Require(!dialog.Visible, dialog.Visible ? Field("Validation").Text : "");
                else
                    Require(dialog.Visible && Field("Validation").Text.Contains(expectedError), "Beklenen hata: " + expectedError);
            }
            finally { if (dialog.Visible) ((Button)Field("Cancel")).PerformClick(); }
            await Wait(() => Application.OpenForms.Count == 1 && Button("Add").Enabled);
        }

        await Task.Yield();
        await Wait(() => Button("Reload").Enabled);
        Button("Page6").PerformClick();
        var source = (ComboBox)Get("ForecastSource");
        var runForecast = Button("RunForecast");
        var forecastStatus = Get("ForecastStatus");
        Require(source.SelectedIndex == -1 && !runForecast.Enabled, "Tahmin kaynağı açıkça seçilmeli.");
        source.SelectedIndex = 0;
        runForecast.PerformClick();
        await Wait(() => runForecast.Enabled);
        Require(forecastStatus.Text.Contains("ödenmiş sipariş geçmişi gerekiyor"), "Yetersiz geçmiş uyarısı gösterilmedi.");
        source.SelectedIndex = 1;
        runForecast.PerformClick();
        await Wait(() => runForecast.Enabled);
        Require(forecastStatus.Text.Contains("Sentetik gösterim verisi") && Get("ForecastAmount").Text.Contains('₺')
            && Get("ForecastDetails").Text.Contains("27 Nisan 2026")
            && Get("ForecastErrors").Text.Contains("Önceki haftanın aynı günü: MAE")
            && Get("ForecastErrors").Text.Contains("RMSE"), "Sentetik tahmin, hedef gün veya kıyas değerleri eksik.");
        Console.WriteLine($"{Get("ForecastDetails").Text}, {Get("ForecastAmount").Text}\n{Get("ForecastErrors").Text}");
        source.SelectedIndex = 0;
        Require(!form.Controls.Find("ForecastAmount", true).Single().Visible && app.Orders.History().Count == 0,
            "Kaynak değişince sonuç temizlenmedi veya gösterim kayıt oluşturdu.");
        Console.WriteLine("Tahmin ekranı, yetersiz veri ve sentetik gösterim doğrulandı.");
        Button("Page1").PerformClick();
        await Wait(() => Button("Add").Enabled);
        Button("Categories").PerformClick();
        await Submit("Add", "Geçerli", ("NameField", " "));
        await Submit("Add", null, ("NameField", "Kahvaltı"));
        await Submit("Add", "zaten", ("NameField", "KAHVALTI"));
        Get("Search").Text = "kahvaltı";
        Require(((DataGridView)Get("CategoryGrid")).RowCount == 1, "Kategori arama");
        await Submit("Edit", null, ("NameField", "Sıcaklar"));
        Button("Products").PerformClick();
        var filter = (ComboBox)Get("CategoryFilter");
        filter.SelectedIndex = filter.FindStringExact("Sıcaklar");
        var grid = (DataGridView)Get("ProductGrid");
        Require(filter.SelectedIndex > 0 && grid.RowCount == 0, "Boş kategori filtresi");
        await Submit("Add", "Fiyat", ("NameField", "Simit"), ("Price", "-1"));
        await Submit("Add", "Fiyat", ("NameField", "Simit"), ("Price", "12,345"));
        await Submit("Add", null, ("NameField", "Simit"), ("Price", "35,20"));
        await Submit("Add", "zaten", ("NameField", "Simit"), ("Price", "1"));
        await Submit("Edit", null, ("NameField", "İzmir Simidi"), ("Price", "49,95"));
        Get("Search").Text = "izmir";
        Require(grid.RowCount == 1 && grid[3, 0].Value?.ToString() == "₺49,95", "Ürün arama ve tutar");
        var item = app.Products.List("İzmir").Single();
        app.Products.SetActive(item.Id, false);
        Button("Reload").PerformClick();
        await Wait(() => Button("Add").Enabled);
        ((ComboBox)Get("Status")).SelectedIndex = 2;
        Require(grid.RowCount == 1 && Button("Toggle").Text == "Aktif Et", "Pasif filtresi");
        Button("Toggle").PerformClick();
        await Wait(() => Button("Add").Enabled);
        Require(grid.RowCount == 0 && app.Products.List("İzmir").Single().CanOrder, "Yeniden etkinleştirme");
        Console.WriteLine("Kategori ve ürün formları, doğrulama, fiyat, arama, filtre ve etkinleştirme geçti.");
        Button("Page2").PerformClick();
        await Wait(() => Button("Add").Enabled);
        await Submit("Add", "zaten", ("Number", "1"), ("Seats", "4"));
        await Submit("Add", "sıfırdan", ("Number", "25"), ("Seats", "0"));
        await Submit("Add", null, ("Number", "25"), ("Seats", "4"));
        await Submit("Edit", null, ("Number", "26"), ("Seats", "8"));
        var table = app.Tables.List().Single(t => t.TableNumber == 26);
        Require(table.Capacity == 8, "Kapasite kaydedilmedi.");
        Button("Page0").PerformClick();
        await Wait(() => Button("Reload").Enabled);
        Require(Get("Dashboard").Controls[5].AccessibleDescription == "4 boş masa, 0 dolu masa.", "Panel sayısı güncel değil.");
        app.Tables.SetActive(table.Id, false);
        Button("Page2").PerformClick();
        await Wait(() => Button("Add").Enabled);
        var choice = (ComboBox)Get("TableFilter");
        choice.SelectedIndex = 4;
        Require(Button("Toggle").Text == "Aktif Et", "Pasif masa seçimi");
        Button("Toggle").PerformClick();
        await Wait(() => Button("Add").Enabled);
        Require(app.Tables.Available().Count == 4 && !Button("Edit").Enabled, "Boş filtre ve etkinleştirme");
        int order = app.Orders.Open(table.Id, new NewItem(item.Id, 2));
        Button("Reload").PerformClick();
        await Wait(() => Button("Add").Enabled);
        choice.SelectedIndex = 3;
        Require(Button("Edit").Enabled && !Button("Delete").Enabled && !Button("Toggle").Enabled && Button("ReleaseTable").Enabled
            && Get($"Table{table.Id}").AccessibleName!.Contains($"Sipariş #{order}"), "Dolu masa koruması");
        await Submit("Edit", null, ("Number", "27"), ("Seats", "9"));
        Require(choice.SelectedIndex == 3 && Get($"Table{table.Id}").AccessibleDescription == "Seçili masa",
            "Düzenleme sonrası filtre ve seçili masa korunmadı.");
        var occupied = app.Tables.Occupied().Single();
        Require(occupied.Id == table.Id && occupied.TableNumber == 27 && occupied.Capacity == 9
            && occupied.ActiveOrderId == order, "Dolu masa kapasitesi veya sipariş bağlantısı yanlış.");
        void Blocked(Action change)
        {
            try { change(); }
            catch (BusinessException) { return; }
            throw new Exception("İş kuralı uygulanmadı.");
        }
        Blocked(() => app.Tables.SetActive(table.Id, false));
        Blocked(() => app.Tables.Update(table.Id, 1, 4));
        Require(app.Orders.Get(order).TableNumber == 26, "Açılış masa numarası değişti.");
        Blocked(() => app.Tables.Delete(table.Id));
        app.Kitchen.Start(order);
        app.Kitchen.MarkReady(order);
        app.Payments.Pay(order, RestaurantFlowAI.Domain.PaymentMethod.Cash);
        Blocked(() => app.Tables.Delete(table.Id));
        Blocked(() => app.Products.Delete(item.Id));
        Blocked(() => app.Categories.Delete(item.CategoryId));
        Button("Reload").PerformClick();
        await Wait(() => Button("Add").Enabled);
        choice.SelectedIndex = 2;
        Require(Get("Cards").Controls.Count == 4 && Button("Edit").Enabled, "Ödeme sonrası masa");
        Console.WriteLine("Masa formu, kapasite, numara, panel, filtre, doluluk ve geçmiş koruması geçti.");

        for (int number = 32; number >= 4; number--)
            if (number != 27) app.Tables.Create(number, 4);
        int inactiveId = app.Tables.List().Single(t => t.TableNumber == 32).Id;
        app.Tables.SetActive(inactiveId, false);
        int activeOrder = app.Orders.Open(table.Id, new NewItem(item.Id, 1));
        await Reload();
        var panel = (FlowLayoutPanel)Get("Cards");
        var all = Enumerable.Range(1, 32).ToArray();
        string Counters() => Get("TableSummary").Text;
        void Filter(int index, IEnumerable<int> expected)
        {
            choice.SelectedIndex = index;
            var actual = panel.Controls.OfType<Button>().Select(b => int.Parse(b.Text.Split(' ')[1]));
            Require(actual.SequenceEqual(expected), "Filtre eksik, yinelenen veya yanlış sırada masa gösterdi.");
        }

        Filter(4, [32]);
        Require(Counters() == "Toplam 32     Boş 30     Dolu 1     Pasif 1", "Sayaçlar filtrelenen kartlara göre değişti.");
        Filter(0, all);
        Require(panel.AutoScrollPosition.Y == 0, "Tüm masalar son seçili masaya kaydı ve ilk satırları gizledi.");
        Require(Get($"Table{inactiveId}").AccessibleDescription == "Seçili masa", "Filtre geçişinde seçim korunmadı.");
        Filter(1, all.Where(n => n != 32));
        Filter(2, all.Where(n => n != 27 && n != 32));
        Filter(3, [27]);
        Filter(0, all);
        app.Orders.Cancel(activeOrder);
        await Reload();
        Require(Counters() == "Toplam 32     Boş 31     Dolu 0     Pasif 1", "İptal sonrası boş masa sayısı güncellenmedi.");
        Filter(2, all.Where(n => n != 32));
        app.Tables.Delete(inactiveId);
        await Reload();
        Filter(4, []);
        Filter(0, all.Where(n => n != 32));
        Console.WriteLine("Tüm masa filtreleri, sayısal sıra, kaydırma, seçim ve iptal sonrası görünüm doğrulandı.");

        async Task Reload()
        {
            Button("Reload").PerformClick();
            await Wait(() => Button("Add").Enabled);
        }
    }
}
