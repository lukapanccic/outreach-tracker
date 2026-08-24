namespace OutreachTracker;

/// Stranica "Kontakti": tabela, filter, poruka i sve izmjene kontakta.
public partial class MainForm
{
    // ================= kontakti =================

    private Panel BuildContacts()
    {
        var page = new Panel { Dock = DockStyle.Fill, BackColor = Theme.PageBg };

        var head = PageHead(Lang.T("contacts.title"),
            MakeBtn(Lang.T("contacts.delete"), BtnKind.Danger, DeleteContact),
            MakeBtn(Lang.T("contacts.openMessage"), BtnKind.Default, OpenMessageFile),
            MakeBtn(Lang.T("contacts.followUpSent"), BtnKind.Default, MarkFollowUp),
            MakeBtn(Lang.T("contacts.sentToday"), BtnKind.Default, MarkSent),
            MakeBtn(Lang.T("contacts.edit"), BtnKind.Default, () => EditContact(Selected())),
            MakeBtn(Lang.T("contacts.add"), BtnKind.Primary, () => EditContact(null)));

        var filterBar = new Panel { Dock = DockStyle.Top, Height = 46, BackColor = Theme.PageBg };
        cmbFilter.DropDownStyle = ComboBoxStyle.DropDownList;
        cmbFilter.FlatStyle = FlatStyle.Flat;
        cmbFilter.Font = Theme.Body;
        cmbFilter.BackColor = Theme.Surface;
        cmbFilter.ForeColor = Theme.Text;
        cmbFilter.Width = 190;
        cmbFilter.Items.Add(Lang.T("contacts.filterAll"));
        cmbFilter.Items.Add(Lang.T("contacts.filterDue"));
        foreach (var s in Contact.Statuses) cmbFilter.Items.Add(Lang.StatusDisplay(s));
        cmbFilter.SelectedIndex = 0;
        cmbFilter.SelectedIndexChanged += (s, e) => { if (!_busy) ApplyFilter(); };

        txtSearch.BorderStyle = BorderStyle.None;
        txtSearch.Font = Theme.Body;
        txtSearch.BackColor = Theme.Surface;
        txtSearch.ForeColor = Theme.Text;
        txtSearch.PlaceholderText = Lang.T("contacts.searchPlaceholder");
        txtSearch.TextChanged += (s, e) => { if (!_busy) ApplyFilter(); };

        var searchCard = new Card { Width = 280, Height = 32, Padding = new Padding(11, 7, 8, 6), Margin = new Padding(0, 3, 0, 0) };
        txtSearch.Dock = DockStyle.Fill;
        searchCard.Controls.Add(txtSearch);

        var fl = new FlowLayoutPanel { Dock = DockStyle.Fill, BackColor = Theme.PageBg, WrapContents = false, Padding = new Padding(0, 4, 0, 0) };
        cmbFilter.Margin = new Padding(0, 4, 10, 0);
        fl.Controls.Add(cmbFilter);
        fl.Controls.Add(searchCard);
        filterBar.Controls.Add(fl);

        Theme.StyleGrid(gridContacts, ContactPill);
        gridContacts.ShowCellToolTips = true;
        gridContacts.Dock = DockStyle.Fill;
        gridContacts.RowPrePaint += ContactsRowPrePaint;
        gridContacts.SelectionChanged += (s, e) => ShowMessage();
        gridContacts.CellDoubleClick += (s, e) => { if (e.RowIndex >= 0) EditContact(Selected()); };

        var split = new SplitContainer
        {
            Dock = DockStyle.Fill, Orientation = Orientation.Vertical,
            BackColor = Theme.PageBg, SplitterWidth = 14
        };
        split.Panel1.BackColor = Theme.PageBg;
        split.Panel2.BackColor = Theme.PageBg;
        split.Panel1.Controls.Add(GridCard(gridContacts));

        var msgCard = new Card { Dock = DockStyle.Fill, Padding = new Padding(16, 0, 12, 14) };
        lblMsgTitle.Dock = DockStyle.Top;
        lblMsgTitle.Height = 38;
        lblMsgTitle.Font = Theme.H2;
        lblMsgTitle.ForeColor = Theme.Text;
        lblMsgTitle.BackColor = Color.Transparent;
        lblMsgTitle.TextAlign = ContentAlignment.MiddleLeft;
        lblMsgTitle.Text = Lang.T("contacts.message.title");

        lblMsgFile.Dock = DockStyle.Top;
        lblMsgFile.Height = 20;
        lblMsgFile.Font = Theme.Small;
        lblMsgFile.ForeColor = Theme.Muted;
        lblMsgFile.BackColor = Color.Transparent;

        rtbMessage.Dock = DockStyle.Fill;
        rtbMessage.ReadOnly = true;
        rtbMessage.BorderStyle = BorderStyle.None;
        rtbMessage.BackColor = Theme.Surface;
        rtbMessage.ForeColor = Theme.Text;
        rtbMessage.Font = Theme.Msg;

        msgCard.Controls.Add(rtbMessage);
        msgCard.Controls.Add(lblMsgFile);
        msgCard.Controls.Add(lblMsgTitle);
        split.Panel2.Controls.Add(msgCard);

        page.Controls.Add(split);
        page.Controls.Add(filterBar);
        page.Controls.Add(head);

        Shown += (s, e) => { try { split.SplitterDistance = (int)(split.Width * 0.63); } catch { } };
        return page;
    }

    private void ContactsRowPrePaint(object? sender, DataGridViewRowPrePaintEventArgs e)
    {
        if (e.RowIndex < 0 || e.RowIndex >= _view.Count) return;
        var c = _view[e.RowIndex];
        var row = gridContacts.Rows[e.RowIndex];
        row.DefaultCellStyle.BackColor = c.IsFollowUpDue() ? Theme.DangerSoft
                                       : c.IsStalePrepared() ? Theme.WarnSoft
                                       : Theme.Surface;
        row.DefaultCellStyle.SelectionBackColor = c.IsFollowUpDue()
            ? Theme.DangerSelected : Theme.AccentSoft;
    }

    private (Color fg, Color bg)? ContactPill(DataGridViewCellPaintingEventArgs e)
    {
        var name = gridContacts.Columns[e.ColumnIndex].Name;
        var txt = e.FormattedValue?.ToString() ?? "";
        if (txt.Length == 0) return null;
        if (name == "Status") return Theme.StatusColors(Lang.StatusCanonical(txt));
        if (name == "Čeka" && e.RowIndex < _view.Count)
            return _view[e.RowIndex].IsFollowUpDue()
                ? (Theme.Danger, Theme.DangerSelected)
                : (Theme.Muted, Theme.NeutralSoft);
        return null;
    }

    private void ApplyFilter()
    {
        IEnumerable<Contact> q = _contacts;
        var sel = cmbFilter.SelectedItem?.ToString() ?? Lang.T("contacts.filterAll");
        if (sel == Lang.T("contacts.filterDue")) q = q.Where(c => c.IsFollowUpDue());
        else if (sel != Lang.T("contacts.filterAll")) q = q.Where(c => c.Status == Lang.StatusCanonical(sel));

        var s = txtSearch.Text.Trim();
        if (s.Length > 0)
        {
            var n = Repository.Strip(s);
            q = q.Where(c => Repository.Strip(c.Firma).Contains(n) || Repository.Strip(c.Nalog).Contains(n));
        }

        _view = q.OrderByDescending(c => c.IsFollowUpDue())
                 .ThenByDescending(c => c.DatePrepared)
                 .ThenBy(c => c.Firma).ToList();

        gridContacts.DataSource = _view.Select(c => new
        {
            c.Firma,
            c.Nalog,
            Kanal = Lang.KanalDisplay(c.Kanal),
            Status = Lang.StatusDisplay(c.Status),
            Poslato = string.IsNullOrEmpty(c.SentDate) ? "—" : c.SentDate,
            Čeka = c.Status == "poslato" && c.SentDateParsed != null ? c.DaysWaiting() + "d" : "",
            Odgovor = c.Response.Replace("\n", " ")
        }).ToList();

        if (gridContacts.Columns.Count > 0)
        {
            gridContacts.Columns["Firma"]!.FillWeight = 158;
            gridContacts.Columns["Firma"]!.HeaderText = Lang.T("contacts.col.firma");
            gridContacts.Columns["Nalog"]!.FillWeight = 106;
            gridContacts.Columns["Nalog"]!.HeaderText = Lang.T("contacts.col.nalog");
            gridContacts.Columns["Kanal"]!.FillWeight = 122;
            gridContacts.Columns["Kanal"]!.HeaderText = Lang.T("contacts.col.kanal");
            gridContacts.Columns["Status"]!.FillWeight = 92;
            gridContacts.Columns["Status"]!.HeaderText = Lang.T("contacts.col.status");
            gridContacts.Columns["Poslato"]!.FillWeight = 94;
            gridContacts.Columns["Poslato"]!.HeaderText = Lang.T("contacts.col.poslato");
            gridContacts.Columns["Čeka"]!.FillWeight = 48;
            gridContacts.Columns["Čeka"]!.HeaderText = Lang.T("contacts.col.ceka");
            gridContacts.Columns["Odgovor"]!.FillWeight = 100;
            gridContacts.Columns["Odgovor"]!.HeaderText = Lang.T("contacts.col.odgovor");
            gridContacts.Columns["Poslato"]!.DefaultCellStyle.ForeColor = Theme.Muted;
        }
        ShowMessage();
    }

    private Contact? Selected()
    {
        int i = gridContacts.CurrentRow?.Index ?? -1;
        return i >= 0 && i < _view.Count ? _view[i] : null;
    }

    private void ShowMessage()
    {
        var c = Selected();
        if (c == null)
        {
            lblMsgTitle.Text = Lang.T("contacts.message.title");
            lblMsgFile.Text = "";
            rtbMessage.Text = Lang.T("contacts.message.pick");
            rtbMessage.ForeColor = Theme.Muted;
            return;
        }
        lblMsgTitle.Text = c.Firma;
        rtbMessage.ForeColor = Theme.Text;
        try
        {
            var (file, bodyText) = _repo.LoadMessage(c);
            lblMsgFile.Text = file;
            rtbMessage.Text = bodyText;
        }
        catch (Exception ex) { lblMsgFile.Text = ""; rtbMessage.Text = Lang.T("contacts.message.error", ex.Message); }
    }

    // ---- izmjene kontakata ----
    // Uvijek: procitaj fajl ponovo, nadji red po kljucu, pa upisi.
    // Objektne reference ne prezive Reload (modalni dijalog ga okine).

    private bool MutateByKey(string key, string undoLabel, Func<Contact, bool> change)
    {
        var fresh = _repo.LoadContacts();
        int i = fresh.FindIndex(x => x.Key == key);
        if (i < 0)
        {
            Nag(Lang.T("contacts.noLongerExists"));
            Reload();
            return false;
        }
        if (!change(fresh[i])) return false;
        PushUndoTracker(undoLabel);
        _contacts = fresh;
        Persist();
        return true;
    }

    private void EditContact(Contact? c)
    {
        bool isNew = c == null;
        var oldKey = c?.Key;
        var w = isNew ? new Contact { DatePrepared = DateTime.Today.ToString("yyyy-MM-dd") } : Clone(c!);

        using var f = new ContactEditForm(w, _repo, isNew);
        if (f.ShowDialog(this) != DialogResult.OK) return;
        if (string.IsNullOrWhiteSpace(f.Result.Firma)) { Nag(Lang.T("contacts.firmaRequired")); return; }

        var fresh = _repo.LoadContacts();

        if (isNew)
        {
            if (fresh.Any(x => x.Key == f.Result.Key) &&
                !Ask.Confirm(this, Lang.T("contacts.alreadyExists.title"),
                    Lang.T("contacts.alreadyExists.msg", f.Result.Firma),
                    Lang.T("contacts.alreadyExists.ok")))
                return;

            PushUndoTracker($"dodat {f.Result.Firma}");
            fresh.Add(f.Result);
            _contacts = fresh;
            Persist();
            Say(Lang.T("contacts.added", f.Result.Firma));
            return;
        }

        int i = fresh.FindIndex(x => x.Key == oldKey);
        if (i < 0)
        {
            Nag(Lang.T("contacts.noLongerExists"));
            Reload();
            return;
        }

        PushUndoTracker($"izmjena: {f.Result.Firma}");
        fresh[i] = f.Result;
        _contacts = fresh;
        Persist();
        Say(Lang.T("contacts.saved", f.Result.Firma));
    }

    private static Contact Clone(Contact c) => new()
    {
        DatePrepared = c.DatePrepared, Firma = c.Firma, Nalog = c.Nalog, Kanal = c.Kanal,
        Status = c.Status, SentDate = c.SentDate, FollowUpSentDate = c.FollowUpSentDate,
        Response = c.Response, MessageFile = c.MessageFile
    };

    private void DeleteContact()
    {
        var c = Selected();
        if (c == null) { Nag(Lang.T("contacts.pickInTable")); return; }

        var firma = c.Firma;
        var key = c.Key;

        if (!Ask.Confirm(this, Lang.T("contacts.delete.title"),
                Lang.T("contacts.delete.msg", firma),
                Lang.T("contacts.delete.ok"), danger: true))
            return;

        var fresh = _repo.LoadContacts();
        int i = fresh.FindIndex(x => x.Key == key);
        if (i < 0)
        {
            Nag(Lang.T("contacts.noLongerExists"));
            Reload();
            return;
        }

        PushUndoTracker($"obrisan {firma}");
        fresh.RemoveAt(i);
        _contacts = fresh;
        Persist();
        Say(Lang.T("contacts.deleted", firma));
    }

    private void MarkSent()
    {
        var c = Selected();
        if (c == null) { Nag(Lang.T("contacts.pickInTable")); return; }
        DoMarkSent(c);
    }

    private void DoMarkSent(Contact c)
    {
        if (c.Status == "poslato" && !string.IsNullOrEmpty(c.SentDate) &&
            !Ask.Confirm(this, Lang.T("contacts.alreadySent.title"),
                Lang.T("contacts.alreadySent.msg", c.Firma, c.SentDate), Lang.T("contacts.alreadySent.ok")))
            return;

        if (c.Status is "odgovorio" or "gotovo" or "odbio" &&
            !Ask.Confirm(this, Lang.T("contacts.checkStatus.title"),
                Lang.T("contacts.checkStatus.msg", c.Firma, Lang.StatusDisplay(c.Status), Lang.StatusDisplay("poslato")),
                Lang.T("contacts.checkStatus.ok")))
            return;

        if (!Ask.Confirm(this, Lang.T("contacts.sentToday.title"),
                Lang.T("contacts.sentToday.msg", c.Firma, Lang.KanalDisplay(c.Kanal)), Lang.T("contacts.sentToday.ok")))
            return;

        var firma = c.Firma;
        if (MutateByKey(c.Key, $"poslato: {firma}", x =>
        {
            x.Status = "poslato";
            x.SentDate = DateTime.Today.ToString("yyyy-MM-dd");
            return true;
        }))
            Say(Lang.T("contacts.markedSent", firma));
    }

    private void MarkFollowUp()
    {
        var c = Selected();
        if (c == null) { Nag(Lang.T("contacts.pickInTable")); return; }
        DoMarkFollowUp(c);
    }

    private void DoMarkFollowUp(Contact c)
    {
        if (c.Status != "poslato")
        {
            Nag(Lang.T("contacts.notSentStatus", c.Firma, Lang.StatusDisplay(c.Status)));
            return;
        }
        if (!Ask.Confirm(this, Lang.T("contacts.followUp.title"),
                Lang.T("contacts.followUp.msg", c.Firma), Lang.T("contacts.followUp.ok")))
            return;

        var firma = c.Firma;
        if (MutateByKey(c.Key, $"follow-up: {firma}", x =>
        {
            x.FollowUpSentDate = DateTime.Today.ToString("yyyy-MM-dd");
            return true;
        }))
            Say(Lang.T("contacts.followUp.done", firma));
    }

    private void OpenMessageFile()
    {
        var c = Selected();
        if (c == null || string.IsNullOrWhiteSpace(c.MessageFile)) { Nag(Lang.T("contacts.noMessageFile")); return; }
        var p = Path.Combine(_repo.OutreachDir, c.MessageFile.Replace('/', Path.DirectorySeparatorChar));
        if (!File.Exists(p)) { Nag(Lang.T("contacts.fileMissing", p)); return; }
        OpenPath(p);
    }
}
