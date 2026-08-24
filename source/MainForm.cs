namespace OutreachTracker;

public partial class MainForm : Form
{
    private Repository _repo;

    // ---- shell ----
    private readonly Panel sidebar = new() { Dock = DockStyle.Left, Width = 208, BackColor = Theme.SidebarBg };
    private readonly Panel body = new() { Dock = DockStyle.Fill, BackColor = Theme.PageBg, Padding = new Padding(22, 16, 22, 8) };
    private readonly Label lblRoot = new();
    private readonly Panel statusBar = new() { Dock = DockStyle.Bottom, Height = 30, BackColor = Theme.PageBg };
    private readonly Label lblStatus = new();
    private FlatBtn? btnUndo;
    private NavButton[] _navs = Array.Empty<NavButton>();
    private Panel[] _pages = Array.Empty<Panel>();

    // ---- danas ----
    private readonly Panel queueHost = new() { Dock = DockStyle.Fill, BackColor = Theme.PageBg,
        AutoScroll = true, Padding = new Padding(0, 0, 22, 8) };
    private readonly Label lblQueueSum = new();

    // ---- pregled ----
    private readonly StatCard scToday = new(Lang.T("dash.sentToday"));
    private readonly StatCard scWeek = new(Lang.T("dash.last7Days"));
    private readonly StatCard scRate = new(Lang.T("dash.responseRate"));
    private readonly StatCard scDue = new(Lang.T("dash.followUpToday"));
    private readonly DataGridView gridDue = new();
    private readonly DataGridView gridStale = new();
    private readonly Label lblDueEmpty = new();
    private readonly Label lblStaleEmpty = new();
    private readonly Label lblAdsSummary = new();
    private TableLayoutPanel? _listsPanel;

    // ---- kontakti ----
    private readonly DataGridView gridContacts = new();
    private readonly RichTextBox rtbMessage = new();
    private readonly Label lblMsgTitle = new();
    private readonly Label lblMsgFile = new();
    private readonly ComboBox cmbFilter = new();
    private readonly TextBox txtSearch = new();
    private List<Contact> _contacts = new();
    private List<Contact> _view = new();
    private List<Contact> _due = new();
    private List<Contact> _stale = new();

    // ---- oglasi ----
    private readonly DataGridView gridAds = new();
    private readonly PictureBox picAd = new();
    private readonly Label lblSlide = new();
    private readonly Label lblAdTitle = new();
    private readonly Label lblAdSub = new();
    private readonly Dictionary<string, NumField> _resFields = new();
    private readonly TextBox txtAdNotes = new() { BorderStyle = BorderStyle.None, Multiline = true, ScrollBars = ScrollBars.Vertical };
    private readonly Label lblRate = new();
    private FlatBtn? btnPosted;
    private List<Ad> _ads = new();
    private int _slide;
    private FlatBtn? btnSaveRes;
    private bool _resDirty, _fillingRes, _promptingRes;
    private readonly TextBox txtCaption = new()
    { BorderStyle = BorderStyle.None, Multiline = true, ScrollBars = ScrollBars.Vertical };
    private Panel? panelRes, panelCap;
    private FlatBtn? tabRes, tabCap;
    private bool _capDirty, _fillingCap;
    private string _resAdFolder = "", _resAdName = "";

    // ---- undo ----
    private readonly UndoStack _undo = new();

    private bool _busy;

    public MainForm(Repository repo)
    {
        _repo = repo;
        Text = Lang.T("app.title");
        ClientSize = new Size(1340, 850);
        MinimumSize = new Size(1120, 680);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Theme.PageBg;
        Font = Theme.Body;
        KeyPreview = true;
        Theme.DoubleBuffer(this);
        HandleCreated += (s, e) => Theme.ApplyTitleBar(Handle);

        BuildSidebar();
        BuildStatusBar();
        Controls.Add(body);
        Controls.Add(sidebar);

        _pages = new[] { BuildToday(), BuildDashboard(), BuildContacts(), BuildAds() };
        foreach (var p in _pages) { body.Controls.Add(p); p.Visible = false; }
        body.Controls.Add(statusBar);

        Reload();
        ShowPage(0);

        if (_repo.MigrationNote != null)
        {
            Nag(_repo.MigrationNote +
                Lang.T("migration.note.suffix", Path.Combine(_repo.DataDir, "podaci.json")));
            Say(_repo.MigrationNote);
        }
        else if (_repo.ImportedNow > 0)
            Say(Lang.T("status.imported", _repo.ImportedNow));

        Activated += (s, e) => { if (!_busy) Reload(); };
        KeyDown += (s, e) =>
        {
            if (e.Control && e.KeyCode == Keys.Z) { Undo(); e.Handled = true; }
        };
    }
}
