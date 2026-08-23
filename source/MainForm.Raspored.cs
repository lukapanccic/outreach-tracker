namespace OutreachTracker;

/// Stranica "Raspored": red poziva i poruka po terminima, danas i naredni dani.
public partial class MainForm
{
    // ================= danas =================

    private Panel BuildToday()
    {
        var page = new Panel { Dock = DockStyle.Fill, BackColor = Theme.PageBg };

        var head = PageHead(Lang.T("today.title"),
            MakeBtn(Lang.T("today.refresh"), BtnKind.Default, Reload));

        lblQueueSum.Dock = DockStyle.Top;
        lblQueueSum.Height = 30;
        lblQueueSum.Font = Theme.Body;
        lblQueueSum.ForeColor = Theme.Muted;
        lblQueueSum.BackColor = Theme.PageBg;
        lblQueueSum.TextAlign = ContentAlignment.MiddleLeft;

        page.Controls.Add(queueHost);
        page.Controls.Add(lblQueueSum);
        page.Controls.Add(head);
        return page;
    }

    private void RenderQueue()
    {
        queueHost.SuspendLayout();
        foreach (Control c in queueHost.Controls.Cast<Control>().ToList()) { queueHost.Controls.Remove(c); c.Dispose(); }

        var now = DateTime.Now;
        var plan = Scheduler.Plan(_contacts, now);

        int danas = plan.Count(p => p.Day.Date == now.Date);
        lblQueueSum.Text = plan.Count == 0
            ? Lang.T("today.empty")
            : Lang.T("today.summary", danas, plan.Count, now.ToString("HH:mm"));

        if (plan.Count == 0)
        {
            var prazno = new Card { Dock = DockStyle.Top, Height = 120, Margin = new Padding(0, 0, 0, 12) };
            prazno.Controls.Add(new Label
            {
                Text = Lang.T("today.emptyCard"),
                Dock = DockStyle.Fill, Font = Theme.Body, ForeColor = Theme.Muted,
                BackColor = Color.Transparent, TextAlign = ContentAlignment.MiddleCenter
            });
            queueHost.Controls.Add(prazno);
            queueHost.ResumeLayout();
            return;
        }

        // grupisano po danu + terminu; dodajemo obrnutim redom jer Dock=Top slaze odozgo
        var grupe = plan
            .GroupBy(p => (p.Day.Date, p.Slot.Kind))
            .Select(g => new { g.Key.Date, Slot = g.First().Slot, Items = g.ToList() })
            .OrderBy(g => g.Date).ThenBy(g => g.Slot.From)
            .ToList();

        DateTime? prevDay = null;
        var blokovi = new List<Control>();

        foreach (var g in grupe)
        {
            if (prevDay == null || g.Date != prevDay)
            {
                blokovi.Add(DayHeader(g.Date, now));
                prevDay = g.Date;
            }
            blokovi.Add(SlotCard(g.Slot, g.Items, g.Date, now));
        }

        blokovi.Reverse();
        foreach (var b in blokovi) queueHost.Controls.Add(b);

        queueHost.ResumeLayout();
    }

    private static Label DayHeader(DateTime day, DateTime now)
    {
        var l = Scheduler.DanLabel(day, now);
        return new Label
        {
            Text = "  " + char.ToUpperInvariant(l[0]) + l.Substring(1) + "   ·   " + day.ToString("dd.MM."),
            Dock = DockStyle.Top,
            Height = 38,
            Font = Theme.SmallB,
            ForeColor = Theme.Muted,
            BackColor = Theme.PageBg,
            TextAlign = ContentAlignment.BottomLeft,
            Margin = new Padding(0)
        };
    }

    private Card SlotCard(Slot slot, List<PlanItem> items, DateTime day, DateTime now)
    {
        bool sada = Scheduler.Sada(slot, now, day);
        int rowH = 52;

        var card = new Card
        {
            Dock = DockStyle.Top,
            Height = 46 + items.Count * rowH + 10,
            Margin = new Padding(0, 0, 0, 10),
            Stroke = sada ? Theme.Accent : Theme.Border
        };

        var rows = new List<Control>();
        foreach (var p in items) rows.Add(QueueRow(p, rowH));
        rows.Reverse();
        foreach (var r in rows) card.Controls.Add(r);

        // zaglavlje termina
        var hdr = new Panel { Dock = DockStyle.Top, Height = 46, BackColor = Color.Transparent };
        hdr.Controls.Add(new Label
        {
            Text = $"{slot.Vrijeme}    {slot.Label}",
            Dock = DockStyle.Left, Width = 400, Font = Theme.H2,
            ForeColor = sada ? Theme.Accent : Theme.Text,
            BackColor = Color.Transparent, TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(16, 0, 0, 0)
        });

        var right = new Label
        {
            Text = sada ? Lang.T("today.now") : (slot.Target > 0 && day.Date == now.Date
                        ? Lang.T("today.inQueueWithTarget", items.Count, slot.Target)
                        : Lang.T("today.inQueue", items.Count)),
            Dock = DockStyle.Right, Width = 190, Font = sada ? Theme.SmallB : Theme.Small,
            ForeColor = sada ? Theme.Accent : Theme.Muted,
            BackColor = Color.Transparent, TextAlign = ContentAlignment.MiddleRight,
            Padding = new Padding(0, 0, 16, 0)
        };
        hdr.Controls.Add(right);
        card.Controls.Add(hdr);

        return card;
    }

    private Panel QueueRow(PlanItem p, int h)
    {
        var row = new Panel { Dock = DockStyle.Top, Height = h, BackColor = Color.Transparent };

        var lblFirma = new Label
        {
            Text = p.C.Firma,
            Location = new Point(16, 9), AutoSize = false, Height = 19,
            Font = Theme.BodyB, ForeColor = Theme.Text, BackColor = Color.Transparent
        };
        var lblSub = new Label
        {
            Text = $"{Lang.KanalDisplay(p.C.Kanal)}   ·   {p.C.Nalog}" + (p.Why.Length > 0 ? $"   ·   {p.Why}" : ""),
            Location = new Point(16, 28), AutoSize = false, Height = 17,
            Font = Theme.Small, ForeColor = Theme.Muted, BackColor = Color.Transparent
        };
        var akcija = new Label
        {
            Text = p.Akcija,
            AutoSize = false, Width = 108, Height = 18, Font = Theme.SmallB,
            ForeColor = p.IsFollowUp ? Theme.Danger : Theme.Accent,
            BackColor = Color.Transparent, TextAlign = ContentAlignment.MiddleRight
        };
        var btn = new FlatBtn(p.IsFollowUp ? Lang.T("today.btnReminderSent") : Lang.T("today.btnDone"), BtnKind.Default,
                              p.IsFollowUp ? 138 : 84)
        { Height = 30, Margin = new Padding(0) };

        var c = p.C;
        bool fu = p.IsFollowUp;
        btn.Click += (s, e) => { if (fu) DoMarkFollowUp(c); else DoMarkSent(c); };

        row.Controls.Add(lblFirma);
        row.Controls.Add(lblSub);
        row.Controls.Add(akcija);
        row.Controls.Add(btn);

        void Layout()
        {
            int right = row.ClientSize.Width - 16;
            btn.Location = new Point(right - btn.Width, (h - btn.Height) / 2);
            akcija.Location = new Point(btn.Left - 14 - akcija.Width, (h - akcija.Height) / 2);
            int textW = Math.Max(120, akcija.Left - 28);
            lblFirma.Width = textW;
            lblSub.Width = textW;
        }
        row.Resize += (s, e) => Layout();
        Layout();

        return row;
    }
}
