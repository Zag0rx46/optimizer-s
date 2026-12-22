// Disposable guest only. Owns no documents and exits by itself even when a test fails.
if (args.Length != 2 || !Guid.TryParseExact(args[0], "N", out _) ||
    Environment.GetEnvironmentVariable("OPTIMIZERS_TEST_VM") != "offline-disposable") return;
using var window = new Form { Text = args[0], ShowInTaskbar = true, Width = 240, Height = 100 };
string mode = args[1];
using var show = mode == "second" ? EventWaitHandle.OpenExisting("OSShow-" + args[0]) : null;
using var shown = mode == "second" ? EventWaitHandle.OpenExisting("OSShown-" + args[0]) : null;
using var second = mode == "second" ? new Form { Text = "Second test window" } : null;
using var poll = new System.Windows.Forms.Timer { Interval = 60 };
poll.Tick += (_, _) =>
{
    if (show?.WaitOne(0) != true) return;
    poll.Stop();
    second!.Show();
    shown!.Set();
};
if (second != null) poll.Start();
bool expired = false;
window.FormClosing += (_, e) =>
{
    if (expired || mode == "accept") return;
    if (mode == "second") Environment.ExitCode = 1;
    e.Cancel = true;
    if (mode == "tray") window.Hide();
};
using var timer = new System.Windows.Forms.Timer { Interval = mode == "second" ? 8000 : 15000 };
timer.Tick += (_, _) => { expired = true; window.Close(); };
timer.Start();
Application.Run(window);
