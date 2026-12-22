#:project ../RestaurantFlowAI.UI/RestaurantFlowAI.UI.csproj
#:property TargetFramework=net10.0-windows
#:property UseWindowsForms=true
#:property PublishAot=false
#:property OutputType=Exe
#:property AssemblyName=ManagementSmoke

using Microsoft.EntityFrameworkCore;
using RestaurantFlowAI.Business;
using RestaurantFlowAI.Data;
using RestaurantFlowAI.UI;

internal static class MenuCategorySmoke
{
    [STAThread]
    private static void Main(string[] args)
    {
        Application.EnableVisualStyles();
        Control.CheckForIllegalCrossThreadCalls = true;
        string path = Path.Combine(Path.GetTempPath(), $"RestaurantFlowAI-Category-{Guid.NewGuid():N}.db");
        var options = new DbContextOptionsBuilder<RestaurantDbContext>().UseSqlite($"Data Source={path};Pooling=False").Options;
        var services = new RestaurantServices(() => new RestaurantDbContext(options));
        services.InitializeDatabase();
        foreach (string name in new[] { "Tatlılar", "İçecekler", "Ana Yemek" })
        {
            int id = services.Categories.List().SingleOrDefault(c => c.Name == name)?.Id ?? services.Categories.Create(name);
            services.Products.Create(id, name + " sınama ürünü", 45.50m);
        }
        using var form = new MainForm(services);
        Exception? failure = null;
        form.Shown += async (_, _) =>
        {
            try
            {
                await Task.Delay(600);
                ((Button)form.Controls.Find("Page1", true).Single()).PerformClick();
                await Wait(() => form.Controls.Find("CategoryNavigation", true).Single().Controls.Count == services.Categories.List().Count + 1);
                var strip = form.Controls.Find("CategoryNavigation", true).Single();
                var choice = (ComboBox)form.Controls.Find("CategoryFilter", true).Single();
                var grid = form.Controls.Find("ProductGrid", true).Single();
                if (grid.GetType().Name != "GridControl") throw new Exception("Bu sınama DevExpress etkin Release ile çalıştırılmalıdır.");
                dynamic view = grid.GetType().GetProperty("MainView")!.GetValue(grid)!;
                var search = (TextBox)form.Controls.Find("Search", true).Single();
                int total = services.Products.List().Count;
                foreach (RadioButton button in strip.Controls)
                {
                    button.Checked = true;
                    int id = (int)button.Tag!;
                    var expected = services.Products.List().Where(p => id == 0 || p.CategoryId == id).ToArray();
                    Require((int)view.DataRowCount == expected.Length, "Kategori ürün sayısı yanlış.");
                    for (int row = 0; row < (int)view.DataRowCount; row++)
                        Require(id == 0 || ((ProductDto)view.GetRow(row)).CategoryId == id, "Başka kategoriden ürün göründü.");
                    Require(button.BackColor == Color.FromArgb(185, 28, 28), "Seçili kategori vurgusu yok.");
                    Require(choice.SelectedItem is CategoryDto selected && selected.Id == id, "Filtre seçimleri eşleşmiyor.");
                    Console.WriteLine($"{button.Text}: {view.DataRowCount} ürün");
                }
                ((RadioButton)strip.Controls[0]).Checked = true;
                Require((int)view.DataRowCount == total, "Tümü listesi eksik.");
                search.Text = "sınama ürünü";
                Require((int)view.DataRowCount == 3, "Arama kategori düğmeleriyle çalışmıyor.");
                search.Clear();
                view.FocusedRowHandle = 1;
                Require(form.Controls.Find("Edit", true).OfType<Button>().Single(b => b.Visible).Enabled, "Ürün seçimi düzenlemeyi açmadı.");
                ((Button)form.Controls.Find("Categories", true).Single()).PerformClick();
                Require(!strip.Visible, "Kategori yönetiminde ürün filtresi görünüyor.");
                ((Button)form.Controls.Find("Products", true).Single()).PerformClick();
                Require(strip.Visible, "Ürünlere dönüşte kategori düğmeleri kayboldu.");
                if (args.Contains("--preview"))
                {
                    form.Text = "Menü Yönetimi — Yalıtılmış kategori önizlemesi";
                    Directory.CreateDirectory("artifacts");
                    using var image = new Bitmap(form.Width, form.Height);
                    form.DrawToBitmap(image, new Rectangle(Point.Empty, image.Size));
                    image.Save(Path.Combine("artifacts", "menu-category-preview.png"));
                    return;
                }
            }
            catch (Exception ex) { failure = ex; }
            form.Close();
        };
        Application.Run(form);
        File.Delete(path);
        if (failure != null) throw failure;
        Console.WriteLine("DevExpress kategori gezinmesi, arama ve ürün seçimi doğrulandı.");
    }

    private static async Task Wait(Func<bool> done)
    {
        using var timeout = new CancellationTokenSource(15000);
        while (!done()) await Task.Delay(30, timeout.Token);
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
