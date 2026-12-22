using System.Globalization;
using RestaurantFlowAI.Business;
using static RestaurantFlowAI.UI.Theme;
#if DEVEXPRESS
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
#endif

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
    private readonly FlowLayoutPanel categoryNavigation = new()
    {
        Name = "CategoryNavigation", AccessibleName = "Ürün kategorileri", AutoScroll = true,
        WrapContents = false, TabIndex = 3, BackColor = Paper
    };
    private readonly RecordGrid productGrid = new("Ürünler", ("Ürün Adı", 36), ("Kategori", 24), ("Durum", 19), ("Fiyat", 21)) { KeepSelection = true };
    private readonly RecordGrid categoryGrid = new("Kategoriler", ("Kategori Adı", 65), ("Durum", 35)) { KeepSelection = true };
#if DEVEXPRESS
    private readonly GridControl productDevGrid = new() { Name = "ProductGrid", AccessibleName = "Ürünler" };
    private readonly GridView productDevView = new();
    private readonly GridControl categoryDevGrid = new() { Name = "CategoryGrid", AccessibleName = "Kategoriler" };
    private readonly GridView categoryDevView = new();
#endif
    private readonly Label empty = new() { Text = "Kayıt bulunamadı.", TextAlign = ContentAlignment.MiddleCenter, Font = FieldFont };
    private IReadOnlyList<CategoryDto> groups = [];
    private IReadOnlyList<ProductDto> items = [];
    private bool categoryMode, binding;
    private int? preferredId;
    private RecordGrid Grid => categoryMode ? categoryGrid : productGrid;
    private object? Selected
    {
        get
        {
#if DEVEXPRESS
            return (categoryMode ? categoryDevView : productDevView).GetFocusedRow();
#else
            return Grid.CurrentRow?.Tag;
#endif
        }
    }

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
        Controls.AddRange([productTab, categoryTab, search, filter, status, categoryNavigation, empty]);
#if !DEVEXPRESS
        Controls.AddRange([productGrid, categoryGrid]);
#endif
#if DEVEXPRESS
        productDevGrid.MainView = productDevView;
        categoryDevGrid.MainView = categoryDevView;
        ConfigureDevGrid(productDevGrid, productDevView);
        ConfigureDevGrid(categoryDevGrid, categoryDevView);
        Controls.AddRange([productDevGrid, categoryDevGrid]);
#endif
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
#if DEVEXPRESS
        foreach (var view in new[] { productDevView, categoryDevView })
        {
            view.FocusedRowChanged += (_, _) => UpdateSelection();
            view.DoubleClick += (_, _) => EditButton.PerformClick();
            view.KeyDown += (_, e) =>
            {
                if (e.KeyCode != Keys.Enter) return;
                e.Handled = true;
                EditButton.PerformClick();
            };
        }
#endif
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
#if DEVEXPRESS
        productDevGrid.Visible = filter.Visible = !categoryMode;
        categoryDevGrid.Visible = categoryMode;
#else
        productGrid.Visible = filter.Visible = !categoryMode;
        categoryGrid.Visible = categoryMode;
#endif
        categoryNavigation.Visible = !categoryMode;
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
        BuildCategoryNavigation();
        binding = false;
        Filter();
    }

    private void BuildCategoryNavigation()
    {
        categoryNavigation.SuspendLayout();
        foreach (var control in categoryNavigation.Controls.Cast<Control>().ToArray()) control.Dispose();
        foreach (CategoryDto category in filter.Items)
        {
            var button = new RadioButton
            {
                Name = $"CategoryChoice{category.Id}", Tag = category.Id,
                Text = category.Id == 0 ? "Tümü" : category.Name,
                Appearance = Appearance.Button, FlatStyle = FlatStyle.Flat,
                Font = FieldFont, TextAlign = ContentAlignment.MiddleCenter,
                UseMnemonic = false, Cursor = Cursors.Hand,
                Height = this.Px(44), Margin = new Padding(0, 0, this.Px(8), 0),
                Width = Math.Max(this.Px(84), TextRenderer.MeasureText(category.Name, FieldFont).Width + this.Px(28)),
                AccessibleName = category.Id == 0 ? "Tüm ürünler" : category.Name
            };
            button.FlatAppearance.BorderColor = Border;
            button.CheckedChanged += (_, _) =>
            {
                if (!binding && button.Checked) filter.SelectedItem = category;
            };
            categoryNavigation.Controls.Add(button);
        }
        categoryNavigation.ResumeLayout();
    }

    private void UpdateCategoryNavigation(int categoryId)
    {
        foreach (RadioButton button in categoryNavigation.Controls)
        {
            button.Checked = (int)button.Tag! == categoryId;
            button.BackColor = button.Checked ? Accent : Paper;
            button.ForeColor = button.Checked ? Paper : Ink;
            button.FlatAppearance.CheckedBackColor = Accent;
            button.AccessibleDescription = button.Checked ? "Seçili kategori" : "Kategoriye göre süz";
        }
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
            UpdateCategoryNavigation(id);
#if DEVEXPRESS
            var selectedView = categoryMode ? categoryDevView : productDevView;
#else
            Grid.Rows.Clear();
            Grid.RowTemplate.Height = this.Px(40);
            Grid.ColumnHeadersHeight = this.Px(36);
#endif
            if (categoryMode)
            {
                foreach (var group in groups.Where(g => Match(g.Name, g.IsActive)))
#if DEVEXPRESS
                    _ = group;
#else
                    AddRow(group, group.IsActive, group.Name, group.IsActive ? "Aktif" : "Pasif");
#endif
            }
            else
            {
                foreach (var item in items.Where(p => (id == 0 || p.CategoryId == id) && Match(p.Name, p.IsActive)))
#if DEVEXPRESS
                    _ = item;
#else
                    AddRow(item, item.CanOrder, item.Name, item.CategoryName,
                        !item.IsActive ? "Pasif" : !item.CategoryActive ? "Kategori pasif" : "Aktif", Money(item.Price));
#endif
            }
#if DEVEXPRESS
            var categoryRows = groups.Where(g => Match(g.Name, g.IsActive)).ToList();
            var productRows = items.Where(p => (id == 0 || p.CategoryId == id) && Match(p.Name, p.IsActive)).ToList();
            selectedView.GridControl!.DataSource = categoryMode ? categoryRows : productRows;
            ConfigureColumns(categoryMode ? categoryDevView : productDevView, categoryMode);
#endif
            Summary.Text = $"{Grid.RowCount} kayıt";
            int rowCount =
#if DEVEXPRESS
                selectedView.DataRowCount;
#else
                Grid.RowCount;
#endif
            Summary.Text = $"{rowCount} kayıt";
            empty.Visible = rowCount == 0;
            if (rowCount > 0)
            {
#if DEVEXPRESS
                int row = Enumerable.Range(0, selectedView.DataRowCount)
                    .FirstOrDefault(i => IdOf(selectedView.GetRow(i)) == preferredId, 0);
                selectedView.FocusedRowHandle = row;
#else
                var row = Grid.Rows.Cast<DataGridViewRow>().FirstOrDefault(r => IdOf(r.Tag) == preferredId) ?? Grid.Rows[0];
                Grid.CurrentCell = row.Cells[0];
                row.Selected = true;
#endif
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

#if DEVEXPRESS
    private static void ConfigureDevGrid(GridControl control, GridView view)
    {
        control.Dock = DockStyle.None;
        control.TabIndex = 6;
        control.LookAndFeel.UseDefaultLookAndFeel = false;
        control.LookAndFeel.SkinName = "Basic";
        view.OptionsBehavior.Editable = false;
        view.OptionsSelection.MultiSelect = false;
        view.OptionsSelection.EnableAppearanceFocusedCell = false;
        view.OptionsView.ShowGroupPanel = false;
        view.OptionsView.ShowIndicator = false;
        view.OptionsView.RowAutoHeight = false;
        view.OptionsView.ColumnAutoWidth = false;
        view.RowHeight = 40;
        view.Appearance.HeaderPanel.Font = GridHeading;
        view.Appearance.HeaderPanel.BackColor = Quiet;
        view.Appearance.HeaderPanel.ForeColor = SoftInk;
        view.Appearance.Row.Font = FieldFont;
        view.Appearance.Row.ForeColor = Ink;
        view.Appearance.FocusedRow.BackColor = Color.MistyRose;
        view.Appearance.FocusedRow.ForeColor = Ink;
        view.CustomColumnDisplayText += (_, e) =>
        {
            if (e.Column.FieldName == "IsActive" && e.Value is bool active)
                e.DisplayText = !active ? "Pasif" : e.ListSourceRowIndex >= 0 &&
                    view.GetRow(e.ListSourceRowIndex) is ProductDto { CategoryActive: false } ? "Kategori pasif" : "Aktif";
            if (e.Column.FieldName == "Price" && e.Value is decimal price)
                e.DisplayText = Money(price);
        };
    }

    private static void ConfigureColumns(GridView view, bool categories)
    {
        view.PopulateColumns();
        foreach (DevExpress.XtraGrid.Columns.GridColumn column in view.Columns) column.Visible = false;
        if (categories)
        {
            SetColumn(view, "Name", "Kategori Adı", 320);
            SetColumn(view, "IsActive", "Durum", 160);
        }
        else
        {
            SetColumn(view, "Name", "Ürün Adı", 280);
            SetColumn(view, "CategoryName", "Kategori", 200);
            SetColumn(view, "IsActive", "Durum", 160);
            SetColumn(view, "Price", "Fiyat", 170, true);
        }
    }

    private static void SetColumn(GridView view, string field, string caption, int width, bool right = false)
    {
        var column = view.Columns[field];
        if (column == null) return;
        column.Visible = true;
        column.Caption = caption;
        column.VisibleIndex = view.VisibleColumns.Count;
        column.Width = width;
        column.MinWidth = width;
        if (field == "IsActive")
        {
            var editor = view.GridControl.RepositoryItems.OfType<DevExpress.XtraEditors.Repository.RepositoryItemTextEdit>().FirstOrDefault();
            if (editor == null)
            {
                editor = new DevExpress.XtraEditors.Repository.RepositoryItemTextEdit();
                view.GridControl.RepositoryItems.Add(editor);
            }
            column.ColumnEdit = editor;
        }
        if (right) column.AppearanceCell.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Far;
    }
#endif

    private static int? IdOf(object? item) => item switch { CategoryDto c => c.Id, ProductDto p => p.Id, _ => null };

    private void UpdateSelection()
    {
        if (binding) return;
        Grid.Invalidate();
#if DEVEXPRESS
        (categoryMode ? categoryDevView : productDevView).Invalidate();
#endif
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
        categoryNavigation.SetBounds(P(16), P(116), Width - P(32), P(64));
        int gridTop = categoryMode ? P(116) : P(184);
        var gridBounds = new Rectangle(P(16), gridTop, Width - P(32), Math.Max(0, Height - gridTop - P(76)));
#if DEVEXPRESS
        productDevGrid.Bounds = categoryDevGrid.Bounds = gridBounds;
#else
        productGrid.Bounds = categoryGrid.Bounds = gridBounds;
#endif
        empty.SetBounds(P(24), gridTop + P(44), Width - P(48), Math.Max(0, gridBounds.Height - P(56)));
    }
}
