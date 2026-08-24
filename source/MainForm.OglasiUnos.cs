namespace OutreachTracker;

/// Unos uz oglas: caption i brojke rezultata. Oba panela cuvaju
/// "prljavo" stanje da izmjena ne nestane kad se promijeni izbor.
public partial class MainForm
{
    private Panel BuildCaptionPanel()
    {
        var host = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent };

        txtCaption.Font = Theme.Msg;
        txtCaption.BackColor = Theme.Surface;
        txtCaption.ForeColor = Theme.Text;
        txtCaption.Dock = DockStyle.Fill;
        txtCaption.TextChanged += (s, e) => { if (!_fillingCap) SetCapDirty(true); };

        var wrap = new Card
        { Dock = DockStyle.Fill, Radius = 6, Padding = new Padding(10, 8, 8, 8), Margin = new Padding(0, 4, 0, 0) };
        wrap.Controls.Add(txtCaption);

        var bar = new Panel { Dock = DockStyle.Bottom, Height = 46, BackColor = Color.Transparent };
        var save = new FlatBtn(Lang.T("ads.saveCaption"), BtnKind.Primary, 150) { Dock = DockStyle.Right, Height = 32 };
        save.Click += (s, e) => SaveCaption();
        btnSaveCap = save;
        var hint = new Label
        {
            Text = Lang.T("ads.captionHint"),
            Dock = DockStyle.Left, Width = 300, Font = Theme.Small, ForeColor = Theme.Muted,
            BackColor = Color.Transparent, TextAlign = ContentAlignment.MiddleLeft
        };
        bar.Controls.Add(hint);
        bar.Controls.Add(save);

        host.Controls.Add(wrap);
        host.Controls.Add(bar);
        return host;
    }

    private FlatBtn? btnSaveCap;

    private void SetCapDirty(bool dirty)
    {
        _capDirty = dirty;
        if (btnSaveCap != null)
        {
            btnSaveCap.Text = dirty ? Lang.T("ads.saveCaptionDirty") : Lang.T("ads.saveCaption");
            btnSaveCap.Invalidate();
        }
    }

    private void SaveCaption()
    {
        var a = SelectedAd();
        if (a == null) { Nag(Lang.T("ads.pickInTable")); return; }
        if (SaveCaptionFor(a.FolderPath)) { Reload(); Say(Lang.T("ads.savedCaption", a.Name)); }
    }

    private bool SaveCaptionFor(string folderPath)
    {
        var a = _ads.FirstOrDefault(x => x.FolderPath == folderPath);
        if (a == null) return false;

        var before = a.Caption;
        a.Caption = txtCaption.Text;
        try { _repo.SaveAd(a); }
        catch (Exception ex) { Nag(Lang.T("ads.cannotWriteCaption", ex.Message)); a.Caption = before; return false; }

        var folder = a.FolderPath;
        var capFile = a.CaptionFile;
        var name = a.Name;
        PushUndo($"caption: {name}", () =>
        {
            var tmp = new Ad { FolderPath = folder, CaptionFile = capFile, Name = name, Caption = before };
            _repo.SaveAd(tmp);
        });

        SetCapDirty(false);
        return true;
    }

    /// Polja za brojke oglasa.
    private Panel BuildResultsPanel()
    {
        var host = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent };

        var grid = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 5 * 34 + 6,
            ColumnCount = 4,
            BackColor = Color.Transparent
        };
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 108));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 86));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 116));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        for (int r = 0; r < 5; r++) grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));

        var fields = AdResults.Fields;
        for (int i = 0; i < fields.Length; i++)
        {
            var (key, label) = fields[i];
            var nf = new NumField(78);
            _resFields[key] = nf;

            var lab = new Label
            {
                Text = label,
                AutoSize = false, Width = 104, Height = 30,
                Font = Theme.Small, ForeColor = Theme.Muted, BackColor = Color.Transparent,
                TextAlign = ContentAlignment.MiddleLeft, Margin = new Padding(0, 0, 4, 4)
            };

            grid.Controls.Add(lab, (i / 5) * 2, i % 5);
            grid.Controls.Add(nf, (i / 5) * 2 + 1, i % 5);
        }

        foreach (var nf in _resFields.Values)
            nf.Box.TextChanged += (s, e) => { if (!_fillingRes) MarkResDirty(); };
        txtAdNotes.TextChanged += (s, e) => { if (!_fillingRes) MarkResDirty(); };

        lblRate.Dock = DockStyle.Top;
        lblRate.Height = 30;
        lblRate.Font = Theme.SmallB;
        lblRate.ForeColor = Theme.Accent;
        lblRate.BackColor = Color.Transparent;
        lblRate.TextAlign = ContentAlignment.MiddleLeft;

        var notesLab = new Label
        {
            Text = Lang.T("ads.notes"), Dock = DockStyle.Top, Height = 24,
            Font = Theme.Small, ForeColor = Theme.Muted, BackColor = Color.Transparent,
            TextAlign = ContentAlignment.BottomLeft
        };
        txtAdNotes.Font = Theme.Body;
        txtAdNotes.BackColor = Theme.Surface;
        txtAdNotes.ForeColor = Theme.Text;
        var notesWrap = new Card
        { Dock = DockStyle.Fill, Radius = 6, Padding = new Padding(9, 7, 8, 7), Margin = new Padding(0, 4, 0, 0) };
        txtAdNotes.Dock = DockStyle.Fill;
        notesWrap.Controls.Add(txtAdNotes);

        var saveBar = new Panel { Dock = DockStyle.Bottom, Height = 46, BackColor = Color.Transparent };
        var btnSave = new FlatBtn(Lang.T("ads.saveResults"), BtnKind.Primary, 160) { Dock = DockStyle.Right, Height = 32 };
        btnSave.Click += (s, e) => SaveResults();
        btnSaveRes = btnSave;
        var btnClear = new FlatBtn(Lang.T("ads.clear"), BtnKind.Quiet, 90) { Dock = DockStyle.Right, Height = 32 };
        btnClear.Click += (s, e) => ClearResultFields();
        saveBar.Controls.Add(btnSave);
        saveBar.Controls.Add(btnClear);

        var mid = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent };
        mid.Controls.Add(notesWrap);
        mid.Controls.Add(notesLab);

        host.Controls.Add(mid);
        host.Controls.Add(saveBar);
        host.Controls.Add(lblRate);
        host.Controls.Add(grid);
        return host;
    }

    private void FillResFields(Ad? a)
    {
        _fillingRes = true;
        _fillingCap = true;
        try
        {
            foreach (var (key, _) in AdResults.Fields)
                if (_resFields.TryGetValue(key, out var nf))
                    nf.Box.Text = a?.Results.Get(key) ?? "";
            txtAdNotes.Text = a?.Results.Read ?? "";
            txtCaption.Text = a?.Caption ?? "";
        }
        finally { _fillingRes = false; _fillingCap = false; }
        SetResDirty(false);
        SetCapDirty(false);
    }

    private void MarkResDirty() => SetResDirty(true);

    private void SetResDirty(bool dirty)
    {
        _resDirty = dirty;
        if (btnSaveRes != null)
        {
            btnSaveRes.Text = dirty ? Lang.T("ads.saveResultsDirty") : Lang.T("ads.saveResults");
            btnSaveRes.Invalidate();
        }
    }

    private void ClearResultFields()
    {
        foreach (var nf in _resFields.Values) nf.Box.Text = "";
        txtAdNotes.Text = "";
        lblRate.Text = "";
        Say(Lang.T("ads.cleared"));
    }

    private void SaveResults()
    {
        var a = SelectedAd();
        if (a == null) { Nag(Lang.T("ads.pickInTable")); return; }
        if (SaveResultsFor(a.FolderPath)) { Reload(); Say(Lang.T("ads.savedResults", a.Name)); }
    }

    /// Upisuje ono sto je trenutno u poljima u zadati folder oglasa.
    private bool SaveResultsFor(string folderPath)
    {
        var a = _ads.FirstOrDefault(x => x.FolderPath == folderPath);
        if (a == null) return false;

        var beforeRes = new AdResults();
        foreach (var (key, _) in AdResults.Fields) beforeRes.Set(key, a.Results.Get(key));
        var name = a.Name;

        foreach (var (key, _) in AdResults.Fields)
            if (_resFields.TryGetValue(key, out var nf)) a.Results.Set(key, nf.Box.Text);
        a.Results.Read = txtAdNotes.Text.Trim();
        a.Notes = a.Results.Read;

        var beforeFile = _repo.Snapshot();
        try { _repo.SaveEntry(a); }
        catch (Exception ex) { Nag(Lang.T("dialog.cannotWriteDb", ex.Message)); return false; }

        PushUndo($"rezultati: {name}", () => _repo.Restore(beforeFile));

        SetResDirty(false);
        return true;
    }
}
