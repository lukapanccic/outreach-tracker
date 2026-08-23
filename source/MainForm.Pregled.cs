namespace OutreachTracker;

/// Stranica "Pregled": brojke, follow-up i zaboravljeni kontakti.
public partial class MainForm
{
    // ================= pregled =================    // ================= pregled =================

    private Panel BuildDashboard()
    {
        var page = new Panel { Dock = DockStyle.Fill, BackColor = Theme.PageBg };

        var head = PageHead(Lang.T("dash.title"),
            MakeBtn(Lang.T("dash.openFolder"), BtnKind.Default, () => OpenPath(_repo.Root)),
            MakeBtn(Lang.T("dash.exportMd"), BtnKind.Default, ExportMd),
            MakeBtn(Lang.T("dash.changeFolder"), BtnKind.Quiet, ChangeRoot));

        var stats = new TableLayoutPanel
        { Dock = DockStyle.Top, Height = 112, ColumnCount = 4, RowCount = 1, BackColor = Theme.PageBg };
        for (int i = 0; i < 4; i++) stats.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
        foreach (var (sc, i) in new[] { scToday, scWeek, scRate, scDue }.Select((s, i) => (s, i)))
        {
            sc.Dock = DockStyle.Fill;
            sc.Margin = new Padding(i == 0 ? 0 : 6, 0, i == 3 ? 0 : 6, 16);
            stats.Controls.Add(sc, i, 0);
        }

        SetupMiniGrid(gridDue, "Dana");
        SetupMiniGrid(gridStale, "Stoji");

        var lists = new TableLayoutPanel
        { Dock = DockStyle.Top, Height = 260, ColumnCount = 2, RowCount = 1, BackColor = Theme.PageBg };
        lists.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 52));
        lists.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 48));

        StyleEmpty(lblDueEmpty, Lang.T("dash.noneWaitingReminder"));
        StyleEmpty(lblStaleEmpty, Lang.T("dash.noneStale"));

        var cDue = GridCard(gridDue, Lang.T("dash.dueToday"));
        cDue.Controls.Add(lblDueEmpty);
        lblDueEmpty.BringToFront();
        cDue.Margin = new Padding(0, 0, 6, 0);

        var cStale = GridCard(gridStale, Lang.T("dash.stalePrepared"));
        cStale.Controls.Add(lblStaleEmpty);
        lblStaleEmpty.BringToFront();
        cStale.Margin = new Padding(6, 0, 0, 0);

        lists.Controls.Add(cDue, 0, 0);
        lists.Controls.Add(cStale, 1, 0);

        var adsBar = new Card { Dock = DockStyle.Top, Height = 58, Margin = new Padding(0) };
        lblAdsSummary.Dock = DockStyle.Fill;
        lblAdsSummary.Font = Theme.Body;
        lblAdsSummary.ForeColor = Theme.Text;
        lblAdsSummary.BackColor = Color.Transparent;
        lblAdsSummary.TextAlign = ContentAlignment.MiddleLeft;
        lblAdsSummary.Padding = new Padding(16, 0, 0, 0);
        adsBar.Controls.Add(lblAdsSummary);

        var mid = new Panel { Dock = DockStyle.Fill, BackColor = Theme.PageBg };
        mid.Controls.Add(adsBar);
        mid.Controls.Add(new Panel { Dock = DockStyle.Top, Height = 12, BackColor = Theme.PageBg });
        mid.Controls.Add(lists);
        _listsPanel = lists;

        page.Controls.Add(mid);
        page.Controls.Add(stats);
        page.Controls.Add(head);
        return page;
    }

    private static void StyleEmpty(Label l, string text)
    {
        l.Text = text;
        l.Dock = DockStyle.Fill;
        l.Font = Theme.Body;
        l.ForeColor = Theme.Muted;
        l.BackColor = Theme.Surface;
        l.TextAlign = ContentAlignment.MiddleCenter;
        l.Visible = false;
    }

    private void SetupMiniGrid(DataGridView g, string badgeCol)
    {
        Theme.StyleGrid(g, e =>
            g.Columns[e.ColumnIndex].Name == badgeCol
                ? (badgeCol == "Dana" ? (Theme.Danger, Theme.DangerSoft) : (Theme.Warn, Theme.WarnSoft))
                : ((Color, Color)?)null);
        g.Dock = DockStyle.Fill;
        g.ColumnHeadersVisible = false;
        g.RowTemplate.Height = 36;
    }

    private void UpdateDashboard()
    {
        var today = DateTime.Today;
        var m = Metrics.Compute(_contacts, today);
        _due = m.Due;
        _stale = m.Stale;

        scToday.Set(m.SentToday.ToString(), Lang.T("dash.goalPerDay", Metrics.DnevniCilj),
            m.SentToday >= Metrics.DnevniCilj ? Theme.Success : m.SentToday == 0 ? Theme.Danger : Theme.Text);
        scWeek.Set(m.SentWeek.ToString(), Lang.T("dash.goalPerWeek", Metrics.SedmicniCilj),
            m.SentWeek >= Metrics.SedmicniCilj ? Theme.Success : Theme.Text);
        scRate.Set(m.TotalSent == 0 ? "–" : $"{m.Rate:0}%", Lang.T("dash.ofSent", m.Responded, m.TotalSent),
            m.TotalSent == 0 ? Theme.Muted : Theme.Text);
        scDue.Set(_due.Count.ToString(), _due.Count == 0 ? Lang.T("dash.allClear") : Lang.T("dash.waitingReminder"),
            _due.Count > 0 ? Theme.Danger : Theme.Success);

        gridDue.DataSource = _due.Select(c => new { c.Firma, Kanal = Lang.KanalDisplay(c.Kanal), Dana = c.DaysWaiting() + Lang.T("dash.daysSuffix") }).ToList();
        if (gridDue.Columns.Count > 0)
        {
            gridDue.Columns["Firma"]!.FillWeight = 155;
            gridDue.Columns["Kanal"]!.FillWeight = 85;
            gridDue.Columns["Dana"]!.FillWeight = 60;
        }

        gridStale.DataSource = _stale.Select(c => new
        { c.Firma, Stoji = (today - (c.DatePreparedParsed ?? today)).Days + Lang.T("dash.daysSuffix") }).ToList();
        if (gridStale.Columns.Count > 0)
        {
            gridStale.Columns["Firma"]!.FillWeight = 190;
            gridStale.Columns["Stoji"]!.FillWeight = 60;
        }

        int rows = Math.Max(Math.Max(_due.Count, _stale.Count), 2);
        if (_listsPanel != null) _listsPanel.Height = Math.Min(46 + rows * 36 + 14, 460);

        lblDueEmpty.Visible = _due.Count == 0;
        gridDue.Visible = _due.Count > 0;
        lblStaleEmpty.Visible = _stale.Count == 0;
        gridStale.Visible = _stale.Count > 0;

        lblAdsSummary.Text = Metrics.AdsLine(_ads, _repo.ReadPublishedUpTo(), today);
    }
}
