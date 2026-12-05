using System;
using System.Collections.Generic;
using System.Globalization;

namespace KingSyah.WifiReset
{
    internal static class Loc
    {
        public static bool English = DetectEnglish();

        private static readonly Dictionary<string, string[]> D = Build();

        private static bool DetectEnglish()
        {
            try { return !string.Equals(CultureInfo.CurrentUICulture.TwoLetterISOLanguageName, "id", StringComparison.OrdinalIgnoreCase); }
            catch { return false; }
        }

        public static string T(string key)
        {
            string[] v;
            if (!D.TryGetValue(key, out v)) return key;
            return English ? v[1] : v[0];
        }

        public static string F(string key, params object[] args)
        {
            try { return string.Format(CultureInfo.CurrentCulture, T(key), args); }
            catch { return T(key); }
        }

        public static string Time(StepResult r)
        {
            double sec = (r == null) ? 0 : r.Seconds;
            return sec.ToString("0.0", CultureInfo.InvariantCulture) + " " + T("unit.s");
        }

        public static string StatusText(StepState s, StepResult r, bool isPing)
        {
            switch (s)
            {
                case StepState.Running: return T("st.running");
                case StepState.Success: return F(isPing ? "st.connected" : "st.done", Time(r));
                case StepState.Warning: return (r != null && r.Issue == Issue.Cancelled) ? T("st.cancel") : T("st.warn");
                case StepState.Failed: return T("st.fail");
                default: return T("st.pending");
            }
        }

        public static string IssueMsg(Issue i, int code) { return F("issue." + i + ".msg", code); }
        public static string IssueTip(Issue i) { return T("issue." + i + ".tip"); }

        private static Dictionary<string, string[]> Build()
        {
            var d = new Dictionary<string, string[]>();
            Action<string, string, string> a = delegate (string k, string id, string en) { d[k] = new string[] { id, en }; };

            a("app.subtitle", "Perbaiki koneksi jaringan hanya dengan sekali klik", "Fix your network connection with a single click");

            a("step.winsock.t", "Reset Winsock", "Reset Winsock");
            a("step.winsock.d", "Kembalikan katalog Winsock ke bawaan", "Restore the Winsock catalog to defaults");
            a("step.iprst.t", "Reset TCP/IP", "Reset TCP/IP");
            a("step.iprst.d", "Tulis ulang konfigurasi stack TCP/IP", "Rewrite the TCP/IP stack configuration");
            a("step.dns.t", "Bersihkan Cache DNS", "Flush DNS Cache");
            a("step.dns.d", "Hapus cache DNS resolver", "Clear the DNS resolver cache");
            a("step.arp.t", "Bersihkan Cache ARP", "Clear ARP Cache");
            a("step.arp.d", "Hapus tabel ARP yang usang", "Clear stale ARP entries");
            a("step.release.t", "Lepas Alamat IP", "Release IP Address");
            a("step.release.d", "Lepas alamat IP dari semua adapter", "Release the IP address on all adapters");
            a("step.renew.t", "Perbarui Alamat IP", "Renew IP Address");
            a("step.renew.d", "Minta IP baru dari router (DHCP)", "Request a new IP from the router (DHCP)");
            a("step.ping.t", "Tes Koneksi", "Connection Test");
            a("step.ping.d", "Ping 8.8.8.8 untuk memastikan internet pulih", "Ping 8.8.8.8 to confirm internet is back");

            a("st.pending", "Menunggu", "Waiting");
            a("st.running", "Berjalan...", "Running...");
            a("st.done", "Selesai \u00B7 {0}", "Done \u00B7 {0}");
            a("st.connected", "Terhubung \u00B7 {0}", "Connected \u00B7 {0}");
            a("st.warn", "Peringatan", "Warning");
            a("st.fail", "Gagal", "Failed");
            a("st.cancel", "Dibatalkan", "Cancelled");
            a("unit.s", "dtk", "s");

            a("btn.start", "RESET SEKARANG", "RESET NOW");
            a("btn.again", "JALANKAN LAGI", "RUN AGAIN");
            a("btn.cancel", "BATALKAN", "CANCEL");
            a("btn.cancelling", "Membatalkan...", "Cancelling...");
            a("btn.restart", "Restart PC", "Restart PC");
            a("btn.details", "Detail ({0})", "Details ({0})");

            a("lnk.log", "Log", "Log");
            a("lnk.copylog", "Salin log", "Copy log");
            a("log.hdr", "LOG", "LOG");

            a("sum.ready", "Siap. Satu klik, semua proses jalan berurutan.", "Ready. One click runs every step in order.");
            a("sum.running", "Sedang memproses. Koneksi akan terputus sebentar.", "Working. Your connection will drop briefly.");
            a("sum.notadmin", "Jalankan sebagai Administrator (klik kanan > Run as administrator).", "Run as Administrator (right-click > Run as administrator).");
            a("sum.cancelled", "Dibatalkan di langkah {0} dari {1}.", "Cancelled at step {0} of {1}.");
            a("sum.ok", "\u2714 Selesai, internet terhubung. Restart PC disarankan.", "\u2714 Done, internet is connected. Restarting your PC is recommended.");
            a("sum.okwarn", "\u2714 Internet terhubung, {0} peringatan. Restart PC disarankan.", "\u2714 Connected, {0} warning(s). Restarting your PC is recommended.");
            a("sum.nopin", "\u2716 Internet belum terhubung ({0} masalah). Lihat Detail, lalu restart PC.", "\u2716 Still no internet ({0} issue(s)). See Details, then restart your PC.");
            a("sum.restarting", "Restart dalam 10 detik. Batalkan lewat: shutdown /a", "Restarting in 10 seconds. Cancel with: shutdown /a");

            a("log.admin", "[PERINGATAN] Tidak berjalan sebagai Administrator. Reset Winsock/TCP-IP akan gagal.", "[WARNING] Not running as Administrator. Winsock/TCP-IP reset will fail.");
            a("log.cancelled", "[DIBATALKAN oleh pengguna]", "[CANCELLED by user]");
            a("log.done", "==== SELESAI ====", "==== FINISHED ====");

            a("msg.busy", "Proses sedang berjalan. Klik BATALKAN dulu sebelum menutup aplikasi.", "A reset is in progress. Click CANCEL before closing the app.");
            a("msg.restart", "Komputer akan restart dalam 10 detik.\nSimpan pekerjaan Anda terlebih dahulu.\n\nLanjutkan?", "Your computer will restart in 10 seconds.\nSave your work first.\n\nContinue?");

            a("dlg.title", "Detail peringatan", "Warning details");
            a("dlg.tip", "Saran: ", "Tip: ");
            a("dlg.output", "Output perintah:", "Command output:");
            a("dlg.copy", "Salin", "Copy");
            a("dlg.close", "Tutup", "Close");

            a("issue.AccessDenied.msg", "Akses ditolak. Aplikasi tidak berjalan sebagai Administrator.", "Access denied. The app is not running as Administrator.");
            a("issue.AccessDenied.tip", "Tutup, lalu buka lagi lewat klik kanan > Run as administrator.", "Close it, then reopen via right-click > Run as administrator.");
            a("issue.ProtectedKeys.msg", "Sebagian pengaturan TCP/IP dilindungi Windows (akses ditolak).", "Some TCP/IP settings are protected by Windows (access denied).");
            a("issue.ProtectedKeys.tip", "Umumnya aman diabaikan. Restart PC agar reset lainnya aktif penuh.", "Usually safe to ignore. Restart your PC so the rest of the reset takes effect.");
            a("issue.MediaDisconnected.msg", "Adapter jaringan tidak terhubung (kabel/WiFi putus).", "A network adapter is disconnected (cable unplugged or WiFi off).");
            a("issue.MediaDisconnected.tip", "Colok kabel LAN atau sambungkan ke WiFi, lalu jalankan lagi.", "Plug in the LAN cable or connect to WiFi, then run again.");
            a("issue.DhcpNoResponse.msg", "Server DHCP (router) tidak merespons, IP baru gagal didapat.", "The DHCP server (router) did not respond, so no new IP was obtained.");
            a("issue.DhcpNoResponse.tip", "Cek router dan kabel, nyalakan ulang router, lalu coba lagi.", "Check the router and cable, power-cycle the router, then try again.");
            a("issue.NoAdapter.msg", "Tidak ada adapter jaringan yang aktif.", "No active network adapter found.");
            a("issue.NoAdapter.tip", "Aktifkan adapter WiFi/Ethernet di Settings > Network, lalu coba lagi.", "Enable your WiFi/Ethernet adapter in Settings > Network, then try again.");
            a("issue.GeneralFailure.msg", "Kegagalan umum: adapter/driver jaringan belum siap.", "General failure: the network adapter/driver is not ready.");
            a("issue.GeneralFailure.tip", "Restart PC. Jika masih terjadi, periksa driver adapter di Device Manager.", "Restart your PC. If it persists, check the adapter driver in Device Manager.");
            a("issue.HostUnreachable.msg", "Tujuan tidak dapat dicapai. Router/gateway tidak meneruskan koneksi.", "Destination unreachable. The router/gateway is not forwarding traffic.");
            a("issue.HostUnreachable.tip", "Pastikan terhubung ke router yang benar dan router punya internet.", "Make sure you are on the right router and that it has internet.");
            a("issue.TimedOut.msg", "Tidak ada balasan dari internet (waktu habis).", "No reply from the internet (timed out).");
            a("issue.TimedOut.tip", "Cek kabel, router, atau koneksi dari penyedia internet (ISP).", "Check the cable, router, or your ISP connection.");
            a("issue.StartFailed.msg", "Perintah Windows tidak bisa dijalankan.", "The Windows command could not be started.");
            a("issue.StartFailed.tip", "Pastikan antivirus tidak memblokir netsh/ipconfig/ping.", "Make sure antivirus is not blocking netsh/ipconfig/ping.");
            a("issue.Unknown.msg", "Perintah selesai dengan kode {0}.", "The command finished with exit code {0}.");
            a("issue.Unknown.tip", "Lihat output di bawah atau panel log untuk detail.", "See the output below or the log panel for details.");
            a("issue.Cancelled.msg", "Dibatalkan oleh pengguna.", "Cancelled by user.");
            a("issue.Cancelled.tip", "", "");
            a("issue.None.msg", "", "");
            a("issue.None.tip", "", "");
            return d;
        }
    }
}
