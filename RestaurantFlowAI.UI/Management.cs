using System.Globalization;
using RestaurantFlowAI.Business;
using static RestaurantFlowAI.UI.Theme;

namespace RestaurantFlowAI.UI;

internal abstract class ManagementPage : Card
{
    protected readonly ActionButton AddButton = new("Yeni", Symbol.Add) { Name = "Add" };
    protected readonly ActionButton EditButton = new("Düzenle", Symbol.Edit, ActionStyle.Secondary) { Name = "Edit" };
    protected readonly ActionButton Toggle = new("Pasife Al", Symbol.Power, ActionStyle.Secondary) { Name = "Toggle" };
    protected readonly ActionButton DeleteButton = new("Sil", Symbol.Delete, ActionStyle.Destructive) { Name = "Delete" };
    protected readonly Label Summary = new() { ForeColor = SoftInk, Font = FieldFont, TextAlign = ContentAlignment.MiddleLeft };
    private readonly Label message = new() { Name = "Message", Font = FieldFont, TextAlign = ContentAlignment.MiddleLeft };
    public bool Busy { get; private set; }

    protected ManagementPage(string name, string title) : base(title)
    {
        Name = name;
        Visible = false;
        Controls.AddRange([AddButton, Summary, message, EditButton, Toggle, DeleteButton]);
        AddButton.TabIndex = 4;
        EditButton.TabIndex = 7;
        Toggle.TabIndex = 8;
        DeleteButton.TabIndex = 9;
    }

    protected static ComboBox Choice(string name, string title, params string[] options)
    {
        var box = new ComboBox { Name = name, AccessibleName = title, Font = FieldFont, DropDownStyle = ComboBoxStyle.DropDownList };
        box.Items.AddRange(options);
        if (options.Length > 0) box.SelectedIndex = 0;
        return box;
    }

    protected void DescribeSelection(string text)
    {
        message.ForeColor = SoftInk;
        message.Text = text;
        message.AutoEllipsis = true;
    }

    protected void SetActions(bool editable, bool active)
    {
        EditButton.Enabled = Toggle.Enabled = DeleteButton.Enabled = editable;
        Toggle.Text = active ? "Pasife Al" : "Aktif Et";
    }

    protected override void DrawContent(Graphics g, float w, float h)
    {
        using var pen = new Pen(Border);
        g.DrawLine(pen, 16, h - 68, w - 16, h - 68);
    }

    protected virtual int MessageInset => 18;

    protected override void OnLayout(LayoutEventArgs e)
    {
        base.OnLayout(e);
        if (message == null) return;
        int y = Height - this.Px(56);
        AddButton.SetBounds(Width - this.Px(180), this.Px(12), this.Px(164), this.Px(44));
        DeleteButton.SetBounds(Width - this.Px(108), y, this.Px(92), this.Px(44));
        Toggle.SetBounds(Width - this.Px(250), y, this.Px(134), this.Px(44));
        EditButton.SetBounds(Width - this.Px(388), y, this.Px(130), this.Px(44));
        message.SetBounds(this.Px(MessageInset), y, Math.Max(0, Width - this.Px(MessageInset + 398)), this.Px(44));
    }

    protected abstract Task ReadAsync();
    protected virtual Task AfterChangeAsync() => Task.CompletedTask;

    public async Task ReloadAsync(Action? change = null, string result = "")
    {
        if (Busy || IsDisposed) return;
        Busy = true;
        Enabled = false;
        message.ForeColor = SoftInk;
        message.Text = change == null ? "Liste yenileniyor…" : "Kaydediliyor…";
        bool saved = result != "";
        try
        {
            if (change != null)
            {
                saved = false;
                await Task.Run(change);
                saved = true;
            }
            if (IsDisposed) return;
            if (saved) await AfterChangeAsync();
            if (IsDisposed) return;
            await ReadAsync();
            if (!IsDisposed && result.Length > 0) message.Text = result;
        }
        catch (Exception ex)
        {
            if (IsDisposed) return;
            message.ForeColor = Accent;
            message.Text = (saved ? "Kaydedildi. Liste yenilenemedi. " : "") + Feedback.Error(ex);
        }
        finally
        {
            Busy = false;
            if (!IsDisposed) Enabled = true;
        }
    }

    protected async Task ChangeAsync(string label, bool confirm, Action change)
    {
        if (Busy || (confirm && !Feedback.Confirm(FindForm()!, label))) return;
        await ReloadAsync(change, "Liste güncellendi.");
    }
}

internal sealed class EditDialog : Form
{
    private readonly Label error = new() { Name = "Validation", ForeColor = Accent, Font = FieldFont };
    private readonly ActionButton save = new("Kaydet", Symbol.Complete) { Name = "Save" };
    private readonly ActionButton cancel = new("Vazgeç", Symbol.Back, ActionStyle.Secondary)
        { Name = "Cancel", DialogResult = DialogResult.Cancel };
    private readonly List<Control> inputs = [];
    private readonly int fieldsTop;

    public EditDialog(string title, string? information = null)
    {
        SuspendLayout();
        fieldsTop = information == null ? 64 : 112;
        Text = title;
        BackColor = Paper;
        Font = FieldFont;
        AutoScaleMode = AutoScaleMode.Dpi;
        AutoScaleDimensions = new SizeF(96, 96);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = ShowInTaskbar = false;
        Controls.Add(new Label { Text = title, Font = Brand,
            Bounds = new Rectangle(20, 16, 400, 34), ForeColor = Ink });
        if (information != null)
            Controls.Add(new Label { Name = "Information", Text = information, ForeColor = SoftInk,
                Bounds = new Rectangle(22, 54, 396, 52) });
    }

    public T Field<T>(string label, T input) where T : Control
    {
        int top = fieldsTop + inputs.Count * 70;
        Controls.Add(new Label { Text = label, Font = GridHeading, ForeColor = SoftInk, Bounds = new Rectangle(22, top, 396, 23) });
        input.SetBounds(24, top + 24, 392, 30);
        input.TabIndex = inputs.Count;
        input.AccessibleName = label;
        inputs.Add(input);
        Controls.Add(input);
        return input;
    }

    public TextBox Input(string name, string label, string value = "")
    {
        var box = Feedback.Field(label);
        box.Name = name;
        box.Text = value;
        return Field(label, box);
    }

    public bool Submit(Control? owner, Func<Action> prepare)
    {
        int top = fieldsTop + inputs.Count * 70;
        ClientSize = new Size(440, top + 120);
        error.SetBounds(22, top, 396, 52);
        save.SetBounds(282, top + 58, 134, 44);
        cancel.SetBounds(142, top + 58, 132, 44);
        save.TabIndex = inputs.Count;
        cancel.TabIndex = inputs.Count + 1;
        Controls.AddRange([error, save, cancel]);
        ResumeLayout(true);
        AcceptButton = save;
        CancelButton = cancel;
        Shown += (_, _) => (inputs.FirstOrDefault(c => c.TabStop) ?? save).Focus();
        FormClosing += (_, e) => e.Cancel = !save.Enabled;
        save.Click += async (_, _) =>
        {
            if (!save.Enabled) return;
            try
            {
                var change = prepare();
                save.Enabled = cancel.Enabled = false;
                foreach (var item in inputs) item.Enabled = false;
                error.Text = "";
                await Task.Run(change);
                DialogResult = DialogResult.OK;
            }
            catch (Exception ex)
            {
                error.Text = Feedback.Error(ex);
            }
            finally
            {
                save.Enabled = cancel.Enabled = true;
                foreach (var item in inputs) item.Enabled = true;
                if (DialogResult != DialogResult.OK && !inputs.Any(c => c.Focused)) (inputs.FirstOrDefault(c => c.TabStop) ?? save).Focus();
            }
        };
        return ShowDialog(owner?.FindForm()) == DialogResult.OK;
    }

    public static decimal Price(TextBox box)
    {
        var text = box.Text.Trim();
        if (decimal.TryParse(text, NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign, Turkish, out var price)
            && (!text.Contains(',') || text.Length - text.IndexOf(',') is 2 or 3)) return price;
        box.Focus();
        throw new BusinessException("Fiyatı virgülle ve en fazla iki ondalık basamakla girin. Örnek: 125,50");
    }
}
