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
using RestaurantFlowAI.Domain;
using RestaurantFlowAI.UI;

internal static class OperationsSmoke
{
    [STAThread]
    public static void Main(string[] args)
    {
        Application.SetHighDpiMode(args.Contains("--96dpi") ? HighDpiMode.DpiUnaware : HighDpiMode.PerMonitorV2);
        Application.EnableVisualStyles();
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
        string dir = Path.Combine(Path.GetTempPath(), $"RestaurantFlowAI-008B-{Guid.NewGuid():N}");
        Directory.CreateDirectory(dir);
        string path = Path.Combine(dir, "demo.db");
        try
        {
            var cs = new SqliteConnectionStringBuilder { DataSource = path, Pooling = false, ForeignKeys = true };
            var options = new DbContextOptionsBuilder<RestaurantDbContext>().UseSqlite(cs.ToString()).Options;
            RestaurantDbContext Open() => new(options);
            var seed = new RestaurantServices(Open);
            seed.InitializeDatabase();
            var accounts = new RoleAccounts(Path.Combine(dir, "accounts.json"));
            string[] secrets = Enum.GetValues<StaffRole>().Select(_ => Convert.ToHexString(RandomNumberGenerator.GetBytes(12))).ToArray();
            accounts.Initialize(secrets[0], secrets[1], secrets[2]);
            Exercise(accounts, secrets, Open);
            Integrity(cs.ToString());
            Console.WriteLine("Üç rol, yetki sınırı, sipariş, mutfak, ödeme ve veritabanı bütünlüğü doğrulandı.");
        }
        finally { Directory.Delete(dir, true); }
    }

    private static void Exercise(RoleAccounts accounts, string[] secrets, Func<RestaurantDbContext> open)
    {
        var selected = new int[2];
        using (var waiter = Login(StaffRole.Waiter))
        {
            var sales = waiter.OpenWorkspace(open);
            var table = sales.Tables.Available()[0];
            selected[0] = table.Id;
            var menu = sales.Products.List().Where(x => x.CanOrder).Take(2).ToArray();
            var draft = menu.Select(x => new OrderLineDto(0, x.Id, x.Name, 1, x.Price)).ToArray();
            selected[1] = sales.Orders.Send(table.Id, draft);
            var item = sales.Orders.Get(selected[1]).Items[0];
            sales.Orders.ChangeQuantity(selected[1], item.Id, 2);
            Show(waiter, sales, "OrderPage");
        }
        using (var cook = Login(StaffRole.Cook))
        {
            var kitchen = cook.OpenWorkspace(open);
            Show(cook, kitchen, "KitchenPage");
            kitchen.Kitchen.Start(selected[1]);
            kitchen.Kitchen.MarkReady(selected[1]);
        }
        using (var waiter = Login(StaffRole.Waiter))
        {
            var sales = waiter.OpenWorkspace(open);
            Show(waiter, sales, "PaymentPage", 5);
            var bill = sales.Payments.Bill(selected[1]);
            sales.Payments.Pay(bill.Id, PaymentMethod.Cash);
            if (!sales.Tables.Available().Any(t => t.Id == selected[0]))
                throw new Exception("Ödeme sonrası masa boşalmadı.");
        }
        using (var administrator = Login(StaffRole.Administrator))
        {
            var manager = administrator.OpenWorkspace(open);
            Show(administrator, manager, "Dashboard");
            if (manager.Dashboard.Get().Revenue != manager.Payments.Bill(selected[1]).Total ||
                manager.Payments.Bill(selected[1]).Status != OrderStatus.Paid)
                throw new Exception("Ödeme geçmişi ve panel toplamı beklenen durumda değil.");
        }
        return;

        RestaurantSession Login(StaffRole role) =>
            accounts.SignInAsync(role, RoleAccounts.Username(role), secrets[(int)role]).GetAwaiter().GetResult();
    }

    private static void Show(RestaurantSession session, RestaurantServices services, string page, int? navigation = null)
    {
        using var form = new MainForm(services, session);
        Exception? failure = null;
        form.Shown += async (_, _) =>
        {
            try
            {
                if (navigation is int index)
                    ((Button)form.Controls.Find($"Page{index}", true).Single()).PerformClick();
                using var timeout = new CancellationTokenSource(10000);
                var expected = form.Controls.Find(page, true).Single();
                while (!expected.Visible) await Task.Delay(40, timeout.Token);
                if (session.Role != StaffRole.Administrator &&
                    form.Controls.Find("Page0", true).Any(c => c.Visible))
                    throw new Exception("Yetkisiz sayfa görünür.");
                await Task.Delay(350);
            }
            catch (Exception ex) { failure = ex; }
            finally { form.Close(); }
        };
        form.ShowDialog();
        if (failure is not null) throw failure;
    }

    private static void Integrity(string connectionString)
    {
        using var db = new SqliteConnection(connectionString);
        db.Open();
        using var command = db.CreateCommand();
        command.CommandText = "PRAGMA integrity_check";
        if (!Equals(command.ExecuteScalar(), "ok")) throw new Exception("SQLite bütünlük denetimi başarısız.");
        command.CommandText = "PRAGMA foreign_key_check";
        using var result = command.ExecuteReader();
        if (result.Read()) throw new Exception("Geçersiz yabancı anahtar bulundu.");
    }

}
