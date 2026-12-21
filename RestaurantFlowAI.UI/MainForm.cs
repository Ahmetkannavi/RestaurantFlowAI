using RestaurantFlowAI.Business;
using static RestaurantFlowAI.UI.Theme;

namespace RestaurantFlowAI.UI;

public partial class MainForm : Form
{
    private readonly IDashboardService service;
    private readonly Sidebar menu;
    private readonly PageHeader header = new();
    private readonly Dashboard dashboard = new();
    private readonly MessagePanel notice = new();
    private readonly MenuPage? catalog;
    private readonly TablePage? tables;
    private int current;
    private Task? dashboardRefresh;
    private string? error;
    private string date = RestaurantTime.Local(DateTime.UtcNow).ToString("d MMMM yyyy • dddd", Turkish);

    public MainForm() : this(new RestaurantServices(), RestaurantServices.CreateReadOnlyDashboard()) { }

    public MainForm(RestaurantServices services, IDashboardService? overview = null) : this(overview ?? services.Dashboard)
    {
        catalog = new MenuPage(services.Categories, services.Products) { TabIndex = 2 };
        tables = new TablePage(services.Tables, services.Orders, RefreshAfterTableChangeAsync) { TabIndex = 2 };
        Controls.AddRange([catalog, tables]);
    }

    private ManagementPage? Management => current switch { 1 => catalog, 2 => tables, _ => null };

    public MainForm(IDashboardService service)
    {
        this.service = service;
        InitializeComponent();
        BackColor = Canvas;
        DoubleBuffered = true;
        menu = new Sidebar(i => Navigate(i)) { TabIndex = 0 };
        header.TabIndex = 1;
        dashboard.TabIndex = notice.TabIndex = 2;
        header.Reload.Click += async (_, _) =>
        {
            if (Management is { } page) await page.ReloadAsync();
            else await RefreshAsync();
        };
        notice.Back.Click += (_, _) => Navigate(0, true);
        Controls.AddRange([menu, header, dashboard, notice]);
        Navigate(0);
    }

    protected override async void OnShown(EventArgs e)
    {
        base.OnShown(e);
        await RefreshAsync();
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        var area = Screen.FromControl(this).WorkingArea;
        if (Width >= area.Width || Height >= area.Height) WindowState = FormWindowState.Maximized;
    }

    protected override void OnLayout(LayoutEventArgs e)
    {
        base.OnLayout(e);
        if (menu == null || WindowState == FormWindowState.Minimized) return;
        var w = ClientSize.Width;
        var h = ClientSize.Height;
        var gap = this.Px(w < this.Px(1150) ? 16 : Inset);
        int side = Math.Clamp(w * 155 / 800, this.Px(210), this.Px(288));
        int top = Math.Clamp(h * 61 / 480, this.Px(76), this.Px(106));
        menu.SetBounds(0, 0, side, h);
        header.SetBounds(side + gap, 0, w - side - 2 * gap, top);
        dashboard.Bounds = notice.Bounds = new Rectangle(header.Left, top, header.Width, h - top - gap);
        if (catalog != null) catalog.Bounds = dashboard.Bounds;
        if (tables != null) tables.Bounds = dashboard.Bounds;
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData == Keys.F5 && (current == 0 || Management != null))
        {
            header.Reload.PerformClick();
            return true;
        }
        if ((keyData & Keys.Modifiers) == Keys.Alt && (keyData & Keys.KeyCode) is >= Keys.D1 and <= Keys.D7)
        {
            Navigate((keyData & Keys.KeyCode) - Keys.D1, true);
            return true;
        }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    private void Navigate(int index, bool focus = false)
    {
        if (Management is { Busy: true } && index != current) return;
        bool changed = current != index;
        current = index;
        var page = menu.SelectPage(index, focus);
        Text = $"{page.Title} — RestaurantFlow AI";
        header.ShowTitle(page.Title, date);
        header.Reload.Visible = index == 0 || Management != null;
        if (catalog != null) catalog.Visible = index == 1;
        if (tables != null) tables.Visible = index == 2;
        if (Management is { } management)
        {
            notice.Visible = dashboard.Visible = false;
            if (changed) _ = management.ReloadAsync();
            return;
        }
        if (changed && current == 0 && catalog != null) _ = RefreshAsync();
        if (index != 0)
            notice.Display(page.Icon, "Bu ekran henüz hazır değil", $"{page.Title} işlevleri sonraki aşamada eklenecek.", true);
        else if (error != null)
            notice.Display(Symbol.Warning, "Kontrol paneli yüklenemedi", error + " Yeniden denemek için F5’e basın.", false);
        else if (!dashboard.Loaded)
            notice.Display(Symbol.Clock, "Kontrol paneli yükleniyor", "Siparişler ve masa bilgileri okunuyor.", false);

        bool showData = index == 0 && error == null && dashboard.Loaded;
        dashboard.Visible = showData;
        notice.Visible = !showData;
    }

    private Task RefreshAsync() =>
        dashboardRefresh is { IsCompleted: false } ? dashboardRefresh : dashboardRefresh = ReadDashboardAsync();

    private async Task RefreshAfterTableChangeAsync()
    {
        if (dashboardRefresh is { IsCompleted: false } pending) await pending;
        await RefreshAsync();
    }

    private async Task ReadDashboardAsync()
    {
        if (IsDisposed || Disposing) return;
        bool restoreFocus = header.Reload.Focused;
        header.Reload.Enabled = false;
        header.Reload.Text = "Okunuyor";
        header.SetUpdate("Yenileniyor…");
        try
        {
            var data = await Task.Run(service.Get);
            if (IsDisposed || Disposing) return;
            dashboard.Bind(data);
            date = data.Today.ToString("d MMMM yyyy • dddd", Turkish);
            header.SetUpdate(RestaurantTime.Local(DateTime.UtcNow).ToString("HH:mm:ss", Turkish));
            error = null;
        }
        catch (Exception ex)
        {
            if (IsDisposed || Disposing) return;
            error = Feedback.Error(ex);
            header.SetUpdate("Yenilenemedi");
        }
        finally
        {
            if (!IsDisposed && !Disposing)
            {
                header.Reload.Enabled = true;
                header.Reload.Text = "Yenile";
                Navigate(current);
                if (restoreFocus && current == 0 && !menu.ContainsFocus) header.Reload.Focus();
            }
        }
    }
}
