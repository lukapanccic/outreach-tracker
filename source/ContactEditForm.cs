namespace OutreachTracker;

public class ContactEditForm : Form
{
    public Contact Result { get; private set; }

    private readonly TextBox txtDate = new() { BorderStyle = BorderStyle.None };
    private readonly TextBox txtFirma = new() { BorderStyle = BorderStyle.None };
    private readonly TextBox txtNalog = new() { BorderStyle = BorderStyle.None };
    private readonly ComboBox cmbKanal = new() { FlatStyle = FlatStyle.Flat, DropDownStyle = ComboBoxStyle.DropDown };
    private readonly ComboBox cmbStatus = new() { FlatStyle = FlatStyle.Flat, DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly TextBox txtSent = new() { BorderStyle = BorderStyle.None };
    private readonly TextBox txtFu = new() { BorderStyle = BorderStyle.None };
    private readonly TextBox txtResp = new() { BorderStyle = BorderStyle.None, Multiline = true, ScrollBars = ScrollBars.Vertical };
    private readonly ComboBox cmbMsg = new() { FlatStyle = FlatStyle.Flat, DropDownStyle = ComboBoxStyle.DropDown };

    private const int W = 340;

    public ContactEditForm(Contact? existing, Repository repo, bool isNew = false)
    {
        Result = existing ?? new Contact { DatePrepared = DateTime.Today.ToString("yyyy-MM-dd") };
        Text = (isNew || existing == null) ? Lang.T("form.newContact") : Lang.T("form.editContact");
        ClientSize = new Size(560, 600);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;
        BackColor = Theme.PageBg;
        Font = Theme.Body;
        HandleCreated += (s, e) => Theme.ApplyTitleBar(Handle);

        cmbKanal.Items.AddRange(Contact.Kanali.Select(Lang.KanalDisplay).ToArray());
        cmbStatus.Items.AddRange(Contact.Statuses.Select(Lang.StatusDisplay).ToArray());
        foreach (var f in repo.ListPorukeFiles()) cmbMsg.Items.Add(f);

        var card = new Card { Dock = DockStyle.Fill, Padding = new Padding(20, 16, 20, 16) };

        var t = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            BackColor = Color.Transparent,
            AutoScroll = false
        };
        t.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 162));
        t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        void Row(string label, Control input, int h = 32)
        {
            t.RowCount++;
            t.RowStyles.Add(new RowStyle(SizeType.Absolute, h + 10));
            t.Controls.Add(Fields.Lab(label));
            t.Controls.Add(Fields.Wrap(input, W, h));
        }

        Row(Lang.T("field.datePrepared"), txtDate);
        Row(Lang.T("field.firma"), txtFirma);
        Row(Lang.T("field.nalog"), txtNalog);
        Row(Lang.T("field.kanal"), cmbKanal);
        Row(Lang.T("field.status"), cmbStatus);
        Row(Lang.T("field.sent"), txtSent);
        Row(Lang.T("field.followUpSent"), txtFu);
        Row(Lang.T("field.response"), txtResp, 72);
        Row(Lang.T("field.messageFile"), cmbMsg);

        card.Controls.Add(t);

        var bar = new Panel { Dock = DockStyle.Bottom, Height = 58, BackColor = Theme.PageBg };
        var btnSave = new FlatBtn(Lang.T("form.save"), BtnKind.Primary, 104) { Height = 34 };
        var btnCancel = new FlatBtn(Lang.T("form.cancel"), BtnKind.Default, 96) { Height = 34 };
        var flow = new FlowLayoutPanel
        {
            Dock = DockStyle.Right,
            FlowDirection = FlowDirection.RightToLeft,
            AutoSize = true,
            BackColor = Theme.PageBg,
            Padding = new Padding(0, 12, 0, 0),
            WrapContents = false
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

        txtDate.Text = Result.DatePrepared;
        txtFirma.Text = Result.Firma;
        txtNalog.Text = Result.Nalog;
        cmbKanal.Text = Lang.KanalDisplay(Result.Kanal);
        // ComboBox u DropDownList rezimu se bira preko SelectedIndex.
        // Postavljanje .Text prije nego prozor dobije handle tiho ne uhvati,
        // pa bi citanje nazad vratilo prazno i status bi pao na "pripremljeno".
        var wantCanonical = string.IsNullOrWhiteSpace(Result.Status) ? "pripremljeno" : Result.Status.Trim();
        var want = Lang.StatusDisplay(wantCanonical);
        int si = cmbStatus.Items.IndexOf(want);
        if (si < 0) { cmbStatus.Items.Add(want); si = cmbStatus.Items.Count - 1; }
        cmbStatus.SelectedIndex = si;
        txtSent.Text = Result.SentDate;
        txtFu.Text = Result.FollowUpSentDate;
        txtResp.Text = Result.Response;
        cmbMsg.Text = Result.MessageFile;
    }

    private void CopyBack()
    {
        Result.DatePrepared = txtDate.Text.Trim();
        Result.Firma = txtFirma.Text.Trim();
        Result.Nalog = txtNalog.Text.Trim();
        Result.Kanal = Lang.KanalCanonical(cmbKanal.Text.Trim());
        // Ako iz bilo kog razloga ne mozemo procitati izbor, zadrzavamo
        // postojeci status umjesto da ga oborimo na "pripremljeno".
        var picked = (cmbStatus.SelectedItem ?? cmbStatus.Items.Cast<object>()
                          .FirstOrDefault(o => string.Equals(o?.ToString(), cmbStatus.Text,
                                                             StringComparison.OrdinalIgnoreCase)))?.ToString();
        if (!string.IsNullOrWhiteSpace(picked)) Result.Status = Lang.StatusCanonical(picked.Trim());
        else if (string.IsNullOrWhiteSpace(Result.Status)) Result.Status = "pripremljeno";
        Result.SentDate = txtSent.Text.Trim();
        Result.FollowUpSentDate = txtFu.Text.Trim();
        Result.Response = txtResp.Text.Trim();
        Result.MessageFile = cmbMsg.Text.Trim();

        if (Result.Status == "poslato" && string.IsNullOrWhiteSpace(Result.SentDate))
            Result.SentDate = DateTime.Today.ToString("yyyy-MM-dd");

        // Popunjen datum slanja znaci da je poruka otisla - "pripremljeno" tu nema smisla.
        if (Result.Status == "pripremljeno" && !string.IsNullOrWhiteSpace(Result.SentDate))
            Result.Status = "poslato";
        if (!string.IsNullOrWhiteSpace(Result.Response) && Result.Status == "poslato")
            Result.Status = "odgovorio";
    }
}
