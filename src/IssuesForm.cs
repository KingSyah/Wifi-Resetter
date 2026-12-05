using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace KingSyah.WifiReset
{
    internal sealed class IssueEntry
    {
        public string Key;
        public StepState State;
        public Issue Issue;
        public int ExitCode;
        public string Raw;
    }

    internal sealed class IssuesForm : Form
    {
        private readonly RichTextBox rtb = new RichTextBox();

        public IssuesForm(List<IssueEntry> entries, Icon icon)
        {
            AutoScaleMode = AutoScaleMode.None;
            Text = Loc.T("dlg.title");
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            BackColor = Ui.Bg;
            ForeColor = Ui.Text;
            Font = new Font("Segoe UI", 9f);
            if (icon != null) Icon = icon;
            ClientSize = new Size(Ui.S(540), Ui.S(370));

            var panel = new Panel();
            panel.Bounds = new Rectangle(Ui.S(20), Ui.S(16), Ui.S(500), Ui.S(290));
            panel.BackColor = Ui.Card;
            panel.Padding = new Padding(Ui.S(12));
            Controls.Add(panel);

            rtb.Dock = DockStyle.Fill;
            rtb.ReadOnly = true;
            rtb.BorderStyle = BorderStyle.None;
            rtb.BackColor = Ui.Card;
            rtb.ForeColor = Ui.Text;
            rtb.ScrollBars = RichTextBoxScrollBars.Vertical;
            panel.Controls.Add(rtb);

            var btnCopy = new GradientButton();
            btnCopy.Bounds = new Rectangle(Ui.S(20), Ui.S(320), Ui.S(110), Ui.S(34));
            btnCopy.Radius = 8;
            btnCopy.Font = new Font("Segoe UI Semibold", 9.5f);
            btnCopy.Text = Loc.T("dlg.copy");
            btnCopy.SetColors(Color.FromArgb(44, 52, 74), Color.FromArgb(44, 52, 74));
            btnCopy.Click += delegate { try { Clipboard.SetText(rtb.Text); } catch { } };
            Controls.Add(btnCopy);

            var btnClose = new GradientButton();
            btnClose.Bounds = new Rectangle(Ui.S(410), Ui.S(320), Ui.S(110), Ui.S(34));
            btnClose.Radius = 8;
            btnClose.Font = new Font("Segoe UI Semibold", 9.5f);
            btnClose.Text = Loc.T("dlg.close");
            btnClose.Click += delegate { Close(); };
            Controls.Add(btnClose);

            Fill(entries);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            Ui.DarkTitle(Handle);
        }

        private void Add(string text, Color color, FontStyle style, string family, float size)
        {
            rtb.SelectionStart = rtb.TextLength;
            rtb.SelectionLength = 0;
            rtb.SelectionColor = color;
            rtb.SelectionFont = new Font(family, size, style);
            rtb.AppendText(text);
        }

        private void Fill(List<IssueEntry> entries)
        {
            foreach (IssueEntry en in entries)
            {
                Color c = en.State == StepState.Failed ? Ui.Red : Ui.Amber;
                string status = Loc.T(en.State == StepState.Failed ? "st.fail" : "st.warn");
                Add("\u26A0 " + Loc.T("step." + en.Key + ".t") + "  \u2014  " + status + "\n", c, FontStyle.Bold, "Segoe UI", 10f);
                Add(Loc.IssueMsg(en.Issue, en.ExitCode) + "\n", Ui.Text, FontStyle.Regular, "Segoe UI", 9f);
                string tip = Loc.IssueTip(en.Issue);
                if (tip.Length > 0)
                    Add(Loc.T("dlg.tip") + tip + "\n", Ui.Accent, FontStyle.Regular, "Segoe UI", 9f);
                if (!string.IsNullOrEmpty(en.Raw))
                {
                    Add(Loc.T("dlg.output") + "\n", Ui.Muted, FontStyle.Regular, "Segoe UI", 8.25f);
                    Add(en.Raw + "\n", Ui.Muted, FontStyle.Regular, "Consolas", 8.5f);
                }
                Add("\n", Ui.Text, FontStyle.Regular, "Segoe UI", 6f);
            }
            rtb.SelectionStart = 0;
            rtb.ScrollToCaret();
        }
    }
}
