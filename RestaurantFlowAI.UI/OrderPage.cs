using RestaurantFlowAI.Business;
using RestaurantFlowAI.Domain;
using static RestaurantFlowAI.UI.Theme;

namespace RestaurantFlowAI.UI;

internal sealed partial class OrderPage : OperationsPage
{
    private readonly RestaurantServices services;
    private readonly bool waiterLayout;
    private readonly string availableTableLabel;
    private readonly ListBox tables = List("Masalar");
    private readonly ListBox products = List("Satışa açık ürünler");
    private readonly ComboBox categories = new() { DropDownStyle = ComboBoxStyle.DropDownList, AccessibleName = "Kategori" };
    private readonly TextBox search = Feedback.Field("Ürün ara", true);
    private readonly RecordGrid lines = new("Sipariş kalemleri", ("Ürün", 38), ("Adet", 13), ("Birim", 24), ("Tutar", 25))
        { KeepSelection = true };
    private readonly Label account = new() { TextAlign = ContentAlignment.MiddleLeft };
    private readonly List<OrderLineDto> draft = [];
    private IReadOnlyList<ProductDto> menu = [];
    private IReadOnlyList<TableDto> tableRows = [];
    private OrderDto? order;
    private int? tableId;
    private bool binding;
    private readonly ActionButton add, send, plus, minus, remove, cancel, pay;
    public bool HasDraft => draft.Count > 0;

    public OrderPage(RestaurantServices services, Action<int> openPayment, bool waiterLayout = false,
        string availableTableLabel = "Boş") : base("OrderPage")
    {
        this.services = services;
        this.waiterLayout = waiterLayout;
        this.availableTableLabel = availableTableLabel;
        add = Action("Ürünü Ekle", Symbol.Add, async (_, _) =>
        {
            if (products.SelectedItem is not Choice<ProductDto> product) return;
            await ChangeAsync(() => Add(product.Item));
        }, true);
        send = Action("Mutfağa Gönder", Symbol.Kitchen, async (_, _) =>
        {
            if (tableId is not int id || order != null || draft.Count == 0) return;
            var confirmed = draft.ToArray();
            await Run(async () =>
            {
                await Task.Run(() => services.Orders.Send(id, confirmed));
                draft.Clear();
                await ReadAsync();
                Message("Sipariş mutfağa gönderildi.");
            });
        }, true);
        plus = Action("Adedi Artır", Symbol.Add, async (_, _) => await EditSelectedLineAsync(1));
        minus = Action("Adedi Azalt", Symbol.Menu, async (_, _) => await EditSelectedLineAsync(-1));
        remove = Action("Kalemi Çıkar", Symbol.Delete, async (_, _) => await EditSelectedLineAsync(0));
        cancel = Action("Siparişi İptal Et", Symbol.Delete, async (_, _) =>
        {
            if (Busy || order is not { } row) return;
            if (!Feedback.Confirm(FindForm()!, $"Sipariş #{row.Id} iptal edilsin mi? Ödenmemiş tutar {Money(row.Total)}. Ödeme kaydedilmez.",
                    "Siparişi İptal Et")) return;
            await ChangeAsync(() => services.Orders.CancelConfirmed(row));
        });
        pay = Action("Hesabı Aç", Symbol.Card, (_, _) =>
        {
            if (!Busy && order is { Status: OrderStatus.Ready } row) openPayment(row.Id);
        });
        if (waiterLayout) BuildWaiterLayout();
        else
        {
            Column("Masa Durumu", 24, tables);
            Column("Ürün Seçimi", 29, products, search, categories, add);
            Column("Geçerli Sipariş", 47, lines, account, send, plus, minus, remove, cancel, pay);
        }
        tables.SelectedIndexChanged += async (_, _) =>
        {
            if (!binding && tables.SelectedItem is Choice<TableDto> selected)
                await SelectAsync(selected.Item.Id);
        };
        categories.SelectedIndexChanged += (_, _) => { if (!binding) Filter(); };
        search.TextChanged += (_, _) => Filter();
        products.DoubleClick += (_, _) => add.PerformClick();
        products.SelectedIndexChanged += (_, _) => UpdateActions();
        lines.SelectionChanged += (_, _) => UpdateActions();
        UpdateActions();
    }

    private async Task SelectAsync(int id)
    {
        if (id == tableId) return;
        if (Busy || (draft.Count > 0 && !Feedback.Confirm(FindForm()!, "Gönderilmemiş taslak silinsin ve masa değiştirilsin mi?")))
        {
            if (!waiterLayout) RestoreSelection();
            return;
        }
        draft.Clear();
        tableId = id;
        selectedLineIndex = -1;
        order = null;
        await ReloadAsync();
    }

    private void RestoreSelection()
    {
        binding = true;
        try { tables.SelectedIndex = tableRows.ToList().FindIndex(x => x.Id == tableId); }
        finally { binding = false; }
    }

    protected override async Task ReadAsync()
    {
        var selectedCategory = (categories.SelectedItem as Choice<int?>)?.Item;
        var id = tableId;
        var view = await Task.Run(() => (Tables: services.Tables.List(), Products: services.Products.List().Where(p => p.CanOrder).ToArray(),
            Categories: services.Categories.List().Where(c => c.IsActive).ToArray(),
            Order: id is int key ? services.Orders.ActiveForTable(key) : null));
        if (IsDisposed) return;
        order = view.Order;
        bool tablesChanged = !tableRows.SequenceEqual(view.Tables);
        tableRows = view.Tables;
        menu = view.Products;
        binding = true;
        try
        {
            if (waiterLayout)
            {
                if (tablesChanged) RenderWaiterTables();
            }
            else
            {
                tables.Items.Clear();
                foreach (var t in tableRows) tables.Items.Add(new Choice<TableDto>(t, $"Masa {t.TableNumber} · {t.StatusLabel}"));
                tables.SelectedIndex = tableRows.ToList().FindIndex(t => t.Id == id);
            }
            var choices = new[] { new Choice<int?>(null, "Tüm kategoriler") }
                .Concat(view.Categories.Select(c => new Choice<int?>(c.Id, c.Name))).ToArray();
            if (!categories.Items.Cast<Choice<int?>>().SequenceEqual(choices))
            {
                categories.Items.Clear();
                categories.Items.AddRange(choices);
                categories.SelectedItem = choices.FirstOrDefault(c => c.Item == selectedCategory) ?? choices[0];
            }
        }
        finally { binding = false; }
        Filter();
        Display();
    }

    private void Filter()
    {
        var id = (categories.SelectedItem as Choice<int?>)?.Item;
        string query = search.Text.Trim();
        var filtered = menu.Where(p => (id == null || p.CategoryId == id) &&
            Turkish.CompareInfo.IndexOf(p.Name, query, System.Globalization.CompareOptions.IgnoreCase) >= 0).ToArray();
        if (waiterLayout)
        {
            RenderWaiterProducts(filtered);
            return;
        }
        var previous = (products.SelectedItem as Choice<ProductDto>)?.Item.Id;
        products.BeginUpdate();
        try
        {
            products.Items.Clear();
            foreach (var row in filtered)
            {
                int index = products.Items.Add(new Choice<ProductDto>(row, $"{row.Name} · {Money(row.Price)}"));
                if (row.Id == previous) products.SelectedIndex = index;
            }
        }
        finally { products.EndUpdate(); }
        UpdateActions();
    }

    private void Display()
    {
        if (waiterLayout)
        {
            DisplayWaiter();
            UpdateActions();
            return;
        }
        var selected = lines.CurrentRow?.Tag as OrderLineDto;
        lines.Rows.Clear();
        foreach (var row in order?.Items ?? draft)
        {
            int index = lines.Rows.Add(row.ProductName, row.Quantity, Money(row.UnitPrice), Money(row.Subtotal));
            lines.Rows[index].Tag = row;
            if (selected != null && (ReferenceEquals(row, selected) || row.Id > 0 && row.Id == selected.Id))
                lines.CurrentCell = lines.Rows[index].Cells[0];
        }
        var table = tableRows.FirstOrDefault(t => t.Id == tableId);
        var total = order ?? new OrderDto(0, 0, 0, default, null, OrderStatus.Pending, null, draft);
        account.Text = table == null ? "Masa seçin." : !table.IsActive ? $"Masa {table.TableNumber} · Pasif" :
            $"{(order is null ? $"Masa {table.TableNumber} · Taslak" : $"#{order.Id} · Masa {order.TableNumber} · {order.StatusLabel}")}\nToplam {Money(total.Total)}";
        UpdateActions();
    }

    private async Task ChangeAsync(Action change) => await Run(async () =>
    {
        await Task.Run(change);
        await ReadAsync();
        Message("Sipariş güncellendi.");
    });

    private void Add(ProductDto product)
    {
        if (order is { } row)
        {
            services.Orders.Add(row.Id, product.Id, 1);
            return;
        }
        draft.Add(new OrderLineDto(0, product.Id, product.Name, 1, product.Price));
    }

    private async Task EditSelectedLineAsync(int delta)
    {
        if (lines.CurrentRow?.Tag is OrderLineDto line) await EditLineAsync(line, delta);
    }

    private async Task EditLineAsync(OrderLineDto line, int delta)
    {
        await ChangeAsync(() =>
        {
            int quantity = line.Quantity + delta;
            if (order is { } row)
            {
                if (delta == 0 || quantity == 0) services.Orders.Remove(row.Id, line.Id);
                else services.Orders.ChangeQuantity(row.Id, line.Id, quantity);
            }
            else
            {
                int index = draft.FindIndex(x => ReferenceEquals(x, line));
                if (index < 0) return;
                if (delta == 0 || quantity == 0) draft.RemoveAt(index);
                else draft[index] = line with { Quantity = quantity };
            }
        });
    }

    private void UpdateActions()
    {
        bool editable = CanEdit;
        add.Enabled = editable && products.SelectedItem != null;
        send.Enabled = editable && order == null && draft.Count > 0;
        plus.Enabled = minus.Enabled = remove.Enabled = editable && lines.CurrentRow?.Tag != null;
        cancel.Enabled = order?.Status is OrderStatus.Pending or OrderStatus.Preparing;
        pay.Enabled = order?.Status == OrderStatus.Ready;
        if (waiterLayout) UpdateWaiterActions(editable);
    }

    private bool CanEdit => tableRows.Any(t => t.Id == tableId && t.IsActive) &&
        (order == null || order.Status == OrderStatus.Pending);
}

internal sealed record Choice<T>(T Item, string Text)
{
    public override string ToString() => Text;
}
