using System.Diagnostics;
using RestaurantFlowAI.Business;
using static RestaurantFlowAI.UI.Theme;

namespace RestaurantFlowAI.UI;

internal enum ActionStyle { Primary, Secondary, Destructive, Navigation }

internal sealed class ActionButton : Button
{
    private readonly ActionStyle style;
    private readonly Symbol symbol;
    private bool over, pressed, selected;

    public ActionButton(string text, Symbol icon, ActionStyle style = ActionStyle.Primary)
    {
        this.style = style;
        symbol = icon;
        Text = text;
        Cursor = Cursors.Hand;
        FlatStyle = FlatStyle.Flat;
        DoubleBuffered = true;
        UseMnemonic = false;
        Height = this.Px(ButtonHeight);
    }

    public void SelectPage(bool current)
    {
        selected = current;
        AccessibleDescription = current ? "Seçili sayfa" : null;
        Invalidate();
    }

    protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); over = true; Invalidate(); }
    protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); over = false; Invalidate(); }
    protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); pressed = true; Invalidate(); }
    protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); pressed = false; Invalidate(); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        var (w, h) = g.Prepare(this);
        bool nav = style == ActionStyle.Navigation;
        var background = style switch
        {
            ActionStyle.Navigation => selected ? Accent : over || pressed ? DarkRule : Ink,
            ActionStyle.Secondary when selected => Ink,
            ActionStyle.Primary => pressed || over ? Ink : Accent,
            _ => pressed || over ? Quiet : Paper
        };
        var foreground = style switch
        {
            ActionStyle.Navigation => selected || over ? Paper : Border,
            ActionStyle.Secondary when selected => Paper,
            ActionStyle.Primary => Paper,
            ActionStyle.Destructive => Accent,
            _ => Ink
        };
        if (!Enabled) (background, foreground) = (Border, Muted);
        var outline = style is ActionStyle.Destructive or ActionStyle.Secondary ? Border : background;
        g.Clear(Parent?.BackColor ?? Canvas);
        g.Box(new RectangleF(1, 1, w - 2, h - 2), background, 9, outline);
        var font = nav && !selected ? Body : Strong;
        float left = nav ? 12 : Math.Max(8, (w - g.MeasureString(Text, font).Width - 26) / 2);
        g.IconAt(symbol, foreground, left, (h - 20) / 2, 20);
        var start = left + (nav ? 30 : 29);
        g.Write(Text, font, foreground, start, 0, w - start - 4, h);
        if (Focused && ShowFocusCues)
            g.Box(new RectangleF(nav ? 9 : 4, 4, w - (nav ? 14 : 8), h - 8),
                Color.Transparent, 6, nav ? Paper : foreground, nav ? 1.5f : 2);
    }
}

internal static class Feedback
{
    public static string Error(Exception error)
    {
        Trace.TraceError("{0}", error);
        return error is BusinessException ? error.Message : "İşlem tamamlanamadı. Lütfen yeniden deneyin.";
    }

    public static bool Confirm(IWin32Window owner, string question, string acceptText = "Onayla")
    {
        var accept = new TaskDialogButton(acceptText);
        var cancel = new TaskDialogButton("Vazgeç");
        var page = new TaskDialogPage
        {
            Caption = "RestaurantFlow AI", Heading = "İşlemi onaylayın", Text = question,
            Icon = TaskDialogIcon.Warning, AllowCancel = true, Buttons = { accept, cancel }, DefaultButton = cancel
        };
        return TaskDialog.ShowDialog(owner, page) == accept;
    }

    public static TextBox Field(string label, bool search = false) => new()
    {
        Font = FieldFont, ForeColor = Ink, BackColor = Paper, AccessibleName = label,
        PlaceholderText = search ? "Ara…" : "", BorderStyle = BorderStyle.FixedSingle
    };

    public static void ValidateField(ErrorProvider errors, Control field, string? message)
    {
        errors.SetError(field, message ?? "");
        field.AccessibleDescription = message;
        if (!string.IsNullOrEmpty(message)) field.Focus();
    }
}

internal sealed class RecordGrid : DataGridView
{
    [System.ComponentModel.DefaultValue(false)]
    public bool KeepSelection { get; init; }
    public const int RowSize = 26;

    public RecordGrid(string title, params (string Title, int Weight)[] columns)
    {
        AccessibleName = title;
        ReadOnly = true;
        AllowUserToAddRows = AllowUserToDeleteRows = AllowUserToResizeRows = false;
        AllowUserToResizeColumns = false;
        AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        RowHeadersVisible = false;
        MultiSelect = false;
        SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        BorderStyle = BorderStyle.None;
        BackgroundColor = Paper;
        GridColor = Border;
        CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
        ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
        EnableHeadersVisualStyles = false;
        ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
        Font = FieldFont;
        ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
        {
            Font = GridHeading, BackColor = Quiet, ForeColor = SoftInk, SelectionBackColor = Quiet,
            SelectionForeColor = Ink, Padding = new Padding(6, 0, 6, 0)
        };
        DefaultCellStyle = new DataGridViewCellStyle
        {
            ForeColor = Ink, BackColor = Paper, SelectionBackColor = Paper, SelectionForeColor = Ink,
            Padding = new Padding(6, 0, 6, 0), WrapMode = DataGridViewTriState.False
        };
        foreach (var column in columns)
            Columns.Add(new DataGridViewTextBoxColumn { HeaderText = column.Title, FillWeight = column.Weight,
                SortMode = DataGridViewColumnSortMode.NotSortable });
        Columns[^1].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
        Columns[^1].HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight;
        DoubleBuffered = true;
    }

    public void ShowRows(IEnumerable<object[]> rows)
    {
        Rows.Clear();
        RowTemplate.Height = this.Px(RowSize);
        foreach (var row in rows) Rows.Add(row);
        ClearSelection();
        TabStop = RowCount > 0;
    }

    protected override void OnCellFormatting(DataGridViewCellFormattingEventArgs e)
    {
        base.OnCellFormatting(e);
        // Odak dışındayken ilk satırın otomatik seçimi durum rengini gizlemesin.
        if (!ContainsFocus && e.CellStyle is { } style)
            style.SelectionForeColor = style.ForeColor;
    }

    protected override void OnEnter(EventArgs e)
    {
        base.OnEnter(e);
        DefaultCellStyle.SelectionBackColor = Ink;
        DefaultCellStyle.SelectionForeColor = Paper;
    }

    protected override void OnLeave(EventArgs e)
    {
        base.OnLeave(e);
        DefaultCellStyle.SelectionBackColor = KeepSelection ? Color.MistyRose : Paper;
        DefaultCellStyle.SelectionForeColor = Ink;
    }
}
