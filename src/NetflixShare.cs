using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Windows.Forms;

[assembly: AssemblyTitle("Netflix Share")]
[assembly: AssemblyDescription("Netflix in a screenshare-friendly window")]

static class NetflixShare {
    [STAThread]
    static void Main() {
        ModernForm.SetProcessDPIAware();
        Application.EnableVisualStyles();
        Application.Run(new LauncherForm());
    }

    public static bool Launch() {
        string pf = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
        string pf86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
        string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        string[] paths = {
            pf + @"\Google\Chrome\Application\chrome.exe",
            pf86 + @"\Google\Chrome\Application\chrome.exe",
            local + @"\Google\Chrome\Application\chrome.exe",
            pf86 + @"\Microsoft\Edge\Application\msedge.exe",
            pf + @"\Microsoft\Edge\Application\msedge.exe"
        };
        string b = null;
        foreach (var p in paths) if (File.Exists(p)) { b = p; break; }
        if (b == null) { MessageBox.Show("Chrome or Edge not found. Please install Google Chrome.", AppInfo.Name); return false; }

        string args = "--user-data-dir=\"" + local + "\\NetflixShare\"" +
            " --disable-gpu --disable-gpu-compositing --disable-accelerated-video-decode" +
            " --app=https://www.netflix.com/browse --start-maximized" +
            " --no-first-run --no-default-browser-check --disable-background-timer-throttling";
        Process.Start(new ProcessStartInfo(b, args) { UseShellExecute = false });
        return true;
    }
}

// The app's main window: shows version info and opens Netflix.
class LauncherForm : ModernForm {
    public LauncherForm() : base(AppInfo.Name, 460, 374) {
        Controls.Add(new LogoBox(64) { Location = new Point(32, 52) });
        Controls.Add(Lbl(AppInfo.Name, 18, Theme.Text, 110, 52, FontStyle.Bold));
        Controls.Add(Lbl("Netflix in a screenshare-friendly window", 9.5f, Theme.Muted, 113, 90));

        int y = 140;
        foreach (var row in new[] { new[] { "Version", AppInfo.Version }, new[] { "Released", AppInfo.Released } }) {
            Controls.Add(Lbl(row[0], 9.5f, Theme.Muted, 32, y));
            Controls.Add(Lbl(row[1], 9.5f, Theme.Text, 124, y));
            y += 26;
        }
        Controls.Add(Lbl("GitHub", 9.5f, Theme.Muted, 32, y));
        var link = Link(AppInfo.GitHubShort, AppInfo.GitHub, 122, y);
        link.Font = Theme.F(9.5f); link.LinkColor = Theme.Text;
        Controls.Add(link);

        Controls.Add(new InfoBox(
            "Heads up: video is limited to about 720p. HD and 4K need hardware DRM, which is what causes the black screen.") {
            Location = new Point(32, 226), Size = new Size(396, 58)
        });

        var open = new FlatButton("Open Netflix", true) { Location = new Point(32, 302), Size = new Size(396, 44) };
        open.Font = Theme.F(11, FontStyle.Bold);
        open.Click += (s, e) => OpenNetflix();
        Controls.Add(open);
    }

    void OpenNetflix() { if (NetflixShare.Launch()) Close(); }

    protected override bool ProcessCmdKey(ref Message msg, Keys key) {
        if (key == Keys.Enter) { OpenNetflix(); return true; }
        if (key == Keys.Escape) { Close(); return true; }
        return base.ProcessCmdKey(ref msg, key);
    }
}
