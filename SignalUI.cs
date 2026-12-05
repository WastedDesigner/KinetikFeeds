// Kinetik Feeds 3.0: the Signal look (shared with Stats, Notes, Hub and Calendar) and the main window it opens in.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;

static class SigUI
{
    public struct Pal { public Color Bg, Panel, Ink, Mute, Rule, Acc, AccT, AccInk, Hover; public bool Light; }

    static Color C(int r, int g, int b) { return Color.FromArgb(r, g, b); }

    // Signal or Runner colours, dark or light; accent is an ARGB from Settings (0 = the theme's own: orange or yellow).
    public static Pal Palette(Theme th, int accent)
    {
        Runner = th.Runner;
        var p = th.Runner
            ? th.Light
                ? new Pal { Bg = C(244, 244, 242), Panel = C(255, 255, 255), Ink = C(10, 10, 10), Mute = C(76, 85, 85), Rule = C(225, 227, 225), Hover = C(235, 237, 235), Light = true }
                : new Pal { Bg = C(18, 22, 24), Panel = C(24, 29, 31), Ink = C(247, 247, 242), Mute = C(176, 190, 192), Rule = C(40, 47, 49), Hover = C(31, 37, 39) }
            : th.Light
                ? new Pal { Bg = C(247, 243, 235), Panel = C(255, 253, 248), Ink = C(8, 8, 7), Mute = C(107, 102, 92), Rule = C(217, 211, 197), Hover = C(236, 231, 219), Light = true }
                : new Pal { Bg = C(13, 14, 15), Panel = C(22, 24, 26), Ink = C(244, 241, 234), Mute = C(141, 146, 150), Rule = C(42, 45, 48), Hover = C(30, 33, 35) };
        p.Acc = accent != 0 ? Color.FromArgb(255, Color.FromArgb(accent)) : th.Accent;
        float lum = (0.3f * p.Acc.R + 0.59f * p.Acc.G + 0.11f * p.Acc.B) / 255;
        p.AccInk = lum > 0.55f ? C(8, 8, 7) : Color.White;
        p.AccT = p.Light && lum > 0.6f ? Draw.Mix(p.Acc, Color.Black, 0.6f) : p.Acc; // accent as text: yellow on paper needs darkening
        return p;
    }

    // The same colours as the suite's shared Look, so Settings and the dialogs use the shared controls in Signal/Runner.
    static Settings bound; static string boundKey; static KinetikSuite.Look boundLook;
    public static void Bind(Settings s)
    {
        bound = s;
        KinetikSuite.Look.Provider = () =>
        {
            string key = bound.ThemeName + "|" + bound.Accent;
            if (key != boundKey)
            {
                var th = Theme.Get(bound.ThemeName); var p = Palette(th, bound.Accent);
                boundLook = new KinetikSuite.Look { Name = th.Name, Light = th.Light, Bg = p.Bg, Nav = p.Bg, Card = p.Panel, Hover = p.Hover, Field = p.Panel, Border = p.Rule, Text = p.Ink, Sub = p.Mute, Accent = p.Acc, OnAccent = p.AccInk,
                    Warn = th.Light ? C(200, 40, 40) : C(255, 110, 110), Good = th.Light ? C(20, 140, 70) : C(110, 210, 140) };
                boundKey = key;
            }
            return boundLook;
        };
    }

    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int attr, ref int v, int size);
    // Windows 11: a dark or light title bar in the page colour (older Windows ignores it).
    public static void Chrome(IntPtr h, Pal p)
    {
        int dark = p.Light ? 0 : 1, cap = p.Bg.R | p.Bg.G << 8 | p.Bg.B << 16, txt = p.Ink.R | p.Ink.G << 8 | p.Ink.B << 16;
        DwmSetWindowAttribute(h, 20, ref dark, 4); DwmSetWindowAttribute(h, 35, ref cap, 4); DwmSetWindowAttribute(h, 36, ref txt, 4);
    }

    static bool? imp, bah;
    public static bool HasImpact { get { if (imp == null) imp = Draw.Has("Impact"); return imp.Value; } }
    public static bool Runner; // Runner headings are condensed Bahnschrift rather than Impact
    public static string Impact { get { return Runner && Draw.Has("Bahnschrift SemiBold Condensed") ? "Bahnschrift SemiBold Condensed" : HasImpact ? "Impact" : Draw.Family; } }
    public static string Body { get { if (bah == null) bah = Draw.Has("Bahnschrift"); return bah.Value ? "Bahnschrift" : Draw.Family; } }
}

class MainForm : Form
{
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr SendMessage(IntPtr h, int msg, IntPtr w, string l);

    readonly FeedsForm app;
    Settings c { get { return app.Cfg; } }
    SigUI.Pal P;
    float u = 1;
    readonly TextBox search = new TextBox();
    readonly Dictionary<string, Font> fonts = new Dictionary<string, Font>();
    int nav = -1; // -1 all headlines, -3 unread, -2 saved, otherwise a feed's index
    float scroll, maxScroll;
    string selLink;
    List<Story> rows = new List<Story>();
    readonly List<KeyValuePair<RectangleF, string>> hits = new List<KeyValuePair<RectangleF, string>>();
    RectangleF listArea;
    string hover = "";
    float rowH { get { return 54 * u; } }

    static readonly StringFormat Left = new StringFormat { FormatFlags = StringFormatFlags.NoWrap, Trimming = StringTrimming.EllipsisCharacter };
    static readonly StringFormat Wrap = new StringFormat { Trimming = StringTrimming.EllipsisWord };
    static readonly StringFormat Right = new StringFormat { Alignment = StringAlignment.Far, FormatFlags = StringFormatFlags.NoWrap, Trimming = StringTrimming.EllipsisCharacter };
    static readonly StringFormat Mid = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap };

    public MainForm(FeedsForm app)
    {
        this.app = app;
        SigUI.Bind(app.Cfg);
        Text = "Kinetik Feeds";
        Icon = app.AppIcon;
        AutoScaleMode = AutoScaleMode.None;
        DoubleBuffered = true;
        ResizeRedraw = true;
        KeyPreview = true;
        StartPosition = FormStartPosition.CenterScreen;
        u = DeviceDpi / 96f;
        ClientSize = new Size((int)(1240 * u), (int)(800 * u));
        MinimumSize = new Size((int)(760 * u), (int)(520 * u));
        search.BorderStyle = BorderStyle.None;
        search.TextChanged += (s, e) => { scroll = 0; Reload(); };
        Controls.Add(search);
        Theme();
        Reload();
    }

    void Theme()
    {
        var th = global::Theme.Get(c.ThemeName);
        P = SigUI.Palette(th, c.Accent);
        BackColor = P.Bg;
        search.BackColor = P.Panel; search.ForeColor = P.Ink;
        Invalidate();
    }

    protected override void OnShown(EventArgs e) { base.OnShown(e); ActiveControl = null; }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        SigUI.Chrome(Handle, P);
        SendMessage(search.Handle, 0x1501, (IntPtr)1, "Search headlines, feeds, saved…  (Ctrl+F)");
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) foreach (var f in fonts.Values) f.Dispose();
        base.Dispose(disposing);
    }

    Font F(float px, FontStyle st = FontStyle.Regular, string fam = null)
    {
        fam = fam ?? SigUI.Body;
        var key = fam + "|" + px + "|" + st + "|" + u;
        Font f;
        if (!fonts.TryGetValue(key, out f)) fonts[key] = f = new Font(fam, px * u, st, GraphicsUnit.Pixel);
        return f;
    }
    Font Imp(float px) { return F(px, FontStyle.Regular, SigUI.Impact); }

    // ---- data
    List<Story> BuildRows()
    {
        IEnumerable<Story> q;
        if (nav == -2) q = Saved.Items.ToList();
        else
        {
            q = app.Visible();
            if (nav == -3) q = q.Where(s => !ReadList.Has(s.Link));
            else if (nav >= 0) q = q.Where(s => s.Src == nav);
        }
        var t = search.Text.Trim();
        if (t != "") q = q.Where(s => (s.Title ?? "").IndexOf(t, StringComparison.CurrentCultureIgnoreCase) >= 0 || FeedsForm.SourceOf(s, c.List).IndexOf(t, StringComparison.CurrentCultureIgnoreCase) >= 0);
        return q.ToList();
    }

    // Called by the widget whenever something changed (a refresh finished, a headline was read or saved).
    public void Reload()
    {
        rows = BuildRows();
        if (nav >= c.List.Count) nav = -1;
        Invalidate();
    }

    Story Selected { get { return rows.FirstOrDefault(s => s.Link == selLink) ?? (rows.Count > 0 ? rows[0] : null); } }

    // ---- painting
    void Txt(Graphics g, string s, Font f, Color col, RectangleF r, StringFormat fmt)
    {
        using (var b = new SolidBrush(col)) g.DrawString(s ?? "", f, b, r, fmt);
    }

    void Box(Graphics g, RectangleF r, Color col, float w = 1) { Draw.Stroke(g, RectangleF.Inflate(r, -w / 2, -w / 2), 0, col, w); }

    // A square bordered button; returns its width so the next one can sit beside it.
    float Button(Graphics g, string text, float x, float y, string id, Color border, Color ink, bool fill = false)
    {
        var f = F(13, FontStyle.Bold);
        float w = g.MeasureString(text, f).Width + 26 * u, h = 32 * u;
        var r = new RectangleF(x, y, w, h);
        bool over = hover == id;
        if (fill || over) Draw.Fill(g, r, 0, fill ? border : P.Hover);
        Box(g, r, border);
        Txt(g, text, f, fill ? P.AccInk : ink, r, Mid);
        hits.Add(new KeyValuePair<RectangleF, string>(r, id));
        return w;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(P.Bg);
        g.SmoothingMode = SmoothingMode.None;
        g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
        hits.Clear();
        float W = ClientSize.Width, H = ClientSize.Height;
        float topH = 46 * u, navW = 230 * u, railW = W > 1000 * u ? 350 * u : 0;
        var sources = c.List;
        var visible = app.Visible();
        var unreadBy = visible.Where(s => !ReadList.Has(s.Link)).GroupBy(s => s.Src).ToDictionary(x => x.Key, x => x.Count());
        int unread = unreadBy.Values.Sum();

        using (var rule = new Pen(P.Rule, 1))
        {
            // top row: logo, name, version
            var logo = new RectangleF(24 * u, (topH - 24 * u) / 2, 24 * u, 24 * u);
            Draw.Fill(g, logo, 0, P.Acc);
            Txt(g, "K", Imp(18), P.AccInk, logo, Mid);
            Txt(g, "KINETIK FEEDS", F(13, FontStyle.Bold), P.Ink, new RectangleF(60 * u, 0, 160 * u, topH), new StringFormat { LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap });
            Txt(g, "v" + Program.Version, F(12), P.Mute, new RectangleF(176 * u, 0, 80 * u, topH), new StringFormat { LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap });
            g.DrawLine(rule, 0, topH, W, topH);
            g.DrawLine(rule, navW, topH, navW, H);
            if (railW > 0) g.DrawLine(rule, W - railW, topH, W - railW, H);

            // ---- sidebar
            float y = topH + 18 * u;
            Txt(g, "Library", F(13), P.Mute, new RectangleF(22 * u, y, 180 * u, 24 * u), Left); y += 28 * u;
            Action<string, int, string, int, Color?> item = (label, id, key, count, square) =>
            {
                var r = new RectangleF(12 * u, y, navW - 24 * u, 34 * u);
                bool on = nav == id, over = hover == key;
                if (on) Draw.Fill(g, r, 0, P.Acc); else if (over) Draw.Fill(g, r, 0, P.Hover);
                float tx = r.X + 10 * u;
                if (square != null) { Draw.Fill(g, new RectangleF(tx, r.Y + 12.5f * u, 9 * u, 9 * u), 0, square.Value); tx += 18 * u; }
                Txt(g, label, F(14, on ? FontStyle.Bold : FontStyle.Regular), on ? P.AccInk : P.Ink, new RectangleF(tx, r.Y, r.Right - tx - 44 * u, r.Height), new StringFormat { LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap, Trimming = StringTrimming.EllipsisCharacter });
                if (count > 0) Txt(g, count.ToString(), F(13, on ? FontStyle.Bold : FontStyle.Regular), on ? P.AccInk : P.Mute, new RectangleF(r.Right - 52 * u, r.Y, 42 * u, r.Height), new StringFormat { Alignment = StringAlignment.Far, LineAlignment = StringAlignment.Center });
                hits.Add(new KeyValuePair<RectangleF, string>(r, key));
                y += 34 * u;
            };
            item("All headlines", -1, "nav:-1", unread, null);
            item("Unread", -3, "nav:-3", unread, null);
            item("Saved", -2, "nav:-2", Saved.Items.Count, null);
            y += 14 * u;
            Txt(g, "Feeds", F(13), P.Mute, new RectangleF(22 * u, y, 180 * u, 24 * u), Left); y += 28 * u;
            for (int i = 0; i < sources.Count && y < H - 130 * u; i++)
                if (sources[i].On) item(sources[i].Name, i, "nav:" + i, unreadBy.ContainsKey(i) ? unreadBy[i] : 0, sources[i].Color);

            float fy = H - 96 * u;
            g.DrawLine(rule, 12 * u, fy, navW - 12 * u, fy);
            y = fy + 8 * u;
            foreach (var pair in new[] { new KeyValuePair<string, string>("Settings", "btn:settings"), new KeyValuePair<string, string>("Add feed…", "btn:addfeed") })
            {
                var r = new RectangleF(12 * u, y, navW - 24 * u, 34 * u);
                if (hover == pair.Value) Draw.Fill(g, r, 0, P.Hover);
                Txt(g, pair.Key, F(14), P.Ink, new RectangleF(r.X + 10 * u, r.Y, r.Width, r.Height), new StringFormat { LineAlignment = StringAlignment.Center });
                hits.Add(new KeyValuePair<RectangleF, string>(r, pair.Value));
                y += 34 * u;
            }

            // ---- main column
            float x0 = navW + 24 * u, x1 = W - railW - 24 * u;
            float hy = topH + 14 * u, ruleY = hy + 100 * u;
            int scope = nav == -2 ? Saved.Items.Count : nav == -1 || nav == -3 ? unread : unreadBy.ContainsKey(nav) ? unreadBy[nav] : 0;
            string big = scope.ToString();
            var bigF = Imp(112);
            float bw = g.MeasureString(big, bigF, 9999, Left).Width - 14 * u;
            Txt(g, big, bigF, P.Ink, new RectangleF(x0 - 4 * u, hy - 20 * u, bw + 40 * u, 150 * u), Left);
            string title = nav == -2 ? "Saved" : nav == -3 ? "Unread" : nav >= 0 && nav < sources.Count ? sources[nav].Name : "All headlines";
            float tx = x0 + bw + 14 * u;
            Txt(g, rows.Count + (rows.Count == 1 ? " HEADLINE" : " HEADLINES"), F(11, FontStyle.Bold), P.AccT, new RectangleF(tx, ruleY - 62 * u, 300 * u, 16 * u), Left);
            Txt(g, title.ToUpperInvariant(), Imp(34), P.Ink, new RectangleF(tx, ruleY - 50 * u, Math.Max(40 * u, x1 - tx - 235 * u), 46 * u), Left);
            Draw.Fill(g, new RectangleF(x0, ruleY, x1 - x0, 5 * u), 0, P.Ink);

            // header buttons, right to left
            float by = ruleY - 44 * u, bx = x1;
            var addF = F(13, FontStyle.Bold);
            string[][] btns = { new[] { "Mark all read", "btn:markall" }, new[] { app.Busy ? "Updating…" : "Refresh", "btn:refresh" } };
            foreach (var b in btns)
            {
                float bwid = g.MeasureString(b[0], addF).Width + 26 * u;
                bx -= bwid; Button(g, b[0], bx, by, b[1], P.Ink, P.Ink); bx -= 8 * u;
            }

            // search field (a real TextBox inside a bordered panel)
            float sy = ruleY + 18 * u, sh = 38 * u;
            var sr = new RectangleF(x0, sy, x1 - x0, sh);
            Draw.Fill(g, sr, 0, P.Panel); Box(g, sr, search.Focused ? P.Acc : P.Rule);
            search.Font = F(14);
            search.SetBounds((int)(x0 + 12 * u), (int)(sy + (sh - search.PreferredHeight) / 2), (int)(x1 - x0 - 24 * u), search.PreferredHeight);

            // column headings
            float ageW = 64 * u, feedW = Math.Min(170 * u, (x1 - x0) * 0.25f), feedX = x1 - ageW - feedW;
            float chY = sy + sh + 12 * u, chH = 28 * u;
            var hf = F(11, FontStyle.Bold);
            Txt(g, "N°", hf, P.Mute, new RectangleF(x0 + 6 * u, chY, 40 * u, chH), Left);
            Txt(g, "HEADLINE", hf, P.Mute, new RectangleF(x0 + 44 * u, chY, 200 * u, chH), Left);
            Txt(g, "FEED", hf, P.Mute, new RectangleF(feedX, chY, feedW, chH), Left);
            Txt(g, "AGE", hf, P.Mute, new RectangleF(x1 - ageW, chY, ageW - 6 * u, chH), Right);
            using (var ink = new Pen(P.Ink, 1)) g.DrawLine(ink, x0, chY + chH, x1, chY + chH);

            // rows
            listArea = new RectangleF(x0, chY + chH + 1, x1 - x0, H - (chY + chH + 1));
            maxScroll = Math.Max(0, rows.Count * rowH - listArea.Height + 12 * u);
            scroll = Math.Max(0, Math.Min(scroll, maxScroll));
            var sel = Selected;
            g.SetClip(listArea);
            if (rows.Count == 0)
                Txt(g, search.Text.Trim() != "" ? "No headlines match." : app.Busy ? "Loading headlines…" : nav == -2 ? "Nothing saved yet." : sources.Count == 0 ? "No feeds yet. Use Add feed…" : "Nothing new.", F(14), P.Mute, new RectangleF(x0 + 6 * u, listArea.Y + 18 * u, listArea.Width, 24 * u), Left);
            var sources2 = sources;
            for (int i = 0; i < rows.Count; i++)
            {
                var s = rows[i];
                float ry = listArea.Y + i * rowH - scroll;
                if (ry + rowH < listArea.Y || ry > listArea.Bottom) continue;
                var row = new RectangleF(x0, ry, x1 - x0, rowH);
                bool isSel = sel != null && ReferenceEquals(s, sel), isRead = ReadList.Has(s.Link);
                string key = "row:" + i;
                if (isSel || hover == key) Draw.Fill(g, row, 0, P.Hover);
                hits.Add(new KeyValuePair<RectangleF, string>(RectangleF.Intersect(row, listArea), key));
                Txt(g, (i + 1).ToString("00"), F(12, isSel ? FontStyle.Bold : FontStyle.Regular), isSel ? P.AccT : P.Mute, new RectangleF(x0 + 6 * u, ry, 36 * u, rowH), new StringFormat { LineAlignment = StringAlignment.Center });
                Color feed = s.Src >= 0 && s.Src < sources2.Count ? sources2[s.Src].Color : P.Acc;
                Draw.Fill(g, new RectangleF(x0 + 44 * u, ry + 9 * u, 4 * u, rowH - 18 * u), 0, isRead ? Color.FromArgb(110, feed) : feed);
                float ttx = x0 + 58 * u;
                var tf = F(14.5f, isRead ? FontStyle.Regular : FontStyle.Bold);
                float th = tf.GetHeight(g) * 2;
                Txt(g, s.Title, tf, isRead ? P.Mute : P.Ink, new RectangleF(ttx, ry + (rowH - th) / 2, Math.Max(10, feedX - ttx - 14 * u), th), Wrap);
                Txt(g, FeedsForm.SourceOf(s, sources2), F(12), P.Mute, new RectangleF(feedX, ry + (Saved.Has(s.Link) ? 10 * u : 0), feedW - 8 * u, rowH - (Saved.Has(s.Link) ? 20 * u : 0)), new StringFormat { LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap, Trimming = StringTrimming.EllipsisCharacter });
                if (Saved.Has(s.Link)) Txt(g, "SAVED", F(10, FontStyle.Bold), P.AccT, new RectangleF(feedX, ry + rowH - 22 * u, feedW, 14 * u), Left);
                Txt(g, FeedsForm.Ago(s.When).ToUpperInvariant(), Imp(17), isRead ? P.Mute : P.Ink, new RectangleF(x1 - ageW, ry, ageW - 6 * u, rowH), new StringFormat { Alignment = StringAlignment.Far, LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap });
                g.DrawLine(rule, x0, ry + rowH - 1, x1, ry + rowH - 1);
            }
            g.ResetClip();
            if (maxScroll > 0)
            {
                float barH = Math.Max(30 * u, listArea.Height * listArea.Height / (rows.Count * rowH));
                Draw.Fill(g, new RectangleF(x1 + 12 * u, listArea.Y + (listArea.Height - barH) * scroll / maxScroll, 3 * u, barH), 0, P.Rule);
            }

            // ---- reading rail
            if (railW > 0) PaintRail(g, W - railW, topH, railW, H, sel, sources, rule);
        }
    }

    void PaintRail(Graphics g, float rx, float top, float rw, float H, Story sel, List<Source> sources, Pen rule)
    {
        float x = rx + 20 * u, w = rw - 40 * u, y = top + 18 * u;
        if (sel != null)
        {
            int idx = rows.IndexOf(sel);
            string kick = (FeedsForm.SourceOf(sel, sources) + "  ·  ").ToUpperInvariant();
            var kf = F(11, FontStyle.Bold);
            Txt(g, kick, kf, P.Mute, new RectangleF(x, y, w, 16 * u), Left);
            Txt(g, FeedsForm.Ago(sel.When) == "" ? "" : FeedsForm.Ago(sel.When).ToUpperInvariant() + " AGO", kf, P.AccT, new RectangleF(x + g.MeasureString(kick, kf, 9999, Left).Width - 4 * u, y, w, 16 * u), Left);
            y += 24 * u;
            var tf = Imp(28); var nf = F(11, FontStyle.Bold);
            string t = (sel.Title ?? "").ToUpperInvariant();
            float th = Math.Min(g.MeasureString(t, tf, (int)(w - 28 * u)).Height, tf.GetHeight(g) * 6);
            float bh = 5 * u + 14 * u + 16 * u + 8 * u + th + 14 * u + (sel.When == DateTime.MinValue ? 0 : 20 * u);
            var block = new RectangleF(x, y, w, bh);
            Draw.Fill(g, block, 0, P.Acc);
            Draw.Fill(g, new RectangleF(x, y, w, 5 * u), 0, P.Ink);
            Txt(g, "Nº" + (idx + 1).ToString("00") + (sel.When == DateTime.MinValue ? "" : "  ·  " + FeedsForm.Stamp(sel.When)), nf, P.AccInk, new RectangleF(x + 14 * u, y + 19 * u, w - 28 * u, 16 * u), Left);
            Txt(g, t, tf, P.AccInk, new RectangleF(x + 14 * u, y + 43 * u, w - 28 * u, th + 2), Wrap);
            y += bh + 14 * u;

            bool web = FeedsForm.IsWeb(sel.Link);
            float bx = x;
            if (web)
            {
                bx += Button(g, "Open reader", bx, y, "btn:read", P.Acc, P.AccT) + 8 * u;
                bx += Button(g, Saved.Has(sel.Link) ? "Saved" : "Save", bx, y, "btn:save", P.Ink, P.Ink) + 8 * u;
                Button(g, "Browser ↗", bx, y, "btn:browser", P.Ink, P.Ink);
                y += 32 * u + 22 * u;
            }
        }
        else Txt(g, "Pick a headline to preview it here.", F(13), P.Mute, new RectangleF(x, y, w, 40 * u), Wrap);

        Action<string, string> section = (name, note) =>
        {
            Txt(g, name.ToUpperInvariant(), Imp(20), P.Ink, new RectangleF(x, y, w * 0.6f, 28 * u), Left);
            Txt(g, note, F(12), P.Mute, new RectangleF(x, y + 7 * u, w, 18 * u), Right);
            Draw.Fill(g, new RectangleF(x, y + 28 * u, w, 2 * u), 0, P.Ink);
            y += 38 * u;
        };
        Action<string, bool?, string> line = (text, on, id) =>
        {
            var r = new RectangleF(x, y, w, 38 * u);
            if (on != null)
            {
                var sw = new RectangleF(x, y + 10 * u, 34 * u, 18 * u);
                if (on.Value) { Draw.Fill(g, sw, 0, P.Acc); Draw.Fill(g, new RectangleF(sw.X + 18 * u, sw.Y + 3 * u, 12 * u, 12 * u), 0, P.AccInk); }
                else { Box(g, sw, P.Ink); Draw.Fill(g, new RectangleF(sw.X + 3 * u, sw.Y + 3 * u, 12 * u, 12 * u), 0, P.Ink); }
                Txt(g, text, F(13), P.Ink, new RectangleF(x + 46 * u, y, w - 46 * u, 38 * u), new StringFormat { LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap, Trimming = StringTrimming.EllipsisCharacter });
                if (id != null) hits.Add(new KeyValuePair<RectangleF, string>(r, id));
            }
            else Txt(g, text, F(13), P.Mute, new RectangleF(x, y, w, 38 * u), new StringFormat { LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap, Trimming = StringTrimming.EllipsisCharacter });
            g.DrawLine(rule, x, y + 38 * u - 1, x + w, y + 38 * u - 1);
            y += 38 * u;
        };
        int muted = c.MuteWords.Split(',', ';', '\n').Count(v => v.Trim() != ""), lit = c.HighlightWords.Split(',', ';', '\n').Count(v => v.Trim() != "");
        section("Filters", (muted + lit) + " word" + (muted + lit == 1 ? "" : "s"));
        line(muted > 0 ? "Muted: " + string.Join(", ", c.MuteWords.Split(',', ';', '\n').Select(v => v.Trim()).Where(v => v != "")) : "No muted words", muted > 0, null);
        line(lit > 0 ? "Highlighted: " + string.Join(", ", c.HighlightWords.Split(',', ';', '\n').Select(v => v.Trim()).Where(v => v != "")) : "No highlighted words", lit > 0, null);
        line("Hide read headlines", c.HideRead, "btn:hideread");
        y += 12 * u;
        section("Refresh", "every " + c.RefreshMin + " min");
        int on2 = sources.Count(s => s.On);
        string last = app.Busy ? "Updating…" : app.FetchedAt == DateTime.MinValue ? "Not checked yet" : "Last checked " + app.FetchedAt.ToString("HH:mm");
        line(last + "  ·  " + on2 + (on2 == 1 ? " feed" : " feeds") + "  ·  " + app.Errors.Count + (app.Errors.Count == 1 ? " error" : " errors"), null, null);
    }

    // ---- input
    string HitAt(Point p)
    {
        for (int i = hits.Count - 1; i >= 0; i--) if (hits[i].Key.Contains(p)) return hits[i].Value;
        return "";
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        var h = HitAt(e.Location);
        if (h != hover) { hover = h; Invalidate(); }
        Cursor = h != "" ? Cursors.Hand : Cursors.Default;
        base.OnMouseMove(e);
    }

    protected override void OnMouseLeave(EventArgs e) { if (hover != "") { hover = ""; Invalidate(); } base.OnMouseLeave(e); }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        scroll = Math.Max(0, Math.Min(maxScroll, scroll - e.Delta / 120f * rowH * 1.5f));
        Invalidate();
        base.OnMouseWheel(e);
    }

    Story RowOf(string id)
    {
        int i;
        return id.StartsWith("row:") && int.TryParse(id.Substring(4), out i) && i >= 0 && i < rows.Count ? rows[i] : null;
    }

    protected override void OnMouseDoubleClick(MouseEventArgs e)
    {
        var s = RowOf(HitAt(e.Location));
        if (s != null && e.Button == MouseButtons.Left) { selLink = s.Link; app.OpenReader(s); }
        base.OnMouseDoubleClick(e);
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        var id = HitAt(e.Location);
        if (id == "") { ActiveControl = null; return; }
        var row = RowOf(id);
        if (row != null)
        {
            ActiveControl = null; selLink = row.Link; Invalidate();
            if (e.Button == MouseButtons.Right) RowMenu(row);
            return;
        }
        if (e.Button != MouseButtons.Left) return;
        var sel = Selected;
        if (id.StartsWith("nav:")) { nav = int.Parse(id.Substring(4)); scroll = 0; Reload(); }
        else switch (id)
        {
            case "btn:refresh": app.FetchAll(); Invalidate(); break;
            case "btn:markall": app.MarkAllRead(); break;
            case "btn:settings": app.OpenSettings(null); break;
            case "btn:addfeed": app.OpenSettings("Feeds"); break;
            case "btn:read": if (sel != null) app.OpenReader(sel); break;
            case "btn:browser": if (sel != null) app.Open(sel); break;
            case "btn:save": if (sel != null) app.Save(sel); break;
            case "btn:hideread": c.HideRead = !c.HideRead; app.Apply(); break;
        }
    }

    void RowMenu(Story s)
    {
        var m = new ContextMenuStrip();
        bool read = ReadList.Has(s.Link), web = FeedsForm.IsWeb(s.Link);
        if (web) m.Items.Add("Read here", null, (a, b) => app.OpenReader(s));
        if (web) m.Items.Add("Open in browser", null, (a, b) => app.Open(s));
        if (Saved.Has(s.Link)) m.Items.Add("Remove from saved", null, (a, b) => { Saved.Remove(s.Link); app.Render(); });
        else if (web) m.Items.Add("Save for later", null, (a, b) => app.Save(s));
        if (s.Link != null) m.Items.Add(read ? "Mark as unread" : "Mark as read", null, (a, b) => { if (read) ReadList.Remove(s.Link); else ReadList.Add(new[] { s.Link }); app.Render(); });
        if (web) m.Items.Add("Copy link", null, (a, b) => { try { Clipboard.SetText(s.Link); } catch { } });
        m.Closed += (a, b) => BeginInvoke((Action)m.Dispose);
        m.Show(Cursor.Position);
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys key)
    {
        if (key == (Keys.Control | Keys.F)) { search.Focus(); search.SelectAll(); return true; }
        if (key == Keys.F5) { app.FetchAll(); return true; }
        if (!search.Focused && (key == Keys.Down || key == Keys.Up || key == Keys.Enter))
        {
            int i = rows.IndexOf(Selected);
            if (key == Keys.Enter) { if (i >= 0) app.OpenReader(rows[i]); return true; }
            if (rows.Count == 0) return true;
            i = Math.Max(0, Math.Min(rows.Count - 1, i + (key == Keys.Down ? 1 : -1)));
            selLink = rows[i].Link;
            float top = i * rowH, view = listArea.Height;
            if (top < scroll) scroll = top; else if (top + rowH > scroll + view) scroll = top + rowH - view + 12 * u;
            Invalidate();
            return true;
        }
        if (key == Keys.Escape && search.Focused) { search.Clear(); ActiveControl = null; return true; }
        return base.ProcessCmdKey(ref msg, key);
    }

    public void Shot(string path)
    {
        using (var bmp = new Bitmap(Width, Height)) { DrawToBitmap(bmp, new Rectangle(0, 0, Width, Height)); bmp.Save(path, System.Drawing.Imaging.ImageFormat.Png); }
    }
}
