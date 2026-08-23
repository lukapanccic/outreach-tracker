using System.Text;

namespace OutreachTracker;

/// Stranica "Oglasi": tabela, pregled slajdova i stanje objave.
public partial class MainForm
{
    private Panel BuildAds()
    {
        var page = new Panel { Dock = DockStyle.Fill, BackColor = Theme.PageBg };

        btnPosted = new FlatBtn(Lang.T("ads.markPosted"), BtnKind.Default, 150);
        btnPosted.Click += (s, e) => TogglePosted();

        var head = PageHead(Lang.T("ads.title"),
            MakeBtn(Lang.T("ads.openFolder"), BtnKind.Default, () => { var a = SelectedAd(); if (a != null) OpenPath(a.FolderPath); }),
            btnPosted,
            MakeBtn(Lang.T("ads.newAd"), BtnKind.Primary, NewAd));

        Theme.StyleGrid(gridAds, e =>
        {
            if (gridAds.Columns[e.ColumnIndex].Name != "Stanje") return null;
            var txt = e.FormattedValue?.ToString() ?? "";
            return txt switch
            {
                _ when txt == Lang.AdState("objavljen") => (Theme.Success, Theme.SuccessSoft),
                _ when txt == Lang.AdState("zakazan") => (Theme.Warn, Theme.WarnSoft),
                _ when txt == Lang.AdState("nije objavljen") => (Theme.Muted, Theme.NeutralSoft),
                _ => ((Color, Color)?)null
            };
        });
        gridAds.ShowCellToolTips = true;
        gridAds.Dock = DockStyle.Fill;
        gridAds.RowTemplate.Height = 36;
        gridAds.SelectionChanged += (s, e) => ShowAd(true);
        gridAds.CellDoubleClick += (s, e) => { if (e.RowIndex >= 0) EditAd(); };

        var split = new SplitContainer
        {
            Dock = DockStyle.Fill, Orientation = Orientation.Vertical,
            BackColor = Theme.PageBg, SplitterWidth = 14
        };
        split.Panel1.BackColor = Theme.PageBg;
        split.Panel2.BackColor = Theme.PageBg;
        split.Panel1.Controls.Add(GridCard(gridAds));

        var right = new SplitContainer
        {
            Dock = DockStyle.Fill, Orientation = Orientation.Horizontal,
            BackColor = Theme.PageBg, SplitterWidth = 12
        };
        right.Panel1.BackColor = Theme.PageBg;
        right.Panel2.BackColor = Theme.PageBg;
        right.Panel1.Controls.Add(BuildPreviewCard());
        right.Panel2.Controls.Add(BuildResultsCard());
        split.Panel2.Controls.Add(right);

        page.Controls.Add(split);
        page.Controls.Add(head);

        Shown += (s, e) =>
        {
            try { split.SplitterDistance = (int)(split.Width * 0.46); } catch { }
            try { right.SplitterDistance = (int)(right.Height * 0.42); } catch { }
        };
        return page;
    }

    private Card BuildPreviewCard()
    {
        var picCard = new Card { Dock = DockStyle.Fill, Padding = new Padding(10, 10, 10, 4) };
        picAd.Dock = DockStyle.Fill;
        picAd.SizeMode = PictureBoxSizeMode.Zoom;
        picAd.BackColor = Color.FromArgb(250, 250, 251);

        var navBar = new TableLayoutPanel
        { Dock = DockStyle.Bottom, Height = 36, ColumnCount = 5, RowCount = 1, BackColor = Color.Transparent };
        navBar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        for (int i = 0; i < 3; i++) navBar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        navBar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));

        var bPrev = new FlatBtn("‹", BtnKind.Default, 32) { Height = 28, Margin = new Padding(0, 3, 6, 0) };
        var bNext = new FlatBtn("›", BtnKind.Default, 32) { Height = 28, Margin = new Padding(6, 3, 0, 0) };
        bPrev.Click += (s, e) => { _slide--; ShowAd(false); };
        bNext.Click += (s, e) => { _slide++; ShowAd(false); };

        lblSlide.AutoSize = false;
        lblSlide.Width = 230;
        lblSlide.Height = 28;
        lblSlide.Margin = new Padding(0, 3, 0, 0);
        lblSlide.Font = Theme.Small;
        lblSlide.ForeColor = Theme.Muted;
        lblSlide.BackColor = Color.Transparent;
        lblSlide.TextAlign = ContentAlignment.MiddleCenter;

        navBar.Controls.Add(new Panel { BackColor = Color.Transparent, Margin = new Padding(0) }, 0, 0);
        navBar.Controls.Add(bPrev, 1, 0);
        navBar.Controls.Add(lblSlide, 2, 0);
        navBar.Controls.Add(bNext, 3, 0);
        navBar.Controls.Add(new Panel { BackColor = Color.Transparent, Margin = new Padding(0) }, 4, 0);

        picCard.Controls.Add(picAd);
        picCard.Controls.Add(navBar);
        return picCard;
    }

    /// Desna donja kartica: naslov oglasa + prebacivanje Rezultati / Caption.
    private Card BuildResultsCard()
    {
        var card = new Card { Dock = DockStyle.Fill, Padding = new Padding(16, 0, 16, 12) };

        lblAdTitle.Dock = DockStyle.Top;
        lblAdTitle.Height = 32;
        lblAdTitle.Font = Theme.H2;
        lblAdTitle.ForeColor = Theme.Text;
        lblAdTitle.BackColor = Color.Transparent;
        lblAdTitle.TextAlign = ContentAlignment.BottomLeft;
        lblAdTitle.Text = Lang.T("ads.title");

        lblAdSub.Dock = DockStyle.Top;
        lblAdSub.Height = 22;
        lblAdSub.Font = Theme.Small;
        lblAdSub.ForeColor = Theme.Muted;
        lblAdSub.BackColor = Color.Transparent;
        lblAdSub.TextAlign = ContentAlignment.MiddleLeft;

        // --- tabovi ---
        var tabs = new Panel { Dock = DockStyle.Top, Height = 42, BackColor = Color.Transparent };
        tabRes = new FlatBtn(Lang.T("ads.results"), BtnKind.Primary, 96) { Height = 30, Location = new Point(0, 6) };
        tabCap = new FlatBtn(Lang.T("ads.caption"), BtnKind.Default, 96) { Height = 30, Location = new Point(102, 6) };
        tabRes.Click += (s, e) => ShowAdTab(true);
        tabCap.Click += (s, e) => ShowAdTab(false);
        tabs.Controls.Add(tabRes);
        tabs.Controls.Add(tabCap);

        panelRes = BuildResultsPanel();
        panelCap = BuildCaptionPanel();
        panelCap.Visible = false;

        card.Controls.Add(panelRes);
        card.Controls.Add(panelCap);
        card.Controls.Add(tabs);
        card.Controls.Add(lblAdSub);
        card.Controls.Add(lblAdTitle);
        return card;
    }

    private void ShowAdTab(bool rezultati)
    {
        if (panelRes == null || panelCap == null || tabRes == null || tabCap == null) return;
        panelRes.Visible = rezultati;
        panelCap.Visible = !rezultati;
        tabRes.Kind = rezultati ? BtnKind.Primary : BtnKind.Default;
        tabCap.Kind = rezultati ? BtnKind.Default : BtnKind.Primary;
        tabRes.Invalidate();
        tabCap.Invalidate();
    }

    private void BindAds()
    {
        gridAds.DataSource = _ads.Select(a => new
        {
            Datum = a.Date,
            Oglas = a.Name,
            Stanje = Lang.AdState(a.Stanje),
            Pregledi = a.Results.Pregledi.Length > 0 ? a.Results.Pregledi : "—",
            NePrat = a.Results.Nepratioci.Length > 0 ? a.Results.Nepratioci + "%" : "—",
            DM = a.Results.Poruke.Length > 0 ? a.Results.Poruke : "—"
        }).ToList();

        if (gridAds.Columns.Count > 0)
        {
            gridAds.Columns["Datum"]!.FillWeight = 100;
            gridAds.Columns["Datum"]!.HeaderText = Lang.T("ads.col.datum");
            gridAds.Columns["Oglas"]!.FillWeight = 168;
            gridAds.Columns["Oglas"]!.HeaderText = Lang.T("ads.col.oglas");
            gridAds.Columns["Stanje"]!.FillWeight = 104;
            gridAds.Columns["Stanje"]!.HeaderText = Lang.T("ads.col.stanje");
            gridAds.Columns["Pregledi"]!.FillWeight = 76;
            gridAds.Columns["Pregledi"]!.HeaderText = Lang.T("ads.col.pregledi");
            gridAds.Columns["NePrat"]!.FillWeight = 62;
            gridAds.Columns["DM"]!.FillWeight = 48;
            gridAds.Columns["DM"]!.HeaderText = Lang.T("ads.col.dm");
            gridAds.Columns["NePrat"]!.HeaderText = Lang.T("ads.col.neprat");
            gridAds.Columns["Datum"]!.DefaultCellStyle.ForeColor = Theme.Muted;
            gridAds.Columns["Pregledi"]!.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            gridAds.Columns["NePrat"]!.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            gridAds.Columns["DM"]!.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
        }
        ShowAd(true);
    }

    private Ad? SelectedAd()
    {
        int i = gridAds.CurrentRow?.Index ?? -1;
        return i >= 0 && i < _ads.Count ? _ads[i] : null;
    }

    private void ShowAd(bool reset)
    {
        var a = SelectedAd();
        if (reset) _slide = 0;

        var folder = a?.FolderPath ?? "";
        bool sameAd = folder == _resAdFolder;

        // Prelazak na drugi oglas sa neupisanim brojkama - ponudi upis.
        if (!sameAd && (_resDirty || _capDirty) && !_promptingRes && _resAdFolder.Length > 0)
        {
            _promptingRes = true;
            try
            {
                var sta = _resDirty && _capDirty ? Lang.T("ads.unsavedChanges.both")
                        : _resDirty ? Lang.T("ads.unsavedChanges.results") : Lang.T("ads.unsavedChanges.caption");
                if (Ask.Confirm(this, Lang.T("ads.unsavedChanges.title"),
                        Lang.T("ads.unsavedChanges.msg", sta, _resAdName),
                        Lang.T("ads.unsavedChanges.ok")))
                {
                    if (_resDirty) SaveResultsFor(_resAdFolder);
                    if (_capDirty) SaveCaptionFor(_resAdFolder);
                }
                else { _resDirty = false; _capDirty = false; }
            }
            finally { _promptingRes = false; }
        }

        var old = picAd.Image;
        picAd.Image = null;
        old?.Dispose();

        if (a == null)
        {
            lblAdTitle.Text = Lang.T("ads.defaultTitle");
            lblAdSub.Text = Lang.T("ads.pickFromTable");
            lblSlide.Text = "";
            lblRate.Text = "";
            FillResFields(null);
            _resAdFolder = ""; _resAdName = "";
            if (btnPosted != null) { btnPosted.Text = Lang.T("ads.markPosted"); btnPosted.Enabled = false; }
            return;
        }

        lblAdTitle.Text = a.Name;
        var upTo = _repo.ReadPublishedUpTo();
        var upToTxt = upTo == null ? Lang.T("ads.notPublishedYet")
                                   : Lang.T("ads.publishedUpTo", upTo.Value);
        lblAdSub.Text = a.Number == null
            ? Lang.T("ads.numberUnreadable")
            : a.IsPosted ? Lang.T("ads.published", upToTxt)
            : a.Stanje == "zakazan" ? Lang.T("ads.scheduledFor", a.Date, upToTxt)
                                    : Lang.T("ads.notPublished", upToTxt);

        if (btnPosted != null)
        {
            btnPosted.Enabled = a.Number != null;
            btnPosted.Text = a.IsPosted ? Lang.T("ads.unmarkPosted") : Lang.T("ads.markPosted");
        }

        // Ako korisnik trenutno kuca u isti oglas, ne gazi mu unos.
        if (!(sameAd && (_resDirty || _capDirty))) FillResFields(a);

        _resAdFolder = a.FolderPath;
        _resAdName = a.Name;

        var per = a.Results.PorukeNa1000();
        var dm = AdResults.Num(a.Results.Poruke) ?? 0;
        if (per != null && dm > 0)
        {
            lblRate.Text = Lang.T("ads.dmPer1000", per.Value);
            lblRate.ForeColor = Theme.Accent;
        }
        else if (!string.IsNullOrWhiteSpace(a.Results.Nepratioci))
        {
            lblRate.Text = Lang.T("ads.percentNonFollowers", a.Results.Nepratioci);
            lblRate.ForeColor = Theme.Muted;
        }
        else lblRate.Text = "";

        if (a.Images.Count == 0) { lblSlide.Text = Lang.T("ads.noPngInFolder"); return; }
        if (_slide < 0) _slide = a.Images.Count - 1;
        if (_slide >= a.Images.Count) _slide = 0;

        try
        {
            using var fs = new FileStream(a.Images[_slide], FileMode.Open, FileAccess.Read);
            using var ms = new MemoryStream();
            fs.CopyTo(ms);
            ms.Position = 0;
            using var tmp = Image.FromStream(ms);
            picAd.Image = new Bitmap(tmp);
            lblSlide.Text = Lang.T("ads.slideCounter", _slide + 1, a.Images.Count, Path.GetFileName(a.Images[_slide]));
        }
        catch (Exception ex) { lblSlide.Text = Lang.T("ads.slideError", ex.Message); }
    }


    /// Objava se ne cuva po oglasu nego kao jedan vodostaj u results.md:
    /// "OBJAVLJENO DO: ad-NN". Pomjeranje tog broja mijenja stanje i drugim
    /// oglasima, pa potvrda mora tacno reci kojima.
    private void TogglePosted()
    {
        var a = SelectedAd();
        if (a == null) { Nag(Lang.T("ads.pickInTable")); return; }
        if (a.Number == null)
        {
            Nag(Lang.T("ads.numberUnreadable2", a.Name));
            return;
        }

        int n = a.Number.Value;
        int? current = _repo.ReadPublishedUpTo();
        int target = a.IsPosted ? n - 1 : n;

        // Koji oglasi mijenjaju stanje ovom promjenom
        int lo = Math.Min(current ?? 0, target) + 1;
        int hi = Math.Max(current ?? 0, target);
        var affected = _ads.Where(x => x.Number != null && x.Number >= lo && x.Number <= hi)
                           .Where(x => x.Number != n)
                           .OrderBy(x => x.Number)
                           .Select(x => x.Name)
                           .ToList();

        bool publishing = !a.IsPosted;
        var msg = new StringBuilder();
        msg.Append(publishing
            ? Lang.T("ads.markPublished.q", a.Name)
            : Lang.T("ads.unmarkPublished.q", a.Name));
        msg.Append(Lang.T("ads.newState", Math.Max(target, 0)));

        if (affected.Count > 0)
        {
            msg.Append(publishing
                ? Lang.T("ads.alsoMarks", string.Join(", ", affected))
                : Lang.T("ads.alsoUnmarks", string.Join(", ", affected)));
        }

        if (!Ask.Confirm(this, publishing ? Lang.T("ads.published.title") : Lang.T("ads.unpublish.title"),
                msg.ToString(), publishing ? Lang.T("ads.markOk") : Lang.T("ads.unmarkOk"),
                danger: !publishing || affected.Count > 0))
            return;

        var before = _repo.Snapshot();
        try { _repo.SetPublishedUpTo(Math.Max(target, 0)); }
        catch (Exception ex) { Nag(Lang.T("dialog.cannotWriteDb", ex.Message)); return; }

        PushUndo($"objava ({a.Name})", () => _repo.Restore(before));

        Reload();
        Say(publishing ? Lang.T("ads.publishedUpToStatus", target) : Lang.T("ads.revertedTo", Math.Max(target, 0)));
    }

    private void EditAd()
    {
        var a = SelectedAd();
        if (a == null) { Nag(Lang.T("ads.pickAd")); return; }
        using var f = new AdEditForm(a);
        if (f.ShowDialog(this) != DialogResult.OK) return;
        try { _repo.SaveAd(f.Result); }
        catch (Exception ex) { Nag(Lang.T("ads.cannotWrite", ex.Message)); }
        Reload();
        Say(Lang.T("ads.savedCaption", a.Name));
    }

    private void NewAd()
    {
        using var f = new AdEditForm(null, isNew: true);
        if (f.ShowDialog(this) != DialogResult.OK) return;
        if (string.IsNullOrWhiteSpace(f.Result.Name)) { Nag(Lang.T("ads.nameRequired")); return; }
        try
        {
            var ad = _repo.CreateAd(f.Result.Date, f.Result.Name, f.Result.Caption);
            Reload();
            Say(Lang.T("ads.folderCreated", ad.FolderName));
        }
        catch (Exception ex) { Nag(Lang.T("ads.cannotCreateFolder", ex.Message)); }
    }
}
