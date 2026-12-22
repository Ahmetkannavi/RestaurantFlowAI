using RestaurantFlowAI.Business;
using static RestaurantFlowAI.UI.Theme;

namespace RestaurantFlowAI.UI;

internal abstract class OperationsPage : UserControl
{
    private readonly Label status = new() { Dock = DockStyle.Bottom, Height = 32, TextAlign = ContentAlignment.MiddleLeft };
    private readonly TableLayoutPanel columns = new() { Dock = DockStyle.Fill, RowCount = 1, BackColor = Canvas };
    public bool Busy { get; private set; }

    protected OperationsPage(string name)
    {
        Name = name;
        BackColor = Canvas;
        Font = FieldFont;
        Controls.AddRange([columns, status]);
    }

    protected void SetContent(Control content)
    {
        columns.Hide();
        content.Dock = DockStyle.Fill;
        Controls.Add(content);
        status.SendToBack();
    }

    protected void Column(string title, float weight, Control content, params Control[] tools)
    {
        int i = columns.ColumnCount++;
        columns.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, weight));
        var panel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2 + tools.Length,
            Padding = new Padding(10), Margin = new Padding(0, 0, 8, 0), BackColor = Paper
        };
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        var titleLabel = new Label { Text = title, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, Font = GridHeading };
        panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
        panel.Controls.Add(titleLabel, 0, 0);
        for (int row = 0; row < tools.Length; row++)
        {
            panel.RowStyles.Add(new RowStyle(SizeType.Absolute, tools[row] is Label ? 42 : 38));
            tools[row].Dock = DockStyle.Fill;
            panel.Controls.Add(tools[row], 0, row + 1);
        }
        panel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        content.Dock = DockStyle.Fill;
        panel.Controls.Add(content, 0, panel.RowCount - 1);
        columns.Controls.Add(panel, i, 0);
    }

    protected static ListBox List(string name) => new()
    {
        Name = name, AccessibleName = name, IntegralHeight = false, BorderStyle = BorderStyle.None,
        HorizontalScrollbar = true, BackColor = Paper
    };

    protected static ActionButton Action(string text, Symbol symbol, EventHandler click, bool primary = false)
    {
        var button = new ActionButton(text, symbol, primary ? ActionStyle.Primary : ActionStyle.Secondary);
        button.Click += click;
        return button;
    }

    protected void Message(string text, bool failure = false)
    {
        status.Text = text;
        status.ForeColor = failure ? Accent : SoftInk;
    }

    protected async Task Run(Func<Task> operation)
    {
        if (Busy || IsDisposed) return;
        Busy = true;
        try { await operation(); }
        catch (Exception ex) { if (!IsDisposed) Message(Feedback.Error(ex), true); }
        finally { Busy = false; }
    }

    public Task ReloadAsync() => Run(ReadAsync);
    protected abstract Task ReadAsync();
}
