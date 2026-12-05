using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace KingSyah.WifiReset
{
    internal static class Ui
    {
        public static readonly float Scale = GetScale();

        public static readonly Color Bg = Color.FromArgb(14, 16, 22);
        public static readonly Color Card = Color.FromArgb(22, 26, 35);
        public static readonly Color CardActive = Color.FromArgb(26, 32, 46);
        public static readonly Color Border = Color.FromArgb(38, 44, 60);
        public static readonly Color Text = Color.FromArgb(230, 233, 242);
        public static readonly Color Muted = Color.FromArgb(138, 147, 168);
        public static readonly Color Accent = Color.FromArgb(34, 211, 238);
        public static readonly Color Violet = Color.FromArgb(139, 92, 246);
        public static readonly Color Green = Color.FromArgb(52, 211, 153);
        public static readonly Color Amber = Color.FromArgb(251, 191, 36);
        public static readonly Color Red = Color.FromArgb(248, 113, 113);

        public static readonly Font FontTitle = new Font("Segoe UI Semibold", 10f);
        public static readonly Font FontSmall = new Font("Segoe UI", 8.25f);
        public static readonly Font FontStatus = new Font("Segoe UI Semibold", 8.75f);

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

        private static float GetScale()
        {
            try { using (Graphics g = Graphics.FromHwnd(IntPtr.Zero)) { return g.DpiX / 96f; } }
            catch { return 1f; }
        }

        public static int S(int v) { return (int)Math.Round(v * Scale); }
        public static float Sf(float v) { return v * Scale; }

        public static void DarkTitle(IntPtr handle)
        {
            try
            {
                int on = 1;
                DwmSetWindowAttribute(handle, 20, ref on, 4);   // dark title bar (Win10 20H1+/Win11)
                DwmSetWindowAttribute(handle, 19, ref on, 4);   // dark title bar (older Win10)
                int caption = 0x16100E;                          // BGR of #0E1016 (Win11)
                DwmSetWindowAttribute(handle, 35, ref caption, 4);
            }
            catch { }
        }

        public static GraphicsPath Round(RectangleF r, float radius)
        {
            float d = radius * 2f;
            var p = new GraphicsPath();
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        public static Color Shade(Color c, float f)
        {
            int r = Math.Max(0, Math.Min(255, (int)(c.R * f)));
            int g = Math.Max(0, Math.Min(255, (int)(c.G * f)));
            int b = Math.Max(0, Math.Min(255, (int)(c.B * f)));
            return Color.FromArgb(r, g, b);
        }
    }

    internal sealed class StepItem : Control
    {
        private StepState state = StepState.Pending;
        private StepResult result;
        private float angle;
        private readonly Timer spin = new Timer();

        public readonly int Number;
        public readonly string Key;
        public readonly bool IsPing;

        public StepItem(int number, string key, bool isPing)
        {
            Number = number; Key = key; IsPing = isPing;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Ui.Bg;
            spin.Interval = 30;
            spin.Tick += delegate { angle = (angle + 14f) % 360f; Invalidate(); };
        }

        public StepState State { get { return state; } }
        public StepResult Result { get { return result; } }

        public bool HasIssue
        {
            get
            {
                return (state == StepState.Warning || state == StepState.Failed)
                       && result != null && result.Issue != Issue.Cancelled && result.Issue != Issue.None;
            }
        }

        public void SetState(StepState s, StepResult r)
        {
            state = s;
            result = r;
            if (s == StepState.Running) spin.Start(); else spin.Stop();
            Cursor = HasIssue ? Cursors.Hand : Cursors.Default;
            Invalidate();
        }

        private Color StateColor()
        {
            switch (state)
            {
                case StepState.Running: return Ui.Accent;
                case StepState.Success: return Ui.Green;
                case StepState.Warning: return Ui.Amber;
                case StepState.Failed: return Ui.Red;
                default: return Ui.Muted;
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(BackColor);
            g.SmoothingMode = SmoothingMode.AntiAlias;

            var rect = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            using (GraphicsPath path = Ui.Round(rect, Ui.Sf(9)))
            {
                Color fill = state == StepState.Running ? Ui.CardActive : Ui.Card;
                using (var b = new SolidBrush(fill)) g.FillPath(b, path);
                Color edge = Ui.Border;
                if (state == StepState.Running) edge = Color.FromArgb(110, Ui.Accent);
                else if (HasIssue) edge = Color.FromArgb(90, StateColor());
                using (var p = new Pen(edge, 1f)) g.DrawPath(p, path);
            }

            int d = Ui.S(22);
            var ir = new Rectangle(Ui.S(10), (Height - d) / 2, d, d);
            DrawIcon(g, ir);

            string title = Loc.T("step." + Key + ".t");
            string sub = Loc.T("step." + Key + ".d");
            Color subColor = Ui.Muted;
            if (HasIssue) { sub = Loc.IssueMsg(result.Issue, result.ExitCode); subColor = StateColor(); }

            int tx = ir.Right + Ui.S(10);
            int statusW = Ui.S(130);
            int textW = Width - tx - statusW - Ui.S(18);
            TextFormatFlags f = TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine;
            TextRenderer.DrawText(g, title, Ui.FontTitle, new Rectangle(tx, Ui.S(3), textW, Ui.S(17)), Ui.Text, f);
            TextRenderer.DrawText(g, sub, Ui.FontSmall, new Rectangle(tx, Ui.S(19), textW, Ui.S(14)), subColor, f);
            TextRenderer.DrawText(g, Loc.StatusText(state, result, IsPing), Ui.FontStatus,
                new Rectangle(Width - statusW - Ui.S(12), 0, statusW, Height),
                state == StepState.Pending ? Ui.Muted : StateColor(),
                f | TextFormatFlags.Right | TextFormatFlags.VerticalCenter);
        }

        private void DrawIcon(Graphics g, Rectangle ir)
        {
            Color c = StateColor();
            float lw = Ui.Sf(2.1f);
            float x = ir.X, y = ir.Y, w = ir.Width;

            if (state == StepState.Pending)
            {
                using (var p = new Pen(Ui.Border, Ui.Sf(1.5f))) g.DrawEllipse(p, ir.X + 1, ir.Y + 1, ir.Width - 2, ir.Height - 2);
                TextRenderer.DrawText(g, Number.ToString(), Ui.FontSmall, ir, Ui.Muted,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                return;
            }
            if (state == StepState.Running)
            {
                var r = new RectangleF(ir.X + 2, ir.Y + 2, ir.Width - 4, ir.Height - 4);
                using (var p = new Pen(Ui.Border, lw)) g.DrawEllipse(p, r);
                using (var p = new Pen(Ui.Accent, lw)) { p.StartCap = LineCap.Round; p.EndCap = LineCap.Round; g.DrawArc(p, r, angle, 100f); }
                return;
            }

            using (var b = new SolidBrush(Color.FromArgb(38, c))) g.FillEllipse(b, ir);
            using (var p = new Pen(c, lw))
            {
                p.StartCap = LineCap.Round; p.EndCap = LineCap.Round; p.LineJoin = LineJoin.Round;
                if (state == StepState.Success)
                {
                    g.DrawLines(p, new PointF[] {
                        new PointF(x + w * 0.28f, y + w * 0.52f),
                        new PointF(x + w * 0.44f, y + w * 0.68f),
                        new PointF(x + w * 0.73f, y + w * 0.34f) });
                }
                else if (state == StepState.Failed)
                {
                    g.DrawLine(p, x + w * 0.34f, y + w * 0.34f, x + w * 0.66f, y + w * 0.66f);
                    g.DrawLine(p, x + w * 0.66f, y + w * 0.34f, x + w * 0.34f, y + w * 0.66f);
                }
                else
                {
                    g.DrawLine(p, x + w * 0.5f, y + w * 0.27f, x + w * 0.5f, y + w * 0.56f);
                    g.DrawLine(p, x + w * 0.5f, y + w * 0.72f, x + w * 0.5f, y + w * 0.73f);
                }
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) spin.Dispose();
            base.Dispose(disposing);
        }
    }

    internal sealed class GradientButton : Control
    {
        private bool hover, down;
        private Color a = Ui.Accent, b = Ui.Violet;
        public int Radius = 12;

        public GradientButton()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            TabStop = true;
            Cursor = Cursors.Hand;
            BackColor = Ui.Bg;
            Font = new Font("Segoe UI Semibold", 11f);
        }

        public void SetColors(Color from, Color to) { a = from; b = to; Invalidate(); }

        protected override void OnTextChanged(EventArgs e) { Invalidate(); base.OnTextChanged(e); }
        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; down = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { down = true; Focus(); Invalidate(); base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { down = false; Invalidate(); base.OnMouseUp(e); }
        protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }
        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }
        protected override bool IsInputKey(Keys keyData) { return keyData == Keys.Enter || keyData == Keys.Space || base.IsInputKey(keyData); }
        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space) { OnClick(EventArgs.Empty); e.Handled = true; }
            base.OnKeyDown(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(BackColor);
            if (Width < 4 || Height < 4) return;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            Color c1 = a, c2 = b;
            if (!Enabled) { c1 = Color.FromArgb(48, 54, 70); c2 = c1; }
            else if (down) { c1 = Ui.Shade(a, 0.82f); c2 = Ui.Shade(b, 0.82f); }
            else if (hover) { c1 = Ui.Shade(a, 1.12f); c2 = Ui.Shade(b, 1.12f); }

            var rect = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            using (GraphicsPath path = Ui.Round(rect, Ui.Sf(Radius)))
            using (var br = new LinearGradientBrush(new RectangleF(0, 0, Width, Height), c1, c2, LinearGradientMode.Horizontal))
            {
                g.FillPath(br, path);
                if (Focused && Enabled)
                    using (var p = new Pen(Color.FromArgb(160, 255, 255, 255), 1.5f)) g.DrawPath(p, path);
            }
            TextRenderer.DrawText(g, Text, Font, ClientRectangle, Enabled ? Color.White : Ui.Muted,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
        }
    }

    internal sealed class LangToggle : Control
    {
        public event EventHandler Changed;

        public LangToggle()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Ui.Bg;
            Cursor = Cursors.Hand;
            TabStop = false;
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            bool en = e.X >= Width / 2;
            if (en != Loc.English)
            {
                Loc.English = en;
                Invalidate();
                if (Changed != null) Changed(this, EventArgs.Empty);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(BackColor);
            if (Width < 8 || Height < 8) return;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            var track = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            using (GraphicsPath tp = Ui.Round(track, track.Height / 2f))
            {
                using (var b = new SolidBrush(Ui.Card)) g.FillPath(b, tp);
                using (var p = new Pen(Ui.Border)) g.DrawPath(p, tp);
            }

            float half = Width / 2f;
            var seg = Loc.English ? new RectangleF(half, 2.5f, half - 2.5f, Height - 5f)
                                  : new RectangleF(2.5f, 2.5f, half - 2.5f, Height - 5f);
            using (GraphicsPath sp = Ui.Round(seg, seg.Height / 2f))
            using (var br = new System.Drawing.Drawing2D.LinearGradientBrush(seg, Ui.Accent, Ui.Violet, LinearGradientMode.Horizontal))
                g.FillPath(br, sp);

            TextFormatFlags f = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding;
            TextRenderer.DrawText(g, "ID", Ui.FontStatus, new Rectangle(0, 0, (int)half, Height), Loc.English ? Ui.Muted : Color.White, f);
            TextRenderer.DrawText(g, "EN", Ui.FontStatus, new Rectangle((int)half, 0, Width - (int)half, Height), Loc.English ? Color.White : Ui.Muted, f);
        }
    }

    internal sealed class ProgressStrip : Control
    {
        private float cur, target;
        private readonly Timer t = new Timer();

        public ProgressStrip()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Ui.Bg;
            t.Interval = 16;
            t.Tick += delegate
            {
                cur += (target - cur) * 0.18f;
                if (Math.Abs(target - cur) < 0.002f) { cur = target; t.Stop(); }
                Invalidate();
            };
        }

        public float Value
        {
            get { return target; }
            set
            {
                target = Math.Max(0f, Math.Min(1f, value));
                if (target == 0f) cur = 0f;
                t.Start();
                Invalidate();
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(BackColor);
            if (Width < 4 || Height < 2) return;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float r = Height / 2f;
            using (GraphicsPath track = Ui.Round(new RectangleF(0, 0, Width - 1, Height - 1), r))
            using (var br = new SolidBrush(Ui.Card)) g.FillPath(br, track);

            float w = (Width - 1) * cur;
            if (w >= Height)
            {
                var fr = new RectangleF(0, 0, w, Height - 1);
                using (GraphicsPath fill = Ui.Round(fr, r))
                using (var gb = new LinearGradientBrush(new RectangleF(0, 0, Math.Max(w, 2f), Height), Ui.Accent, Ui.Violet, LinearGradientMode.Horizontal))
                    g.FillPath(gb, fill);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) t.Dispose();
            base.Dispose(disposing);
        }
    }
}
