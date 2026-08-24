namespace OutreachTracker;

/// Okvir prozora: sidebar, statusna traka, prebacivanje stranica,
/// pa zajednicko ucitavanje i upis.
public partial class MainForm
{
    // ================= shell =================

    private void BuildSidebar()
    {
        var brand = new Panel { Dock = DockStyle.Top, Height = 72, BackColor = Theme.SidebarBg };
        brand.Controls.Add(new Label
        {
            Text = Lang.T("brand.title"), Font = Theme.Brand, ForeColor = Color.White,
            BackColor = Color.Transparent, Location = new Point(18, 20), AutoSize = true
        });
        brand.Controls.Add(new Label
        {
            Text = Lang.T("brand.sub"), Font = Theme.Tiny, ForeColor = Theme.SidebarDim,
            BackColor = Color.Transparent, Location = new Point(20, 42), AutoSize = true
        });

        var nav = new Panel { Dock = DockStyle.Top, Height = 4 * 44 + 10, BackColor = Theme.SidebarBg };
        string[] labels = { Lang.T("nav.raspored"), Lang.T("nav.pregled"), Lang.T("nav.kontakti"), Lang.T("nav.oglasi") };
        NavIcon[] icons = { NavIcon.Today, NavIcon.Dashboard, NavIcon.Contacts, NavIcon.Ads };
        _navs = new NavButton[4];
        for (int i = 0; i < 4; i++)
        {
            int idx = i;
            var b = new NavButton(labels[i], icons[i])
            {
                Dock = DockStyle.None,
                Location = new Point(0, 4 + i * 44),
                Width = sidebar.Width,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            b.Click += (s, e) => ShowPage(idx);
            _navs[i] = b;
            nav.Controls.Add(b);
        }

        var footer = new Panel { Dock = DockStyle.Bottom, Height = 188, BackColor = Theme.SidebarBg, Padding = new Padding(14, 0, 14, 14) };
        lblRoot.Dock = DockStyle.Fill;
        lblRoot.Font = Theme.Tiny;
        lblRoot.ForeColor = Theme.SidebarDim;
        lblRoot.BackColor = Color.Transparent;
        lblRoot.TextAlign = ContentAlignment.BottomLeft;

        var refresh = new FlatBtn(Lang.T("footer.refresh"), BtnKind.Dark) { Dock = DockStyle.Top, Height = 32, Margin = new Padding(0) };
        refresh.Click += (s, e) => Reload();

        var settingsBtn = new FlatBtn(Lang.T("footer.settings"), BtnKind.Dark) { Dock = DockStyle.Top, Height = 32, Margin = new Padding(0, 4, 0, 0) };
        settingsBtn.Click += (s, e) =>
        {
            using var f = new SettingsForm();
            if (f.ShowDialog(this) == DialogResult.OK)
            {
                Reload();
                Say(Lang.T("settings.saved"));
            }
        };

        var langBtn = new FlatBtn(Lang.T("footer.lang"), BtnKind.Dark) { Dock = DockStyle.Top, Height = 32, Margin = new Padding(0, 4, 0, 0) };
        langBtn.Click += (s, e) =>
        {
            Lang.Set(Lang.Current == Language.Sr ? Language.En : Language.Sr);
            Program.RestartRequested = true;
            Close();
        };

        static ThemeMode NextThemeMode(ThemeMode m) => m switch
        {
            ThemeMode.Light => ThemeMode.Dark,
            ThemeMode.Dark => ThemeMode.System,
            _ => ThemeMode.Light
        };
        static string ThemeBtnKey(ThemeMode m) => NextThemeMode(m) switch
        {
            ThemeMode.Dark => "footer.themeDark",
            ThemeMode.System => "footer.themeSystem",
            _ => "footer.themeLight"
        };

        var themeBtn = new FlatBtn(Lang.T(ThemeBtnKey(Theme.Mode)),
            BtnKind.Dark) { Dock = DockStyle.Top, Height = 32, Margin = new Padding(0, 4, 0, 0) };
        themeBtn.Click += (s, e) =>
        {
            Theme.Set(NextThemeMode(Theme.Mode));
            Program.RestartRequested = true;
            Close();
        };

        footer.Controls.Add(lblRoot);
        footer.Controls.Add(themeBtn);
        footer.Controls.Add(langBtn);
        footer.Controls.Add(settingsBtn);
        footer.Controls.Add(refresh);

        sidebar.Controls.Add(footer);
        sidebar.Controls.Add(nav);
        sidebar.Controls.Add(brand);
    }

    private void BuildStatusBar()
    {
        lblStatus.Dock = DockStyle.Fill;
        lblStatus.Font = Theme.Small;
        lblStatus.ForeColor = Theme.Muted;
        lblStatus.BackColor = Theme.PageBg;
        lblStatus.TextAlign = ContentAlignment.MiddleLeft;

        btnUndo = new FlatBtn(Lang.T("statusbar.undo"), BtnKind.Default, 128) { Dock = DockStyle.Right, Height = 26, Enabled = false };
        btnUndo.Click += (s, e) => Undo();

        statusBar.Controls.Add(lblStatus);
        statusBar.Controls.Add(btnUndo);
    }

    private void ShowPage(int i)
    {
        for (int k = 0; k < _pages.Length; k++) _pages[k].Visible = k == i;
        for (int k = 0; k < _navs.Length; k++) _navs[k].Active = k == i;
    }

    private static Panel PageHead(string title, params Control[] actions)
    {
        var head = new Panel { Dock = DockStyle.Top, Height = 54, BackColor = Theme.PageBg };
        head.Controls.Add(new Label
        {
            Text = title, Font = Theme.H1, ForeColor = Theme.Text, BackColor = Color.Transparent,
            Dock = DockStyle.Left, Width = 230, TextAlign = ContentAlignment.MiddleLeft
        });
        var flow = new FlowLayoutPanel
        {
            Dock = DockStyle.Right, FlowDirection = FlowDirection.RightToLeft, AutoSize = true,
            BackColor = Theme.PageBg, Padding = new Padding(0, 11, 0, 0), WrapContents = false
        };
        foreach (var a in actions) flow.Controls.Add(a);
        head.Controls.Add(flow);
        return head;
    }

    private static Card GridCard(DataGridView g, string? header = null)
    {
        var c = new Card { Dock = DockStyle.Fill, Padding = new Padding(1, header == null ? 6 : 0, 1, 6) };
        c.Controls.Add(g);
        if (header != null) c.Controls.Add(new CardHeader(header));
        return c;
    }

    private static FlatBtn MakeBtn(string text, BtnKind kind, Action onClick)
    {
        var b = new FlatBtn(text, kind);
        b.Click += (s, e) => onClick();
        return b;
    }

    // ================= zajednicko =================

    private void Reload()
    {
        _busy = true;
        try
        {
            var keepC = Selected()?.Key;
            var keepA = SelectedAd()?.FolderName;

            _contacts = _repo.LoadContacts();
            _ads = _repo.LoadAds();

            ApplyFilter();
            BindAds();
            UpdateDashboard();
            RenderQueue();

            if (keepC != null)
                for (int i = 0; i < _view.Count; i++)
                    if (_view[i].Key == keepC) { try { gridContacts.CurrentCell = gridContacts.Rows[i].Cells[0]; } catch { } break; }
            if (keepA != null)
                for (int i = 0; i < _ads.Count; i++)
                    if (_ads[i].FolderName == keepA) { try { gridAds.CurrentCell = gridAds.Rows[i].Cells[0]; } catch { } break; }

            lblRoot.Text = Lang.T("footer.counts", _contacts.Count, _ads.Count);

            // DataSource resetuje izbor pa desni paneli mogu zaostati - uskladi ih.
            ShowMessage();
            ShowAd(false);
        }
        catch (Exception ex)
        {
            lblRoot.Text = Lang.T("error.generic", ex.Message);
        }
        finally { _busy = false; }
    }

    private void Persist()
    {
        try { _repo.SaveContacts(_contacts); }
        catch (Exception ex) { Nag(Lang.T("dialog.cannotWriteDb", ex.Message)); }
        Reload();
    }

    private void ExportMd()
    {
        try
        {
            var p = Exporter.Markdown(_repo);
            Say(Lang.T("status.exported", Path.GetFileName(p)));
            OpenPath(p);
        }
        catch (Exception ex) { Nag(Lang.T("dialog.exportFailed", ex.Message)); }
    }

    private void ChangeRoot()
    {
        var r = Program.AskForRoot(this);
        if (r == null) return;
        _repo = new Repository(r);
        Program.SaveRoot(r);
        _undo.Clear();
        UpdateUndoBtn();
        Reload();
    }

    private static void Nag(string msg) =>
        MessageBox.Show(msg, "Outreach Tracker", MessageBoxButtons.OK, MessageBoxIcon.Information);

    private static void OpenPath(string path)
    {
        try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(path) { UseShellExecute = true }); }
        catch (Exception ex) { Nag(Lang.T("dialog.cannotOpen", ex.Message)); }
    }
}
