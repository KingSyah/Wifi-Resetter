using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;

namespace KingSyah.WifiReset
{
    internal enum StepState { Pending, Running, Success, Warning, Failed }

    internal enum Issue
    {
        None, AccessDenied, ProtectedKeys, MediaDisconnected, DhcpNoResponse, NoAdapter,
        GeneralFailure, HostUnreachable, TimedOut, StartFailed, Unknown, Cancelled
    }

    internal sealed class ResetStep
    {
        public string Key;
        public string File;
        public string Args;
        public bool Critical;
        public bool IsPing;
        public int PreDelayMs;
    }

    internal sealed class StepResult
    {
        public StepState State;
        public double Seconds;
        public int ExitCode;
        public Issue Issue;
        public string Raw = "";
    }

    internal static class ResetEngine
    {
        public static readonly bool IsAdmin = CheckAdmin();
        private static readonly Encoding Oem = GetOem();

        private static Encoding GetOem()
        {
            try { return Encoding.GetEncoding(CultureInfo.CurrentCulture.TextInfo.OEMCodePage); }
            catch { return Encoding.Default; }
        }

        private static bool CheckAdmin()
        {
            try
            {
                using (var id = System.Security.Principal.WindowsIdentity.GetCurrent())
                {
                    return new System.Security.Principal.WindowsPrincipal(id)
                        .IsInRole(System.Security.Principal.WindowsBuiltInRole.Administrator);
                }
            }
            catch { return false; }
        }

        public static List<ResetStep> CreateSteps()
        {
            var list = new List<ResetStep>();
            list.Add(new ResetStep { Key = "winsock", File = "netsh.exe", Args = "winsock reset", Critical = true });
            list.Add(new ResetStep { Key = "iprst", File = "netsh.exe", Args = "int ip reset" });
            list.Add(new ResetStep { Key = "dns", File = "ipconfig.exe", Args = "/flushdns" });
            list.Add(new ResetStep { Key = "arp", File = "netsh.exe", Args = "interface ip delete arpcache" });
            list.Add(new ResetStep { Key = "release", File = "ipconfig.exe", Args = "/release" });
            list.Add(new ResetStep { Key = "renew", File = "ipconfig.exe", Args = "/renew" });
            list.Add(new ResetStep { Key = "ping", File = "ping.exe", Args = "-n 4 8.8.8.8", IsPing = true, PreDelayMs = 2000 });
            return list;
        }

        public static StepResult Execute(ResetStep step, Action<string> log, CancellationToken ct)
        {
            if (step.PreDelayMs > 0)
            {
                if (ct.WaitHandle.WaitOne(step.PreDelayMs)) ct.ThrowIfCancellationRequested();
            }

            string exe = Path.Combine(Environment.SystemDirectory, step.File);
            var sw = Stopwatch.StartNew();
            var res = new StepResult();
            string output = "";
            int code;
            try
            {
                code = Run(exe, step.Args, log, out output, ct);
            }
            catch (OperationCanceledException) { throw; }
            catch (Exception ex)
            {
                log("[ERROR] " + ex.Message);
                res.State = StepState.Failed;
                res.Issue = Issue.StartFailed;
                res.Raw = ex.Message;
                res.Seconds = sw.Elapsed.TotalSeconds;
                return res;
            }
            sw.Stop();
            res.Seconds = sw.Elapsed.TotalSeconds;
            res.ExitCode = code;

            bool ok;
            if (step.IsPing) ok = output.IndexOf("TTL=", StringComparison.OrdinalIgnoreCase) >= 0;
            else ok = (code == 0);

            if (ok) { res.State = StepState.Success; return res; }

            res.Issue = Analyze(step, output);
            res.State = (step.IsPing || step.Critical) ? StepState.Failed : StepState.Warning;
            res.Raw = Excerpt(output, step.IsPing);
            return res;
        }

        private static bool Has(string text, params string[] needles)
        {
            foreach (string n in needles) if (text.IndexOf(n, StringComparison.Ordinal) >= 0) return true;
            return false;
        }

        // Works with English and Indonesian Windows output.
        private static Issue Analyze(ResetStep step, string output)
        {
            string o = (output ?? "").ToLowerInvariant();
            if (Has(o, "access is denied", "akses ditolak", "requires elevation", "memerlukan elevasi", "run as administrator", "jalankan sebagai administrator"))
                return (step.Key == "iprst" && IsAdmin) ? Issue.ProtectedKeys : Issue.AccessDenied;
            if (Has(o, "media disconnected", "medianya terputus", "media terputus")) return Issue.MediaDisconnected;
            if (Has(o, "dhcp server", "server dhcp")) return Issue.DhcpNoResponse;
            if (Has(o, "no adapter", "tidak ada adapter", "tidak ada adaptor")) return Issue.NoAdapter;
            if (Has(o, "general failure", "kegagalan umum")) return Issue.GeneralFailure;
            if (Has(o, "unreachable", "tidak dapat dicapai", "tidak bisa dicapai")) return Issue.HostUnreachable;
            if (Has(o, "timed out", "waktu permintaan habis")) return Issue.TimedOut;
            if (step.IsPing) return Issue.TimedOut;
            return Issue.Unknown;
        }

        private static string Excerpt(string output, bool fromEnd)
        {
            var lines = new List<string>();
            foreach (string l in (output ?? "").Split(new char[] { '\n' }))
            {
                string t = l.Trim();
                if (t.Length == 0) continue;
                lines.Add(t.Length > 150 ? t.Substring(0, 150) + "..." : t);
            }
            const int max = 5;
            if (lines.Count > max) lines = fromEnd ? lines.GetRange(lines.Count - max, max) : lines.GetRange(0, max);
            return string.Join("\n", lines.ToArray());
        }

        private static int Run(string file, string args, Action<string> onLine, out string all, CancellationToken ct)
        {
            var psi = new ProcessStartInfo(file, args);
            psi.UseShellExecute = false;
            psi.CreateNoWindow = true;
            psi.RedirectStandardOutput = true;
            psi.RedirectStandardError = true;
            psi.StandardOutputEncoding = Oem;
            psi.StandardErrorEncoding = Oem;
            psi.WorkingDirectory = Environment.SystemDirectory;

            var sb = new StringBuilder();
            using (var p = new Process())
            {
                p.StartInfo = psi;
                DataReceivedEventHandler handler = delegate (object s, DataReceivedEventArgs e)
                {
                    if (e.Data == null) return;
                    lock (sb) { sb.AppendLine(e.Data); }
                    if (e.Data.Trim().Length > 0) onLine(e.Data);
                };
                p.OutputDataReceived += handler;
                p.ErrorDataReceived += handler;
                p.Start();
                p.BeginOutputReadLine();
                p.BeginErrorReadLine();

                while (!p.WaitForExit(150))
                {
                    if (ct.IsCancellationRequested)
                    {
                        try { p.Kill(); } catch { }
                        ct.ThrowIfCancellationRequested();
                    }
                }
                p.WaitForExit();
                lock (sb) { all = sb.ToString(); }
                return p.ExitCode;
            }
        }
    }
}
