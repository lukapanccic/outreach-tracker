namespace OutreachTracker;

public class SettingsForm : Form
{
    private readonly TextBox txtDaily = new() { BorderStyle = BorderStyle.None };
    private readonly TextBox txtWeekly = new() { BorderStyle = BorderStyle.None };
    private readonly TextBox txtFollowUp = new() { BorderStyle = BorderStyle.None };
    private readonly TextBox txtStale = new() { BorderStyle = BorderStyle.None };

    private const int W = 200;

    public SettingsForm()
    {
        Text = Lang.T("settings.title");
        ClientSize = new Size(440, 320);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;
        BackColor = Theme.PageBg;
        Font = Theme.Body;
        HandleCreated += (s, e) => Theme.ApplyTitleBar(Handle);

        var card = new Card { Dock = DockStyle.Fill, Padding = new Padding(20, 16, 20, 16) };
        var t = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, BackColor = Color.Transparent };
        t.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 220));
        t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        void Row(string label, TextBox input)
        {
            t.RowCount++;
            t.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
            t.Controls.Add(Fields.Lab(label));
            t.Controls.Add(Fields.Wrap(input, W));
            input.KeyPress += (s, e) => { if (!char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar)) e.Handled = true; };
        }

        Row(Lang.T("settings.dailyGoal"), txtDaily);
        Row(Lang.T("settings.weeklyGoal"), txtWeekly);
        Row(Lang.T("settings.followUpDays"), txtFollowUp);
        Row(Lang.T("settings.staleDays"), txtStale);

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

        var s2 = Settings.Current;
        txtDaily.Text = s2.DailyGoal.ToString();
        txtWeekly.Text = s2.WeeklyGoal.ToString();
        txtFollowUp.Text = s2.FollowUpDays.ToString();
        txtStale.Text = s2.StaleDays.ToString();
    }

    static int ParseOr(string s, int fallback) => int.TryParse(s.Trim(), out var n) && n > 0 ? n : fallback;

    private void CopyBack()
    {
        var cur = Settings.Current;
        Settings.Save(new Settings
        {
            DailyGoal = ParseOr(txtDaily.Text, cur.DailyGoal),
            WeeklyGoal = ParseOr(txtWeekly.Text, cur.WeeklyGoal),
            FollowUpDays = ParseOr(txtFollowUp.Text, cur.FollowUpDays),
            StaleDays = ParseOr(txtStale.Text, cur.StaleDays),
        });
    }
}
