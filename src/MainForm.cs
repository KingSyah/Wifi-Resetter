using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace KingSyah.WifiReset
{
    internal sealed class MainForm : Form
    {
        // layout in 96-dpi pixels (scaled through Ui.S)
        private const int BaseW = 600;
        private const int BaseH = 468;
        private const int LogW = 300;

        private readonly List<ResetStep> steps = ResetEngine.CreateSteps();
        private readonly List<StepItem> items = new List<StepItem>();
        private readonly List<IssueEntry> issues = new List<IssueEntry>();
        private readonly ProgressStrip progress = new ProgressStrip();
        private readonly GradientButton btnMain = new GradientButton();
        private readonly GradientButton btnRestart = new GradientButton();
        private readonly GradientButton btnDetails = new GradientButton();
        private readonly LangToggle langToggle = new LangToggle();
        private readonly Label lblSummary = new Label();
        private readonly Label lblCopy = new Label();
        private readonly Label lblLogHdr = new Label();
        private readonly LinkLabel lnkLog = new LinkLabel();
        private readonly LinkLabel lnkCopy = new LinkLabel();
        private readonly RichTextBox txtLog = new RichTextBox();
        private readonly ToolTip tip = new ToolTip();
        private readonly List<KeyValuePair<string, Color>> logLines = new List<KeyValuePair<string, Color>>();
        private readonly int margin = Ui.S(20);

        private CancellationTokenSource cts;
        private bool running, hasRun, logOpen, cancelling;
        private string sumKey;
        private object[] sumArgs = new object[0];
        private Color sumColor = Ui.Muted;

        public MainForm()
        {
            AutoScaleMode = AutoScaleMode.None;
            Text = AppInfo.Name + " - KingSyah";
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Ui.Bg;
            ForeColor = Ui.Text;
            Font = new Font("Segoe UI", 9f);
            DoubleBuffered = true;
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
            ClientSize = new Size(Ui.S(BaseW), Ui.S(BaseH));
            tip.AutoPopDelay = 12000;
            tip.InitialDelay = 400;

            int w = Ui.S(BaseW) - 2 * margin;

            // header controls
            int chipX = Ui.S(BaseW) - margin - Ui.S(46);
            langToggle.Bounds = new Rectangle(chipX - Ui.S(8) - Ui.S(62), Ui.S(17), Ui.S(62), Ui.S(22));
            langToggle.Changed += delegate { ApplyLanguage(); };
            Controls.Add(langToggle);

            // steps
            int y = Ui.S(62);
            for (int i = 0; i < steps.Count; i++)
            {
                var item = new StepItem(i + 1, steps[i].Key, steps[i].IsPing);
                item.Bounds = new Rectangle(margin, y, w, Ui.S(36));
                item.Click += OnItemClick;
                y += Ui.S(40);
                items.Add(item);
                Controls.Add(item);
            }

            progress.Bounds = new Rectangle(margin, Ui.S(346), w, Ui.S(5));
            Controls.Add(progress);

            btnMain.Bounds = new Rectangle(margin, Ui.S(359), w, Ui.S(42));
            btnMain.Click += OnMainClick;
            Controls.Add(btnMain);

            lblSummary.SetBounds(margin, Ui.S(408), Ui.S(340), Ui.S(30));
            lblSummary.Font = new Font("Segoe UI", 8.75f);
            lblSummary.TextAlign = ContentAlignment.MiddleLeft;
            Controls.Add(lblSummary);

            btnDetails.Bounds = new Rectangle(margin + Ui.S(350), Ui.S(410), Ui.S(100), Ui.S(26));
            btnDetails.Font = new Font("Segoe UI Semibold", 8.75f);
            btnDetails.Radius = 8;
            btnDetails.SetColors(Color.FromArgb(217, 119, 6), Color.FromArgb(194, 65, 12));
            btnDetails.Visible = false;
            btnDetails.Click += delegate { ShowIssues(); };
            Controls.Add(btnDetails);

            btnRestart.Bounds = new Rectangle(margin + w - Ui.S(100), Ui.S(410), Ui.S(100), Ui.S(26));
            btnRestart.Font = new Font("Segoe UI Semibold", 8.75f);
            btnRestart.Radius = 8;
            btnRestart.SetColors(Color.FromArgb(44, 52, 74), Color.FromArgb(44, 52, 74));
            btnRestart.Visible = false;
            btnRestart.Click += OnRestartClick;
            Controls.Add(btnRestart);

            // footer
            lblCopy.AutoSize = true;
            lblCopy.ForeColor = Ui.Muted;
            lblCopy.Font = new Font("Segoe UI", 8.75f);
            lblCopy.Text = "\u00A9 " + DateTime.Now.Year + " KingSyah";
            Controls.Add(lblCopy);

            StyleLink(lnkLog);
            lnkLog.LinkClicked += delegate { ToggleLog(); };
            Controls.Add(lnkLog);

            // log panel (opens to the right, height never grows)
            lblLogHdr.AutoSize = true;
            lblLogHdr.ForeColor = Ui.Muted;
            lblLogHdr.Font = new Font("Segoe UI Semibold", 8.25f);
            lblLogHdr.Location = new Point(Ui.S(BaseW), Ui.S(40));
            lblLogHdr.Visible = false;
            Controls.Add(lblLogHdr);

            StyleLink(lnkCopy);
            lnkCopy.Visible = false;
            lnkCopy.LinkClicked += delegate
            {
                try
                {
                    var sb = new System.Text.StringBuilder();
                    foreach (var kv in logLines) sb.AppendLine(kv.Key);
                    if (sb.Length > 0) Clipboard.SetText(sb.ToString());
                }
                catch { }
            };
            Controls.Add(lnkCopy);

            txtLog.Bounds = new Rectangle(Ui.S(BaseW), Ui.S(62), Ui.S(LogW) - margin, Ui.S(BaseH - 62 - 30));
            txtLog.ReadOnly = true;
            txtLog.BorderStyle = BorderStyle.None;
            txtLog.BackColor = Ui.Card;
            txtLog.ForeColor = Ui.Muted;
            txtLog.Font = new Font("Consolas", 8.25f);
            txtLog.ScrollBars = RichTextBoxScrollBars.Vertical;
            txtLog.Visible = false;
            Controls.Add(txtLog);

            ApplyLanguage();
        }

        private void StyleLink(LinkLabel l)
        {
            l.AutoSize = true;
            l.Font = new Font("Segoe UI", 8.75f);
            l.LinkColor = Ui.Muted;
            l.ActiveLinkColor = Ui.Accent;
            l.VisitedLinkColor = Ui.Muted;
            l.LinkBehavior = LinkBehavior.HoverUnderline;
            l.BackColor = Ui.Bg;
            l.Cursor = Cursors.Hand;
        }

        // ---------- language ----------
        private void ApplyLanguage()
        {
            if (cancelling) btnMain.Text = Loc.T("btn.cancelling"); else SetMainMode(running);
            btnRestart.Text = Loc.T("btn.restart");
            btnDetails.Text = "\u26A0 " + Loc.F("btn.details", issues.Count);
            lnkLog.Text = (logOpen ? "\u25C2 " : "\u25B8 ") + Loc.T("lnk.log");
            lnkCopy.Text = Loc.T("lnk.copylog");
            lblLogHdr.Text = Loc.T("log.hdr");
            RefreshSummary();
            RefreshTips();
            PositionFooter();
            foreach (StepItem it in items) it.Invalidate();
            Invalidate();
        }

        private void RefreshTips()
        {
            foreach (StepItem it in items)
            {
                if (it.HasIssue)
                    tip.SetToolTip(it, Loc.IssueMsg(it.Result.Issue, it.Result.ExitCode) + "\n" + Loc.IssueTip(it.Result.Issue));
                else
                    tip.SetToolTip(it, "");
            }
        }

        private void SetSummary(string key, Color color, params object[] args)
        {
            sumKey = key; sumColor = color; sumArgs = args;
            RefreshSummary();
        }

        private void RefreshSummary()
        {
            lblSummary.ForeColor = sumColor;
            lblSummary.Text = sumKey == null ? "" : Loc.F(sumKey, sumArgs);
        }

        private void PositionFooter()
        {
            int fy = ClientSize.Height - Ui.S(22);
            lblCopy.Location = new Point(margin, fy);
            lnkLog.Location = new Point(Ui.S(BaseW) - margin - lnkLog.Width, fy);
            lnkCopy.Location = new Point(Ui.S(BaseW + LogW) - margin - lnkCopy.Width, Ui.S(38));
        }

        private void ToggleLog()
        {
            logOpen = !logOpen;
            txtLog.Visible = logOpen;
            lnkCopy.Visible = logOpen;
            lblLogHdr.Visible = logOpen;
            if (logOpen) RebuildLog();
            ClientSize = new Size(Ui.S(BaseW + (logOpen ? LogW : 0)), Ui.S(BaseH));
            try
            {
                Rectangle wa = Screen.FromControl(this).WorkingArea;
                if (Right > wa.Right) Left = Math.Max(wa.Left, wa.Right - Width);
            }
            catch { }
            ApplyLanguage();
        }

        // ---------- header ----------
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;

            int sz = Ui.S(36);
            var ir = new RectangleF(margin, Ui.S(10), sz, sz);
            using (GraphicsPath p = Ui.Round(ir, Ui.Sf(10)))
            using (var br = new LinearGradientBrush(ir, Ui.Accent, Ui.Violet, 45f))
                g.FillPath(br, p);

            float cx = ir.X + ir.Width / 2f, cy = ir.Y + ir.Height * 0.70f;
            using (var pen = new Pen(Color.White, Ui.Sf(2.4f)))
            {
                pen.StartCap = LineCap.Round; pen.EndCap = LineCap.Round;
                float[] radii = { 0.14f, 0.26f, 0.38f };
                foreach (float k in radii)
                {
                    float r = ir.Width * k;
                    g.DrawArc(pen, cx - r, cy - r, r * 2, r * 2, 225f, 90f);
                }
            }
            float dr = Ui.Sf(2.1f);
            g.FillEllipse(Brushes.White, cx - dr, cy - dr, dr * 2, dr * 2);

            int tx = margin + sz + Ui.S(12);
            using (var f = new Font("Segoe UI Semibold", 16f))
            {
                SizeF ts = g.MeasureString(AppInfo.Name, f);
                using (var br = new LinearGradientBrush(new RectangleF(tx, Ui.S(5), ts.Width, ts.Height), Ui.Accent, Ui.Violet, LinearGradientMode.Horizontal))
                    g.DrawString(AppInfo.Name, f, br, tx, Ui.S(5));
            }
            TextRenderer.DrawText(g, Loc.T("app.subtitle"), Ui.FontSmall,
                new Rectangle(tx, Ui.S(34), Ui.S(330), Ui.S(16)), Ui.Muted, TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);

            var chip = new RectangleF(Ui.S(BaseW) - margin - Ui.S(46), Ui.S(18), Ui.S(46), Ui.S(20));
            using (GraphicsPath cp = Ui.Round(chip, Ui.Sf(10)))
            {
                using (var b = new SolidBrush(Ui.Card)) g.FillPath(b, cp);
                using (var p = new Pen(Ui.Border)) g.DrawPath(p, cp);
            }
            TextRenderer.DrawText(g, "v" + AppInfo.Version, Ui.FontSmall, Rectangle.Round(chip), Ui.Muted,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            Ui.DarkTitle(Handle);
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            AppendLog(AppInfo.Name + " v" + AppInfo.Version + " - KingSyah", Ui.Accent);
            if (!ResetEngine.IsAdmin)
            {
                AppendLog(Loc.T("log.admin"), Ui.Amber);
                SetSummary("sum.notadmin", Ui.Amber);
            }
            else SetSummary("sum.ready", Ui.Muted);
            btnMain.Focus();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (running)
            {
                e.Cancel = true;
                MessageBox.Show(this, Loc.T("msg.busy"), AppInfo.Name, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            base.OnFormClosing(e);
        }

        // ---------- actions ----------
        private void OnItemClick(object sender, EventArgs e)
        {
            var it = sender as StepItem;
            if (it != null && it.HasIssue) ShowIssues();
        }

        private void ShowIssues()
        {
            if (issues.Count == 0) return;
            using (var dlg = new IssuesForm(issues, Icon)) dlg.ShowDialog(this);
        }

        private async void OnMainClick(object sender, EventArgs e)
        {
            if (running)
            {
                cancelling = true;
                if (cts != null) cts.Cancel();
                btnMain.Enabled = false;
                btnMain.Text = Loc.T("btn.cancelling");
                return;
            }
            await RunAll();
        }

        private async Task RunAll()
        {
            running = true;
            hasRun = true;
            cancelling = false;
            cts = new CancellationTokenSource();
            CancellationToken token = cts.Token;

            issues.Clear();
            foreach (StepItem it in items) it.SetState(StepState.Pending, null);
            RefreshTips();
            progress.Value = 0f;
            btnRestart.Visible = false;
            btnDetails.Visible = false;
            txtLog.Clear();
            logLines.Clear();
            SetMainMode(true);
            SetSummary("sum.running", Ui.Accent);

            bool pingOk = false, cancelled = false;
            int stoppedAt = 0;

            for (int i = 0; i < steps.Count; i++)
            {
                ResetStep step = steps[i];
                StepItem item = items[i];
                item.SetState(StepState.Running, null);
                AppendLog("==== " + (i + 1) + "/" + steps.Count + "  " + Loc.T("step." + step.Key + ".t").ToUpper() + " ====", Ui.Accent);
                AppendLog("> " + step.File + " " + step.Args, Ui.Muted);

                StepResult r;
                try
                {
                    r = await Task.Run(() => ResetEngine.Execute(step, delegate (string line) { AppendLog(line, Ui.Text); }, token));
                }
                catch (OperationCanceledException)
                {
                    cancelled = true;
                    stoppedAt = i + 1;
                    var cr = new StepResult();
                    cr.State = StepState.Warning;
                    cr.Issue = Issue.Cancelled;
                    item.SetState(StepState.Warning, cr);
                    AppendLog(Loc.T("log.cancelled"), Ui.Amber);
                    break;
                }

                item.SetState(r.State, r);
                Color lc = r.State == StepState.Success ? Ui.Green : (r.State == StepState.Warning ? Ui.Amber : Ui.Red);
                AppendLog("[" + Loc.StatusText(r.State, r, step.IsPing) + "]", lc);

                if (r.State == StepState.Warning || r.State == StepState.Failed)
                {
                    AppendLog("  " + Loc.IssueMsg(r.Issue, r.ExitCode), lc);
                    var en = new IssueEntry();
                    en.Key = step.Key; en.State = r.State; en.Issue = r.Issue; en.ExitCode = r.ExitCode; en.Raw = r.Raw;
                    issues.Add(en);
                }
                if (step.IsPing && r.State == StepState.Success) pingOk = true;
                progress.Value = (i + 1) / (float)steps.Count;
            }

            running = false;
            cancelling = false;
            cts.Dispose();
            cts = null;
            btnMain.Enabled = true;
            SetMainMode(false);
            RefreshTips();

            if (cancelled)
            {
                SetSummary("sum.cancelled", Ui.Amber, stoppedAt, steps.Count);
            }
            else
            {
                if (pingOk && issues.Count == 0) SetSummary("sum.ok", Ui.Green);
                else if (pingOk) SetSummary("sum.okwarn", Ui.Green, issues.Count);
                else SetSummary("sum.nopin", Ui.Red, issues.Count);
                btnRestart.Visible = true;
                System.Media.SystemSounds.Asterisk.Play();
            }
            btnDetails.Text = "\u26A0 " + Loc.F("btn.details", issues.Count);
            btnDetails.Visible = issues.Count > 0;
            AppendLog(Loc.T("log.done"), Ui.Accent);
        }

        private void OnRestartClick(object sender, EventArgs e)
        {
            DialogResult dr = MessageBox.Show(this, Loc.T("msg.restart"), AppInfo.Name, MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (dr != DialogResult.Yes) return;
            try
            {
                var psi = new ProcessStartInfo("shutdown.exe", "/r /t 10 /c \"WiFi Reset - KingSyah\"");
                psi.CreateNoWindow = true;
                psi.UseShellExecute = false;
                Process.Start(psi);
                SetSummary("sum.restarting", Ui.Amber);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, AppInfo.Name, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // ---------- helpers ----------
        private void SetMainMode(bool isRunning)
        {
            if (isRunning)
            {
                btnMain.Text = "\u2716  " + Loc.T("btn.cancel");
                btnMain.SetColors(Color.FromArgb(239, 68, 68), Color.FromArgb(249, 115, 22));
            }
            else
            {
                btnMain.Text = "\u26A1  " + Loc.T(hasRun ? "btn.again" : "btn.start");
                btnMain.SetColors(Ui.Accent, Ui.Violet);
            }
        }

        private void AppendLog(string text, Color color)
        {
            if (IsDisposed) return;
            if (InvokeRequired)
            {
                try { BeginInvoke(new Action<string, Color>(AppendLog), text, color); } catch { }
                return;
            }
            logLines.Add(new KeyValuePair<string, Color>(text, color));
            if (logOpen) WriteLog(text, color);
        }

        private void WriteLog(string text, Color color)
        {
            txtLog.SelectionStart = txtLog.TextLength;
            txtLog.SelectionLength = 0;
            txtLog.SelectionColor = color;
            txtLog.AppendText(text + "\n");
            txtLog.SelectionColor = txtLog.ForeColor;
            txtLog.ScrollToCaret();
        }

        private void RebuildLog()
        {
            txtLog.Clear();
            foreach (var kv in logLines) WriteLog(kv.Key, kv.Value);
        }
    }
}
