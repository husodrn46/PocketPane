using System.Drawing.Drawing2D;
using System.Reflection;
using System.Text.Json;

namespace PocketPane;

internal static class Theme
{
    public static Stream Asset(string key) => Assembly.GetExecutingAssembly().GetManifestResourceStream(key)!;
    private static readonly JsonElement tokens = JsonDocument.Parse(Asset("Tokens")).RootElement;
    public static bool Dark { get; set; }
    public static Color ColorOf(string key)
    {
        if (SystemInformation.HighContrast)
            return key is "canvas" or "surface" ? SystemColors.Window :
                   key == "accent" ? SystemColors.Highlight : key == "onAccent" ? SystemColors.HighlightText : SystemColors.WindowText;
        return ColorTranslator.FromHtml(tokens.GetProperty(Dark ? "dark" : "light").GetProperty(key).GetString()!);
    }

    public static Font Face(int pixels, bool bold = false) =>
        new("Segoe UI Variable", pixels * .75f, bold ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Point);
}

internal sealed class ActionButton : Button
{
    internal bool Active;
    internal string? Symbol;
    private readonly Font glyph = new("Segoe Fluent Icons", 12);
    protected override void Dispose(bool disposing)
    {
        if (disposing) glyph.Dispose();
        base.Dispose(disposing);
    }
    public ActionButton(string label, Action action)
    {
        Text = label;
        AccessibleName = label;
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 0;
        Font = Theme.Face(14);
        Cursor = Cursors.Hand;
        Click += (_, _) => action();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        int d = LogicalToDeviceUnits(16);
        var g = e.Graphics;
        g.Clear(Parent!.BackColor);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using var path = new GraphicsPath();
        path.AddArc(1, 1, d, d, 180, 90);
        path.AddArc(Width - d - 1, 1, d, d, 270, 90);
        path.AddArc(Width - d - 1, Height - d - 1, d, d, 0, 90);
        path.AddArc(1, Height - d - 1, d, d, 90, 90);
        path.CloseFigure();
        bool hover = ClientRectangle.Contains(PointToClient(MousePosition));
        using var fill = new SolidBrush(Theme.ColorOf(Active ? "accent" : hover ? "canvas" : "surface"));
        g.FillPath(fill, path);
        if (Focused && ShowFocusCues)
        {
            using var pen = new Pen(Theme.ColorOf(Active ? "onAccent" : "accent"), LogicalToDeviceUnits(2)) { Alignment = PenAlignment.Inset };
            g.DrawPath(pen, path);
        }
        TextRenderer.DrawText(g, Symbol ?? Text, Symbol == null ? Font : glyph, ClientRectangle, Theme.ColorOf(Active ? "onAccent" : "text"),
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
    }
}

internal sealed class Overlay : Form
{
    public readonly Label Caption = new() { TextAlign = ContentAlignment.MiddleLeft, AutoEllipsis = true, UseMnemonic = false };
    public readonly List<ActionButton> Actions = [];
    private readonly ToolTip tips = new();
    protected override void Dispose(bool disposing)
    {
        if (disposing) tips.Dispose();
        base.Dispose(disposing);
    }
    protected override bool ShowWithoutActivation => true;
    public Overlay()
    {
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
        AutoScaleMode = AutoScaleMode.None;
        Font = Theme.Face(14);
        DoubleBuffered = true;
        Controls.Add(Caption);
    }

    public ActionButton Add(string text, Action action, int width)
    {
        var button = new ActionButton(text, action) { Tag = width, TabIndex = Actions.Count };
        Actions.Add(button);
        Controls.Add(button);
        return button;
    }

    public void Present(Form owner, Rectangle rect, double alpha)
    {
        if (alpha <= 0 || owner.WindowState == FormWindowState.Minimized)
        {
            if (Visible) Hide();
            return;
        }
        if (Bounds != rect) Bounds = rect;
        double opacity = SystemInformation.HighContrast ? 1 : alpha * .94;
        if (Opacity != opacity) Opacity = opacity;
        if (!Visible) Show(owner);
    }

    public void Arrange(int dpi, bool centered)
    {
        int Px(int x) => x * dpi / 96;
        bool compact = Width < Px(416);
        int ControlWidth(ActionButton b) => Px(compact ? 40 : (int)b.Tag!);
        int total = Actions.Sum(b => ControlWidth(b) + Px(8));
        int x = centered ? (Width - total + Px(8)) / 2 : Width - total;
        Caption.SetBounds(Px(8), 0, Math.Max(0, x - Px(12)), Height);
        foreach (var b in Actions)
        {
            int width = ControlWidth(b);
            string? symbol = (compact || !centered && b.TabIndex > 0) ? b.Text switch
            {
                "Settings" => "\uE713", "Pin" => "\uE718", "Audio" => "\uE767",
                "Unmute" => "\uE74F", "Full screen" => "\uE740", "Exit full" => "\uE73F",
                "Disconnect" => "\uE71A", "−" => "\uE921", "□" => "\uE922",
                "❐" => "\uE923", "×" => "\uE8BB", _ => null
            } : null;
            if (b.Symbol != symbol)
            {
                b.Symbol = symbol;
                b.Invalidate();
            }
            if (tips.GetToolTip(b) != b.AccessibleName) tips.SetToolTip(b, b.AccessibleName);
            b.SetBounds(x, Px(8), width, Px(40));
            x += width + Px(8);
        }
    }
}
