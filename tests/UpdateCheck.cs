// The updater against a release served on this PC: nothing is asked of GitHub and no real exe is touched.
//   csc /define:MOVETEST /main:CursorSelector.UpdateCheck /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll
//       /r:System.Web.Extensions.dll /r:Microsoft.VisualBasic.dll /out:%TEMP%\UpdateCheck.exe src\CursorSelector.cs tests\UpdateCheck.cs
using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Threading;

namespace CursorSelector
{
    internal static class UpdateCheck
    {
        private static int _failed;

        private static void Check(bool ok, string what)
        {
            Console.WriteLine((ok ? "ok   " : "FAIL ") + what);
            if (!ok) _failed++;
        }

        private static int Main()
        {
            string dir = Path.Combine(Path.GetTempPath(), "cs-update-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            string app = Path.Combine(dir, "CursorSelector.exe");
            byte[] newer = Encoding.UTF8.GetBytes("the new Cursor Selector"), served = null;
            string sha;
            using (var h = SHA256.Create()) sha = BitConverter.ToString(h.ComputeHash(newer)).Replace("-", "").ToLowerInvariant();
            int downloads = 0;
            var probe = new System.Net.Sockets.TcpListener(IPAddress.Loopback, 0);
            probe.Start(); int port = ((IPEndPoint)probe.LocalEndpoint).Port; probe.Stop();
            string url = "http://localhost:" + port + "/";
            var web = new HttpListener();
            web.Prefixes.Add(url);
            web.Start();
            new Thread(() =>
            {
                while (true)
                {
                    HttpListenerContext c;
                    try { c = web.GetContext(); } catch (Exception) { return; }
                    byte[] body = new byte[0];
                    if (c.Request.Url.AbsolutePath == "/latest")
                        body = Encoding.UTF8.GetBytes("{\"tag_name\":\"v9.9.9\",\"body\":\"## Notes\\n- **Faster** lists, see [here](https://x).\",\"assets\":[{\"name\":\"CursorSelector.exe\",\"size\":" + newer.Length
                            + ",\"digest\":\"sha256:" + sha + "\",\"browser_download_url\":\"" + url + "exe\"}]}");
                    else { downloads++; if (served == null) c.Response.StatusCode = 500; else body = served; }
                    c.Response.ContentLength64 = body.Length;
                    c.Response.OutputStream.Write(body, 0, body.Length);
                    c.Response.Close();
                }
            }) { IsBackground = true }.Start();

            string started = null;
            Updater.Feed = url + "latest";
            Updater.Exe = app;
            Updater.Start = e => started = e;
            // each "start of the app" forgets what this run remembered
            Action newStart = () => typeof(Updater).GetField("_waiting", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).SetValue(null, null);
            Action old = () => { File.WriteAllText(app, "the old one"); File.Delete(app + ".old"); newStart(); };
            Func<bool> isNew = () => File.ReadAllBytes(app).SequenceEqual(newer);
            Func<Version> run = () => { bool failed; return Updater.UpdateInPlace(out failed); };
            var nine = new Version(9, 9, 9);

            old();
            Check(run() == null && !isNew() && !File.Exists(app + ".part"), "a failed download says nothing and leaves the exe");
            served = newer;
            Check(run() == nine && downloads == 2 && isNew(), "tried again: downloaded without a question and swapped in");
            Check(Updater.Notes == "Faster lists, see here.", "the notice's line comes from the release notes: " + Updater.Notes);
            Check(run() == nine && downloads == 2, "next check: still offered, not downloaded again");
            newStart();
            Check(run() == nine && downloads == 2, "after a restart the file in place is reused");
            Check(Updater.Restart() && started == app, "Install starts the verified exe");
            old(); run();
            started = null; File.WriteAllText(app, "somebody else's bytes!!");
            Check(!Updater.Restart() && started == null && File.ReadAllText(app) == "the old one", "changed after the download: not run, the old exe is back");
            Check(run() == nine && downloads == 4 && isNew(), "and it is downloaded again");
            old(); served = Encoding.UTF8.GetBytes("the new Cursor SelectoR");
            Check(run() == null && !isNew() && !File.Exists(app + ".part") && !Updater.Restart() && started == null, "wrong checksum: deleted, nothing to offer, nothing run");

            // the bar: whole, one line after Later, whole again for a newer version; nothing floats (no window is shown)
            var bar = new UpdateBar(delegate { });
            bar.Offer(nine, "Notes.");
            Check(bar.Version == nine && !bar.Folded && bar.Height > 80, "a downloaded version shows as the bar");
            bar.Later();
            bar.Offer(nine, "Notes.");
            Check(bar.Folded && bar.Height == 30, "Later folds it, and the small entry stays");
            bar.Offer(new Version(9, 9, 10), "Notes.");
            Check(!bar.Folded && bar.Height > 80, "a newer version comes back whole");
            int pressed = 0;
            var button = new FlatButton("Install and restart", true);
            button.Click += delegate { pressed++; };
            button.AccessibilityObject.DoDefaultAction();
            Check(pressed == 1, "a screen reader can press the bar's button");

            web.Stop();
            Directory.Delete(dir, true);
            Console.WriteLine(_failed == 0 ? "all passed" : _failed + " failed");
            return _failed == 0 ? 0 : 1;
        }
    }
}
