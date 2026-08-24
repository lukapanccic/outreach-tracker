namespace OutreachTracker;

public class AdEditForm : Form
{
    public Ad Result { get; private set; }
    public bool IsNew { get; }

    private readonly TextBox txtDate = new() { BorderStyle = BorderStyle.None };
    private readonly TextBox txtName = new() { BorderStyle = BorderStyle.None };
    private readonly TextBox txtCaption = new() { BorderStyle = BorderStyle.None, Multiline = true, ScrollBars = ScrollBars.Vertical };
    private readonly TextBox txtNotes = new() { BorderStyle = BorderStyle.None, Multiline = true, ScrollBars = ScrollBars.Vertical };

    private const int W = 330;

    public AdEditForm(Ad? existing, bool isNew = false)
    {
        IsNew = isNew || existing == null;
        Result = existing ?? new Ad { Date = DateTime.Today.ToString("yyyy-MM-dd") };
        Text = IsNew ? Lang.T("form.newAd") : Lang.T("form.editAd");
        ClientSize = new Size(560, 560);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;
        BackColor = Theme.PageBg;
        Font = Theme.Body;
        HandleCreated += (s, e) => Theme.ApplyTitleBar(Handle);

        var card = new Card { Dock = DockStyle.Fill, Padding = new Padding(20, 16, 20, 16) };
        var t = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, BackColor = Color.Transparent };
        t.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 160));
        t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        void Row(string label, Control input, int h = 32)
        {
            t.RowCount++;
            t.RowStyles.Add(new RowStyle(SizeType.Absolute, h + 10));
            t.Controls.Add(Fields.Lab(label));
            t.Controls.Add(Fields.Wrap(input, W, h));
        }

        Row(Lang.T("field.date"), txtDate);
        Row(Lang.T("field.adName"), txtName);
        Row(Lang.T("field.caption"), txtCaption, 140);
        Row(Lang.T("field.notesResults"), txtNotes, 90);

        if (!IsNew)
        {
            txtDate.ReadOnly = true;
            txtName.ReadOnly = true;
            txtDate.ForeColor = Theme.Muted;
            txtName.ForeColor = Theme.Muted;
            t.RowCount++;
            t.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
            t.Controls.Add(Fields.Lab(Lang.T("field.folder")));
            t.Controls.Add(new Label
            {
                Text = Result.FolderName,
                AutoSize = false, Width = W, Height = 26,
                Font = Theme.Small, ForeColor = Theme.Muted,
                BackColor = Color.Transparent, TextAlign = ContentAlignment.MiddleLeft
            });
        }

        card.Controls.Add(t);

        var bar = new Panel { Dock = DockStyle.Bottom, Height = 58, BackColor = Theme.PageBg };
        var btnSave = new FlatBtn(Lang.T("form.save"), BtnKind.Primary, 104) { Height = 34 };
        var btnCancel = new FlatBtn(Lang.T("form.cancel"), BtnKind.Default, 96) { Height = 34 };
        var flow = new FlowLayoutPanel
        {
            Dock = DockStyle.Right, FlowDirection = FlowDirection.RightToLeft, AutoSize = true,
            BackColor = Theme.PageBg, Padding = new Padding(0, 12, 0, 0), WrapContents = false
        };
        flow.Controls.Add(btnSave);
        flow.Controls.Add(btnCancel);
        bar.Controls.Add(flow);

        btnSave.DialogResult = DialogResult.OK;
        btnCancel.DialogResult = DialogResult.Cancel;
        btnSave.Click += (s, e) => CopyBack();
        AcceptButton = btnSave;
        CancelButton = btnCancel;

        var host = new Panel { Dock = DockStyle.Fill, Padding = new Padding(22, 0, 22, 0), BackColor = Theme.PageBg };
        host.Controls.Add(card);
        host.Controls.Add(bar);
        host.Controls.Add(Fields.Title(Text));

        Controls.Add(host);
        Controls.Add(new Panel { Dock = DockStyle.Bottom, Height = 14, BackColor = Theme.PageBg });

        txtDate.Text = Result.Date;
        txtName.Text = Result.Name;
        txtCaption.Text = Result.Caption;
        txtNotes.Text = Result.Notes;
    }

    private void CopyBack()
    {
        Result.Date = txtDate.Text.Trim();
        Result.Name = txtName.Text.Trim();
        Result.Caption = txtCaption.Text.Trim();
        Result.Notes = txtNotes.Text.Trim();
    }
}
