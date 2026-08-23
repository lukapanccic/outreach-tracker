using System.Drawing.Drawing2D;
using System.Reflection;

namespace OutreachTracker;

public static class Theme
{
    public static readonly Color SidebarBg     = Color.FromArgb(23, 26, 33);
    public static readonly Color SidebarHover  = Color.FromArgb(38, 43, 54);
    public static readonly Color SidebarActive = Color.FromArgb(45, 51, 64);
    public static readonly Color SidebarText   = Color.FromArgb(150, 157, 170);
    public static readonly Color SidebarTextOn = Color.White;
    public static readonly Color SidebarDim    = Color.FromArgb(105, 112, 125);

    public static readonly Color PageBg  = Color.FromArgb(244, 245, 247);
    public static readonly Color Surface = Color.White;
    public static readonly Color Border  = Color.FromArgb(226, 228, 233);
    public static readonly Color Text    = Color.FromArgb(24, 27, 35);
    public static readonly Color Muted   = Color.FromArgb(112, 119, 132);

    public static readonly Color Accent     = Color.FromArgb(79, 70, 229);
    public static readonly Color AccentSoft = Color.FromArgb(238, 237, 254);
    public static readonly Color AccentDark = Color.FromArgb(63, 55, 201);

    public static readonly Color Danger      = Color.FromArgb(185, 28, 28);
    public static readonly Color DangerSoft  = Color.FromArgb(254, 241, 241);
    public static readonly Color Warn        = Color.FromArgb(170, 100, 8);
    public static readonly Color WarnSoft    = Color.FromArgb(255, 251, 239);
    public static readonly Color Success     = Color.FromArgb(4, 116, 84);
    public static readonly Color SuccessSoft = Color.FromArgb(233, 248, 241);
    public static readonly Color NeutralSoft = Color.FromArgb(238, 240, 243);

    public const string FN = "Segoe UI";
    public static readonly Font Body    = new(FN, 9.5f);
    public static readonly Font BodyB   = new(FN, 9.5f, FontStyle.Bold);
    public static readonly Font Small   = new(FN, 8.5f);
    public static readonly Font SmallB  = new(FN, 8.25f, FontStyle.Bold);
    public static readonly Font Tiny    = new(FN, 8f);
    public static readonly Font H1      = new(FN, 15f, FontStyle.Bold);
    public static readonly Font H2      = new(FN, 10.5f, FontStyle.Bold);
    public static readonly Font StatNum = new(FN, 25f, FontStyle.Bold);
    public static readonly Font Brand   = new(FN, 12f, FontStyle.Bold);
    public static readonly Font Msg     = new(FN, 9.5f);

    public static GraphicsPath RoundPath(Rectangle r, int radius)
    {
        var p = new GraphicsPath();
        if (radius <= 0 || r.Width <= 0 || r.Height <= 0) { p.AddRectangle(r); return p; }
        int d = Math.Min(radius * 2, Math.Min(r.Width, r.Height));
        p.AddArc(r.X, r.Y, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }

    public static void FillRound(Graphics g, Rectangle r, int radius, Color fill, Color? border = null)
    {
        var old = g.SmoothingMode;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using (var path = RoundPath(new Rectangle(r.X, r.Y, r.Width - 1, r.Height - 1), radius))
        {
            using var b = new SolidBrush(fill);
            g.FillPath(b, path);
            if (border.HasValue)
            {
                using var p = new Pen(border.Value);
                g.DrawPath(p, path);
            }
        }
        g.SmoothingMode = old;
    }

    /// Mala oznaka u boji (pill) - koristi se za status u tabeli.
    public static void DrawPill(Graphics g, Rectangle bounds, string text, Color fg, Color bg, Font font)
    {
        if (string.IsNullOrEmpty(text)) return;
        var sz = TextRenderer.MeasureText(g, text, font, new Size(int.MaxValue, int.MaxValue),
                                          TextFormatFlags.NoPadding);
        int w = Math.Min(sz.Width + 18, bounds.Width - 4);
        int h = Math.Min(sz.Height + 8, bounds.Height - 8);
        var r = new Rectangle(bounds.X + 6, bounds.Y + (bounds.Height - h) / 2, w, h);
        FillRound(g, r, h / 2, bg);
        TextRenderer.DrawText(g, text, font, r, fg,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
    }

    public static (Color fg, Color bg) StatusColors(string status) => status switch
    {
        "poslato"      => (Accent, AccentSoft),
        "odgovorio"    => (Success, SuccessSoft),
        "gotovo"       => (Success, SuccessSoft),
        "odbio"        => (Muted, NeutralSoft),
        _              => (Color.FromArgb(90, 96, 108), NeutralSoft),
    };

    public static void DoubleBuffer(Control c)
    {
        typeof(Control).GetProperty("DoubleBuffered", BindingFlags.Instance | BindingFlags.NonPublic)
                       ?.SetValue(c, true, null);
    }

    public static void StyleGrid(DataGridView g,
        Func<DataGridViewCellPaintingEventArgs, (Color fg, Color bg)?>? pill = null)
    {
        DoubleBuffer(g);
        g.BorderStyle = BorderStyle.None;
        g.BackgroundColor = Surface;
        g.GridColor = Color.FromArgb(238, 240, 243);
        g.AdvancedCellBorderStyle.All = DataGridViewAdvancedCellBorderStyle.None;
        g.AdvancedCellBorderStyle.Bottom = DataGridViewAdvancedCellBorderStyle.Single;
        g.AdvancedColumnHeadersBorderStyle.All = DataGridViewAdvancedCellBorderStyle.None;
        g.AdvancedColumnHeadersBorderStyle.Bottom = DataGridViewAdvancedCellBorderStyle.Single;
        g.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
        g.EnableHeadersVisualStyles = false;
        g.ColumnHeadersDefaultCellStyle.BackColor = Surface;
        g.ColumnHeadersDefaultCellStyle.ForeColor = Muted;
        g.ColumnHeadersDefaultCellStyle.Font = SmallB;
        g.ColumnHeadersDefaultCellStyle.Padding = new Padding(8, 0, 0, 0);
        g.ColumnHeadersDefaultCellStyle.SelectionBackColor = Surface;
        g.ColumnHeadersDefaultCellStyle.SelectionForeColor = Muted;
        g.ColumnHeadersHeight = 36;
        g.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
        g.RowTemplate.Height = 34;
        g.DefaultCellStyle.Font = Body;
        g.DefaultCellStyle.ForeColor = Text;
        g.DefaultCellStyle.BackColor = Surface;
        g.DefaultCellStyle.SelectionBackColor = AccentSoft;
        g.DefaultCellStyle.SelectionForeColor = Text;
        g.DefaultCellStyle.Padding = new Padding(8, 0, 4, 0);
        g.RowHeadersVisible = false;
        g.AllowUserToResizeRows = false;
        g.AllowUserToResizeColumns = false;
        g.AllowUserToOrderColumns = false;
        g.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        g.MultiSelect = false;
        g.ReadOnly = true;
        g.AllowUserToAddRows = false;
        g.AllowUserToDeleteRows = false;
        g.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        g.ScrollBars = ScrollBars.Vertical;

        // Jedan handler za sve: bez focus okvira, bez vertikalnih linija,
        // sam crtam tanku donju liniju i (po potrebi) oznaku u boji.
        g.CellPainting += (s, e) =>
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0 || e.Graphics == null) return;

            var parts = e.PaintParts
                        & ~DataGridViewPaintParts.Focus
                        & ~DataGridViewPaintParts.Border;

            var pc = pill?.Invoke(e);
            if (pc != null) parts &= ~DataGridViewPaintParts.ContentForeground;

            e.Paint(e.CellBounds, parts);

            if (pc != null)
                DrawPill(e.Graphics, e.CellBounds, e.FormattedValue?.ToString() ?? "",
                         pc.Value.fg, pc.Value.bg, SmallB);

            using (var pen = new Pen(Color.FromArgb(238, 240, 243)))
                e.Graphics.DrawLine(pen, e.CellBounds.Left, e.CellBounds.Bottom - 1,
                                         e.CellBounds.Right, e.CellBounds.Bottom - 1);

            e.Handled = true;
        };
    }
}
