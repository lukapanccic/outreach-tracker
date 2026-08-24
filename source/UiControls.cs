using System.Drawing.Drawing2D;

namespace OutreachTracker;

/// Bijela kartica sa zaobljenim uglovima i tankim okvirom.
public class Card : Panel
{
    public int Radius { get; set; } = 8;
    public Color Fill { get; set; } = Theme.Surface;
    public Color? Stroke { get; set; } = Theme.Border;

    public Card()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        BackColor = Theme.PageBg;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Theme.FillRound(e.Graphics, ClientRectangle, Radius, Fill, Stroke);
        base.OnPaint(e);
    }
}

/// Naslov sekcije unutar kartice.
public class CardHeader : Label
{
    public CardHeader(string text)
    {
        Text = text;
        Dock = DockStyle.Top;
        Height = 40;
        Font = Theme.H2;
        ForeColor = Theme.Text;
        BackColor = Color.Transparent;
        TextAlign = ContentAlignment.MiddleLeft;
        Padding = new Padding(16, 0, 0, 0);
    }
}

public enum BtnKind { Primary, Default, Quiet, Danger, Dark }
public enum NavIcon { Today, Dashboard, Contacts, Ads }

public class FlatBtn : Button
{
    private bool _hover;
    private BtnKind _kind;

    /// Mijenja izgled dugmeta u hodu (koristi se za tabove).
    public BtnKind Kind
    {
        get => _kind;
        set { _kind = value; Invalidate(); }
    }

    public FlatBtn(string text, BtnKind kind = BtnKind.Default, int width = 0)
    {
        _kind = kind;
        Text = text;
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 0;
        Font = Theme.Body;
        Height = 32;
        Width = width > 0 ? width : Math.Max(78, TextRenderer.MeasureText(text, Theme.Body).Width + 26);
        Cursor = Cursors.Hand;
        Margin = new Padding(0, 0, 8, 0);
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        MouseEnter += (s, e) => { _hover = true; Invalidate(); };
        MouseLeave += (s, e) => { _hover = false; Invalidate(); };
    }

    private Color Backdrop()
    {
        var p = Parent;
        while (p != null)
        {
            if (p is Card c) return c.Fill;
            if (p.BackColor.A != 0 && p.BackColor != Color.Transparent) return p.BackColor;
            p = p.Parent;
        }
        return Theme.PageBg;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var backdrop = Backdrop();
        e.Graphics.Clear(backdrop);

        Color bg, fg, br;
        switch (_kind)
        {
            case BtnKind.Primary:
                bg = _hover ? Theme.AccentDark : Theme.Accent;
                fg = Color.White; br = bg; break;
            case BtnKind.Danger:
                bg = _hover ? Theme.DangerSoft : Theme.Surface;
                fg = Theme.Danger; br = _hover ? Theme.Danger : Theme.Border; break;
            case BtnKind.Dark:
                bg = _hover ? Theme.SidebarHover : Theme.SidebarBg;
                fg = _hover ? Theme.SidebarTextOn : Theme.SidebarText; br = Color.Transparent; break;
            case BtnKind.Quiet:
                bg = _hover ? Theme.NeutralSoft : backdrop;
                fg = Theme.Muted; br = Color.Transparent; break;
            default:
                bg = _hover ? Theme.HoverBg : Theme.Surface;
                fg = Theme.Text; br = _hover ? Theme.HoverBorder : Theme.Border; break;
        }

        if (!Enabled) { bg = Theme.NeutralSoft; fg = Theme.Muted; br = Theme.Border; }

        Theme.FillRound(e.Graphics, ClientRectangle, 6, bg, br);
        TextRenderer.DrawText(e.Graphics, Text, Font, ClientRectangle, fg,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
    }
}

/// Stavka u lijevoj navigaciji. Ikona se crta rucno, bez oslanjanja na font.
public class NavButton : Control
{
    private bool _hover, _active;
    public bool Active { get => _active; set { _active = value; Invalidate(); } }
    public NavIcon Icon { get; set; }

    public NavButton(string text, NavIcon icon)
    {
        Text = text;
        Icon = icon;
        Dock = DockStyle.Top;
        Height = 44;
        Cursor = Cursors.Hand;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        MouseEnter += (s, e) => { _hover = true; Invalidate(); };
        MouseLeave += (s, e) => { _hover = false; Invalidate(); };
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(_active ? Theme.SidebarActive : _hover ? Theme.SidebarHover : Theme.SidebarBg);

        if (_active)
            using (var b = new SolidBrush(Theme.Accent))
                g.FillRectangle(b, 0, 0, 3, Height);

        var fg = _active ? Theme.SidebarTextOn : Theme.SidebarText;
        DrawIcon(g, new Rectangle(19, (Height - 16) / 2, 16, 16), fg);

        TextRenderer.DrawText(g, Text, _active ? Theme.BodyB : Theme.Body,
            new Rectangle(46, 0, Width - 50, Height), fg,
            TextFormatFlags.VerticalCenter | TextFormatFlags.Left);
    }

    private void DrawIcon(Graphics g, Rectangle r, Color c)
    {
        var old = g.SmoothingMode;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using var pen = new Pen(c, 1.5f);
        using var brush = new SolidBrush(c);

        switch (Icon)
        {
            case NavIcon.Today:       // kalendar sa kvacicom
                var cal = new Rectangle(r.X, r.Y + 2, r.Width, r.Height - 3);
                g.DrawRectangle(pen, cal);
                g.DrawLine(pen, cal.Left, cal.Top + 4, cal.Right, cal.Top + 4);
                g.DrawLine(pen, cal.Left + 4, r.Y, cal.Left + 4, cal.Top + 2);
                g.DrawLine(pen, cal.Right - 4, r.Y, cal.Right - 4, cal.Top + 2);
                g.DrawLines(pen, new[]
                {
                    new PointF(cal.Left + 3.5f, cal.Top + 9f),
                    new PointF(cal.Left + 6f, cal.Bottom - 3.5f),
                    new PointF(cal.Right - 3.5f, cal.Top + 7.5f)
                });
                break;

            case NavIcon.Dashboard:   // 2x2 mreza
                int s = 6, gap = 4;
                g.FillRectangle(brush, r.X, r.Y + 1, s, s);
                g.FillRectangle(brush, r.X + s + gap, r.Y + 1, s, s);
                g.FillRectangle(brush, r.X, r.Y + 1 + s + gap, s, s);
                g.FillRectangle(brush, r.X + s + gap, r.Y + 1 + s + gap, s, s);
                break;

            case NavIcon.Contacts:    // koverta
                var env = new Rectangle(r.X, r.Y + 2, r.Width, r.Height - 5);
                g.DrawRectangle(pen, env);
                g.DrawLines(pen, new[]
                {
                    new PointF(env.Left + 1, env.Top + 1),
                    new PointF(env.Left + env.Width / 2f, env.Top + env.Height * 0.62f),
                    new PointF(env.Right - 1, env.Top + 1)
                });
                break;

            case NavIcon.Ads:         // slika
                var im = new Rectangle(r.X, r.Y + 1, r.Width, r.Height - 3);
                g.DrawRectangle(pen, im);
                g.FillEllipse(brush, im.Left + 3, im.Top + 3, 3.2f, 3.2f);
                g.DrawLines(pen, new[]
                {
                    new PointF(im.Left + 1.5f, im.Bottom - 2f),
                    new PointF(im.Left + im.Width * 0.42f, im.Top + im.Height * 0.45f),
                    new PointF(im.Right - 1.5f, im.Bottom - 2f)
                });
                break;
        }
        g.SmoothingMode = old;
    }
}

/// Kartica sa velikim brojem na Pregled tabu.
public class StatCard : Card
{
    private string _value = "0", _label = "", _sub = "";
    private Color _valueColor = Theme.Text;

    public StatCard(string label)
    {
        _label = label;
        Height = 96;
        Radius = 8;
    }

    public void Set(string value, string sub, Color? valueColor = null)
    {
        _value = value; _sub = sub; _valueColor = valueColor ?? Theme.Text;
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        TextRenderer.DrawText(g, _label.ToUpperInvariant(), Theme.SmallB,
            new Rectangle(16, 12, Width - 24, 16), Theme.Muted, TextFormatFlags.Left);
        TextRenderer.DrawText(g, _value, Theme.StatNum,
            new Rectangle(13, 28, Width - 20, 42), _valueColor, TextFormatFlags.Left);
        if (!string.IsNullOrEmpty(_sub))
            TextRenderer.DrawText(g, _sub, Theme.Small,
                new Rectangle(16, 70, Width - 24, 18), Theme.Muted, TextFormatFlags.Left);
    }
}

/// Prazan prostor sa porukom, kad nema podataka.
public class EmptyHint : Label
{
    public EmptyHint(string text)
    {
        Text = text;
        Dock = DockStyle.Fill;
        Font = Theme.Body;
        ForeColor = Theme.Muted;
        BackColor = Color.Transparent;
        TextAlign = ContentAlignment.MiddleCenter;
    }
}

/// Pomocne metode za forme za unos.
public static class Fields
{
    public static Card Wrap(Control inner, int width, int height = 32)
    {
        var c = new Card
        {
            Width = width,
            Height = height,
            Radius = 6,
            Padding = new Padding(10, height > 40 ? 8 : 6, 8, 6),
            Margin = new Padding(0, 0, 0, 10)
        };
        inner.Dock = DockStyle.Fill;
        inner.Font = Theme.Body;
        inner.BackColor = Theme.Surface;
        inner.ForeColor = Theme.Text;
        c.Controls.Add(inner);
        return c;
    }

    public static Label Lab(string text) => new()
    {
        Text = text,
        AutoSize = false,
        Width = 150,
        Height = 30,
        Font = Theme.Body,
        ForeColor = Theme.Muted,
        BackColor = Color.Transparent,
        TextAlign = ContentAlignment.MiddleLeft,
        Margin = new Padding(0, 0, 12, 10)
    };

    public static Label Title(string text) => new()
    {
        Text = text,
        Dock = DockStyle.Top,
        Height = 52,
        Font = Theme.H1,
        ForeColor = Theme.Text,
        BackColor = Color.Transparent,
        TextAlign = ContentAlignment.MiddleLeft
    };
}

/// Potvrda u stilu ostatka aplikacije. Za opasne radnje fokus je na "Otkaži".
public static class Ask
{
    public static bool Confirm(IWin32Window? owner, string title, string message,
                               string okText, bool danger = false)
    {
        using var f = new Form
        {
            Text = title,
            ClientSize = new Size(452, 224),
            StartPosition = FormStartPosition.CenterParent,
            FormBorderStyle = FormBorderStyle.FixedDialog,
            MaximizeBox = false,
            MinimizeBox = false,
            ShowInTaskbar = false,
            BackColor = Theme.Surface,
            Font = Theme.Body
        };
        f.HandleCreated += (s, e) => Theme.ApplyTitleBar(f.Handle);

        f.Controls.Add(new Label
        {
            Text = message,
            Dock = DockStyle.Fill,
            Font = Theme.Body,
            ForeColor = Theme.Text,
            Padding = new Padding(26, 20, 26, 0),
            TextAlign = ContentAlignment.TopLeft
        });

        f.Controls.Add(new Label
        {
            Text = title,
            Dock = DockStyle.Top,
            Height = 52,
            Font = Theme.H2,
            ForeColor = danger ? Theme.Danger : Theme.Text,
            Padding = new Padding(24, 0, 0, 0),
            TextAlign = ContentAlignment.BottomLeft
        });

        var bar = new Panel { Dock = DockStyle.Bottom, Height = 64, BackColor = Theme.Surface };
        var ok = new FlatBtn(okText, danger ? BtnKind.Danger : BtnKind.Primary) { Height = 34 };
        var no = new FlatBtn(Lang.T("form.cancel"), BtnKind.Default, 96) { Height = 34 };
        ok.DialogResult = DialogResult.Yes;
        no.DialogResult = DialogResult.No;

        var flow = new FlowLayoutPanel
        {
            Dock = DockStyle.Right,
            FlowDirection = FlowDirection.RightToLeft,
            AutoSize = true,
            BackColor = Theme.Surface,
            Padding = new Padding(0, 14, 22, 0),
            WrapContents = false
        };
        flow.Controls.Add(ok);
        flow.Controls.Add(no);
        bar.Controls.Add(flow);
        f.Controls.Add(bar);

        // Opasne radnje ne smiju da se potvrde slucajnim Enterom.
        f.AcceptButton = danger ? no : ok;
        f.CancelButton = no;
        f.Shown += (s, e) => { if (danger) no.Focus(); else ok.Focus(); };

        return f.ShowDialog(owner) == DialogResult.Yes;
    }
}

/// Polje za broj u formi rezultata.
public class NumField : Card
{
    public TextBox Box { get; } = new() { BorderStyle = BorderStyle.None, TextAlign = HorizontalAlignment.Right };

    public NumField(int width)
    {
        Width = width;
        Height = 30;
        Radius = 6;
        Padding = new Padding(8, 5, 8, 5);
        Margin = new Padding(0, 0, 10, 8);
        Box.Font = Theme.Body;
        Box.BackColor = Theme.Surface;
        Box.ForeColor = Theme.Text;
        Box.Dock = DockStyle.Fill;
        Box.KeyPress += (s, e) =>
        {
            if (!char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar)) e.Handled = true;
        };
        Controls.Add(Box);
    }
}
