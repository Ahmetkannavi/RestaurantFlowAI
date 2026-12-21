using System.Globalization;
using RestaurantFlowAI.Business;
using static RestaurantFlowAI.UI.Theme;

namespace RestaurantFlowAI.UI;

internal sealed class MenuPage : ManagementPage
{
    private readonly ICategoryService categories;
    private readonly IProductService products;
    private readonly ActionButton productTab = new("Ürünler", Symbol.Menu, ActionStyle.Secondary) { Name = "Products" };
    private readonly ActionButton categoryTab = new("Kategoriler", Symbol.Panel, ActionStyle.Secondary) { Name = "Categories" };
    private readonly TextBox search = Feedback.Field("Ürün ara", true);
    private readonly ComboBox filter = Choice("CategoryFilter", "Kategori");
    private readonly ComboBox status = Choice("Status", "Durum", "Tüm durumlar", "Aktif", "Pasif");
    private readonly RecordGrid productGrid = new("Ürünler", ("Ürün Adı", 36), ("Kategori", 24), ("Durum", 19), ("Fiyat", 21)) { KeepSelection = true };
    private readonly RecordGrid categoryGrid = new("Kategoriler", ("Kategori Adı", 65), ("Durum", 35)) { KeepSelection = true };
    private readonly Label empty = new() { Text = "Kayıt bulunamadı.", TextAlign = ContentAlignment.MiddleCenter, Font = FieldFont };
    private IReadOnlyList<CategoryDto> groups = [];
    private IReadOnlyList<ProductDto> items = [];
    private bool categoryMode, binding;
    private int? preferredId;
    private RecordGrid Grid => categoryMode ? categoryGrid : productGrid;
    private object? Selected => Grid.CurrentRow?.Tag;

    public MenuPage(ICategoryService categories, IProductService products) : base("MenuPage", "Menü Yönetimi")
    {
        this.categories = categories;
        this.products = products;
        search.Name = "Search";
        productTab.TabIndex = 0;
        categoryTab.TabIndex = 1;
        search.TabIndex = 2;
        filter.TabIndex = 3;
        status.TabIndex = 4;
        AddButton.TabIndex = 5;
        productGrid.TabIndex = categoryGrid.TabIndex = 6;
        Controls.AddRange([productTab, categoryTab, search, filter, status, productGrid, categoryGrid, empty]);
        empty.BringToFront();
        foreach (var grid in new[] { productGrid, categoryGrid })
        {
            grid.Name = grid == productGrid ? "ProductGrid" : "CategoryGrid";
            grid.DefaultCellStyle.SelectionBackColor = Color.MistyRose;
            grid.CurrentCellChanged += (_, _) => UpdateSelection();
            grid.RowPostPaint += (_, e) =>
            {
                if (e.RowIndex != grid.CurrentRow?.Index) return;
                using var brush = new SolidBrush(Accent);
                e.Graphics.FillRectangle(brush, e.RowBounds.X, e.RowBounds.Y, this.Px(4), e.RowBounds.Height - 1);
            };
            grid.CellDoubleClick += (_, e) => { if (e.RowIndex >= 0) EditButton.PerformClick(); };
            grid.KeyDown += (_, e) =>
            {
                if (e.KeyCode != Keys.Enter) return;
                e.SuppressKeyPress = true;
                EditButton.PerformClick();
            };
        }
        productTab.Click += (_, _) => Switch(false);
        categoryTab.Click += (_, _) => Switch(true);
        search.TextChanged += (_, _) => Filter();
        filter.SelectedIndexChanged += (_, _) => Filter();
        status.SelectedIndexChanged += (_, _) => Filter();
        AddButton.Click += async (_, _) => await EditAsync(null);
        EditButton.Click += async (_, _) => await EditAsync(Selected);
        DeleteButton.Click += async (_, _) => await ChangeSelected(true);
        Toggle.Click += async (_, _) => await ChangeSelected(false);
        Switch(false);
    }

    private void Switch(bool showCategories)
    {
        preferredId = null;
        categoryMode = showCategories;
        productTab.SelectPage(!categoryMode);
        categoryTab.SelectPage(categoryMode);
        productGrid.Visible = filter.Visible = !categoryMode;
        categoryGrid.Visible = categoryMode;
        search.PlaceholderText = search.AccessibleName = categoryMode ? "Kategori ara" : "Ürün ara";
        AddButton.Text = categoryMode ? "Yeni Kategori" : "Yeni Ürün";
        search.Clear();
        status.SelectedIndex = 0;
        PerformLayout();
        Filter();
    }

    protected override async Task ReadAsync()
    {
        var data = await Task.Run(() => (categories.List(), products.List()));
        if (IsDisposed) return;
        int? old = (filter.SelectedItem as CategoryDto)?.Id;
        (groups, items) = data;
        binding = true;
        filter.Items.Clear();
        filter.DisplayMember = nameof(CategoryDto.Name);
        filter.Items.Add(new CategoryDto(0, "Tüm kategoriler", true));
        foreach (var group in groups) filter.Items.Add(group);
        filter.SelectedItem = groups.FirstOrDefault(g => g.Id == old) ?? filter.Items[0];
        binding = false;
        Filter();
    }

    private void Filter()
    {
        if (binding) return;
        binding = true;
        try
        {
            bool Match(string name, bool active) =>
                (status.SelectedIndex == 0 || active == (status.SelectedIndex == 1)) &&
                Turkish.CompareInfo.IndexOf(name, search.Text.Trim(), CompareOptions.IgnoreCase) >= 0;
            int id = (filter.SelectedItem as CategoryDto)?.Id ?? 0;
            Grid.Rows.Clear();
            Grid.RowTemplate.Height = this.Px(40);
            Grid.ColumnHeadersHeight = this.Px(36);
            if (categoryMode)
            {
                foreach (var group in groups.Where(g => Match(g.Name, g.IsActive)))
                    AddRow(group, group.IsActive, group.Name, group.IsActive ? "Aktif" : "Pasif");
            }
            else
            {
                foreach (var item in items.Where(p => (id == 0 || p.CategoryId == id) && Match(p.Name, p.IsActive)))
                    AddRow(item, item.CanOrder, item.Name, item.CategoryName,
                        !item.IsActive ? "Pasif" : !item.CategoryActive ? "Kategori pasif" : "Aktif", Money(item.Price));
            }
            Summary.Text = $"{Grid.RowCount} kayıt";
            empty.Visible = Grid.RowCount == 0;
            if (Grid.RowCount > 0)
            {
                var row = Grid.Rows.Cast<DataGridViewRow>().FirstOrDefault(r => IdOf(r.Tag) == preferredId) ?? Grid.Rows[0];
                Grid.CurrentCell = row.Cells[0];
                row.Selected = true;
            }
        }
        finally { binding = false; }
        UpdateSelection();
    }

    private void AddRow(object dto, bool active, params object[] values)
    {
        var row = Grid.Rows[Grid.Rows.Add(values)];
        row.Tag = dto;
        row.Cells[categoryMode ? 1 : 2].Style.ForeColor = active ? Color.FromArgb(19, 105, 74) : SoftInk;
    }

    private static int? IdOf(object? item) => item switch { CategoryDto c => c.Id, ProductDto p => p.Id, _ => null };

    private void UpdateSelection()
    {
        if (binding) return;
        Grid.Invalidate();
        preferredId = IdOf(Selected);
        DescribeSelection(Selected switch
        {
            ProductDto p => $"Seçili ürün • {p.Name}", CategoryDto c => $"Seçili kategori • {c.Name}", _ => ""
        });
        SetActions(Selected != null, Selected is ProductDto { IsActive: true } or CategoryDto { IsActive: true });
    }

    private async Task ChangeSelected(bool remove)
    {
        if (Selected is CategoryDto c)
            await ChangeAsync(Question(c.Name), remove || c.IsActive,
                remove ? () => categories.Delete(c.Id) : () => categories.SetActive(c.Id, !c.IsActive));
        else if (Selected is ProductDto p)
            await ChangeAsync(Question(p.Name), remove || p.IsActive,
                remove ? () => products.Delete(p.Id) : () => products.SetActive(p.Id, !p.IsActive));

        string Question(string name) => $"“{name}” " + (remove ? "silinsin mi?" : "pasife alınsın mı?");
    }

    private async Task EditAsync(object? selected)
    {
        using var dialog = new EditDialog(selected == null ? AddButton.Text : categoryMode ? "Kategori Düzenle" : "Ürün Düzenle");
        bool saved;
        int? savedId = IdOf(selected);
        int? targetCategory = null;
        if (categoryMode)
        {
            var c = selected as CategoryDto;
            var name = dialog.Input("NameField", "Kategori adı", c?.Name ?? "");
            saved = dialog.Submit(this, () =>
            {
                string value = name.Text;
                return c == null ? () => savedId = categories.Create(value) : () => categories.Update(c.Id, value);
            });
        }
        else
        {
            var p = selected as ProductDto;
            var name = dialog.Input("NameField", "Ürün adı", p?.Name ?? "");
            var list = dialog.Field("Kategori", Choice("Category", "Kategori"));
            list.DisplayMember = nameof(CategoryDto.Name);
            foreach (var c in groups.Where(c => c.IsActive)) list.Items.Add(c);
            int? id = p?.CategoryId ?? (filter.SelectedItem as CategoryDto)?.Id;
            list.SelectedItem = groups.FirstOrDefault(c => c.Id == id && c.IsActive);
            var price = dialog.Input("Price", "Fiyat (₺)", p?.Price.ToString("F2", Turkish) ?? "");
            saved = dialog.Submit(this, () =>
            {
                if (list.SelectedItem is not CategoryDto category)
                {
                    list.Focus();
                    throw new BusinessException("Aktif bir kategori seçin. Gerekirse önce Kategoriler bölümünden ekleyin.");
                }
                string value = name.Text;
                targetCategory = category.Id;
                decimal amount = EditDialog.Price(price);
                return p == null ? () => savedId = products.Create(category.Id, value, amount)
                    : () => products.Update(p.Id, category.Id, value, amount);
            });
        }
        if (!saved) return;
        binding = true;
        search.Clear();
        status.SelectedIndex = 0;
        if (!categoryMode && filter.SelectedIndex > 0 && (filter.SelectedItem as CategoryDto)?.Id != targetCategory)
            filter.SelectedIndex = 0;
        preferredId = savedId;
        binding = false;
        await ReloadAsync(result: "Kaydedildi.");
    }

    protected override void OnLayout(LayoutEventArgs e)
    {
        base.OnLayout(e);
        if (empty == null) return;
        int P(int n) => this.Px(n);
        productTab.SetBounds(P(16), P(12), P(132), P(44));
        categoryTab.SetBounds(P(156), P(12), P(152), P(44));
        Summary.SetBounds(P(324), P(12), Width - P(512), P(44));
        status.SetBounds(Width - P(172), P(72), P(156), P(32));
        filter.SetBounds(status.Left - P(232), P(72), P(220), P(32));
        search.SetBounds(P(16), P(72), (categoryMode ? status.Left : filter.Left) - P(28), P(32));
        productGrid.Bounds = categoryGrid.Bounds = new Rectangle(P(16), P(116), Width - P(32), Height - P(192));
        empty.SetBounds(P(24), P(160), Width - P(48), Height - P(248));
    }
}
