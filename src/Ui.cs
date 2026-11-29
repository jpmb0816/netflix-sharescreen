using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using System.Windows.Forms;

static class Theme {
    public static readonly Color Bg = Color.FromArgb(18, 18, 18);
    public static readonly Color Surface = Color.FromArgb(38, 38, 38);
    public static readonly Color SurfaceHover = Color.FromArgb(56, 56, 56);
    public static readonly Color Text = Color.FromArgb(242, 242, 242);
    public static readonly Color Muted = Color.FromArgb(150, 150, 150);
    public static readonly Color Accent = Color.FromArgb(229, 9, 20);
    public static readonly Color AccentHover = Color.FromArgb(246, 42, 52);

    public static Font F(float size, FontStyle style = FontStyle.Regular) { return new Font("Segoe UI", size, style); }

    public static GraphicsPath Round(Rectangle r, int rad) {
        var p = new GraphicsPath(); int d = rad * 2;
        p.AddArc(r.X, r.Y, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure(); return p;
    }

    public static void Smooth(Control c) {
        typeof(Control).GetMethod("SetStyle", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
            .Invoke(c, new object[] { ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true });
    }
}

// Borderless dark window with rounded corners, shadow, drag and close button.
class ModernForm : Form {
    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int val, int size);
    [DllImport("user32.dll")] static extern bool ReleaseCapture();
    [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr h, int msg, IntPtr w, IntPtr l);
    [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();

    protected readonly Label CloseBtn;

    public ModernForm(string title, int w, int h) {
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(w, h);
        BackColor = Theme.Bg; ForeColor = Theme.Text; Font = Theme.F(10); Text = title;
        DoubleBuffered = true;
        try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

        CloseBtn = new Label {
            Text = "", Font = new Font("Segoe MDL2 Assets", 8), ForeColor = Theme.Muted,
            TextAlign = ContentAlignment.MiddleCenter, Size = new Size(46, 34), Location = new Point(w - 46, 0), Cursor = Cursors.Hand
        };
        CloseBtn.MouseEnter += (s, e) => { if (CloseBtn.Enabled) { CloseBtn.BackColor = Theme.Accent; CloseBtn.ForeColor = Color.White; } };
        CloseBtn.MouseLeave += (s, e) => { CloseBtn.BackColor = Theme.Bg; CloseBtn.ForeColor = Theme.Muted; };
        CloseBtn.Click += (s, e) => { if (CloseBtn.Enabled) Close(); };
        var t = Lbl(title, 9, Theme.Muted, 14, 9);
        Controls.Add(CloseBtn); Controls.Add(t);
        Draggable(this); Draggable(t);
    }

    public void Draggable(Control c) {
        c.MouseDown += (s, e) => {
            if (e.Button == MouseButtons.Left) { ReleaseCapture(); SendMessage(Handle, 0xA1, (IntPtr)2, IntPtr.Zero); }
        };
    }

    protected override CreateParams CreateParams {
        get { var cp = base.CreateParams; cp.ClassStyle |= 0x20000; return cp; } // drop shadow
    }

    protected override void OnHandleCreated(EventArgs e) {
        base.OnHandleCreated(e);
        try { int v = 2; DwmSetWindowAttribute(Handle, 33, ref v, 4); } catch { } // Win11 rounded corners
    }

    public static Label Lbl(string s, float size, Color c, int x, int y, FontStyle st = FontStyle.Regular, int width = 0) {
        var l = new Label { Text = s, Font = Theme.F(size, st), ForeColor = c, BackColor = Color.Transparent, Location = new Point(x, y) };
        if (width > 0) l.MaximumSize = new Size(width, 0);
        l.AutoSize = true;
        return l;
    }

    public static LinkLabel Link(string text, string url, int x, int y) {
        var l = new LinkLabel {
            Text = text, AutoSize = true, Location = new Point(x, y), Font = Theme.F(9),
            LinkColor = Theme.Muted, ActiveLinkColor = Theme.Text, VisitedLinkColor = Theme.Muted,
            LinkBehavior = LinkBehavior.HoverUnderline, BackColor = Color.Transparent
        };
        l.LinkClicked += (s, e) => { try { Process.Start(url); } catch { } };
        return l;
    }
}

class FlatButton : Control {
    readonly bool primary; bool hover;
    public FlatButton(string text, bool primary) {
        Theme.Smooth(this);
        this.primary = primary; Text = text; Size = new Size(110, 38); Cursor = Cursors.Hand; BackColor = Theme.Bg;
        Font = Theme.F(10, primary ? FontStyle.Bold : FontStyle.Regular);
    }
    protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnTextChanged(EventArgs e) { Invalidate(); base.OnTextChanged(e); }
    protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }
    protected override void OnPaint(PaintEventArgs e) {
        var g = e.Graphics; g.Clear(BackColor); g.SmoothingMode = SmoothingMode.AntiAlias;
        Color c = !Enabled ? Theme.Surface : primary ? (hover ? Theme.AccentHover : Theme.Accent) : (hover ? Theme.SurfaceHover : Theme.Surface);
        using (var p = Theme.Round(new Rectangle(0, 0, Width - 1, Height - 1), 6)) using (var b = new SolidBrush(c)) g.FillPath(b, p);
        TextRenderer.DrawText(g, Text, Font, ClientRectangle, Enabled ? Color.White : Theme.Muted, c,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
    }
}

class Toggle : Control {
    bool on;
    public bool Checked { get { return on; } set { on = value; Invalidate(); } }
    public Toggle(string text, bool initial) {
        Theme.Smooth(this);
        Text = text; on = initial; Size = new Size(420, 26); Cursor = Cursors.Hand;
        Font = Theme.F(10); ForeColor = Theme.Text; BackColor = Theme.Bg;
    }
    protected override void OnClick(EventArgs e) { Checked = !on; base.OnClick(e); }
    protected override void OnPaint(PaintEventArgs e) {
        var g = e.Graphics; g.Clear(BackColor); g.SmoothingMode = SmoothingMode.AntiAlias;
        using (var p = Theme.Round(new Rectangle(0, 3, 40, 20), 10))
        using (var b = new SolidBrush(on ? Theme.Accent : Color.FromArgb(72, 72, 72))) g.FillPath(b, p);
        g.FillEllipse(Brushes.White, on ? 23 : 4, 6, 14, 14);
        TextRenderer.DrawText(g, Text, Font, new Rectangle(52, 0, Width - 52, Height), ForeColor, BackColor,
            TextFormatFlags.VerticalCenter | TextFormatFlags.Left);
    }
}

class Bar : Control {
    float shown, target;
    readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer { Interval = 15 };
    public Bar() {
        Theme.Smooth(this); BackColor = Theme.Bg; Size = new Size(496, 6);
        timer.Tick += (s, e) => {
            shown += (target - shown) * 0.2f;
            if (Math.Abs(target - shown) < 0.002f) { shown = target; timer.Stop(); }
            Invalidate();
        };
    }
    public float Value { get { return target; } set { target = Math.Max(0f, Math.Min(1f, value)); timer.Start(); } }
    protected override void OnPaint(PaintEventArgs e) {
        var g = e.Graphics; g.Clear(BackColor); g.SmoothingMode = SmoothingMode.AntiAlias;
        int r = Height / 2;
        using (var p = Theme.Round(new Rectangle(0, 0, Width - 1, Height - 1), r)) using (var b = new SolidBrush(Theme.Surface)) g.FillPath(b, p);
        int w = (int)((Width - 1) * shown);
        if (w >= Height) using (var p = Theme.Round(new Rectangle(0, 0, w, Height - 1), r)) using (var b = new SolidBrush(Theme.Accent)) g.FillPath(b, p);
    }
    protected override void Dispose(bool d) { if (d) timer.Dispose(); base.Dispose(d); }
}

// Rounded notice box with an info icon and wrapped text.
class InfoBox : Control {
    public InfoBox(string text) {
        Theme.Smooth(this);
        Text = text; BackColor = Theme.Bg; ForeColor = Theme.Muted; Font = Theme.F(9);
    }
    protected override void OnPaint(PaintEventArgs e) {
        var g = e.Graphics; g.Clear(BackColor); g.SmoothingMode = SmoothingMode.AntiAlias;
        using (var p = Theme.Round(new Rectangle(0, 0, Width - 1, Height - 1), 8)) using (var b = new SolidBrush(Theme.Surface)) g.FillPath(b, p);
        using (var f = new Font("Segoe MDL2 Assets", 11))
            TextRenderer.DrawText(g, "", f, new Point(14, 13), Theme.Accent, Theme.Surface);
        TextRenderer.DrawText(g, Text, Font, new Rectangle(42, 12, Width - 56, Height - 20), ForeColor, Theme.Surface,
            TextFormatFlags.WordBreak | TextFormatFlags.Left | TextFormatFlags.Top);
    }
}

// Selectable card with a radio dot, title and description.
class OptionCard : Control {
    readonly string title, detail; bool sel, hover;
    public bool Selected { get { return sel; } set { sel = value; Invalidate(); } }
    public OptionCard(string title, string detail) {
        Theme.Smooth(this);
        this.title = title; this.detail = detail;
        Size = new Size(496, 58); Cursor = Cursors.Hand; BackColor = Theme.Bg;
    }
    protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnPaint(PaintEventArgs e) {
        var g = e.Graphics; g.Clear(BackColor); g.SmoothingMode = SmoothingMode.AntiAlias;
        Color fill = hover ? Color.FromArgb(46, 46, 46) : Theme.Surface;
        using (var p = Theme.Round(new Rectangle(1, 1, Width - 3, Height - 3), 8)) {
            using (var b = new SolidBrush(fill)) g.FillPath(b, p);
            using (var pen = new Pen(sel ? Theme.Accent : Color.FromArgb(58, 58, 58), sel ? 2f : 1f)) g.DrawPath(pen, p);
        }
        int cy = Height / 2;
        using (var pen = new Pen(sel ? Theme.Accent : Theme.Muted, 2f)) g.DrawEllipse(pen, 16, cy - 9, 18, 18);
        if (sel) using (var b = new SolidBrush(Theme.Accent)) g.FillEllipse(b, 21, cy - 4, 8, 8);
        TextRenderer.DrawText(g, title, Theme.F(10, FontStyle.Bold), new Point(46, 9), Theme.Text, fill);
        TextRenderer.DrawText(g, detail, Theme.F(9), new Point(46, 30), Theme.Muted, fill);
    }
}

// Draws the app logo (logo.png, generated by build.ps1 and embedded as a resource).
class LogoBox : Control {
    static Image img;
    public LogoBox(int size) { Theme.Smooth(this); Size = new Size(size, size); BackColor = Theme.Bg; }
    protected override void OnPaint(PaintEventArgs e) {
        var g = e.Graphics; g.Clear(BackColor);
        g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        if (img == null) {
            var s = System.Reflection.Assembly.GetExecutingAssembly().GetManifestResourceStream("logo.png");
            if (s != null) img = Image.FromStream(s);
        }
        if (img != null) g.DrawImage(img, 0, 0, Width, Height);
    }
}
