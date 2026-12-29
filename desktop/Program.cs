using System;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

[assembly: AssemblyTitle("Last Exit")]
[assembly: AssemblyProduct("Last Exit")]
[assembly: AssemblyVersion("1.0.0.0")]

internal static class Program
{
    internal static string ContentDirectory;
    internal static readonly string DataDirectory = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Last Exit");

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool SetDllDirectory(string path);

    [STAThread]
    private static void Main()
    {
        bool ownsMutex;
        string sessionName = "Local\\LastExit-" +
            System.Security.Principal.WindowsIdentity.GetCurrent().User.Value;
        using (var instance = new Mutex(true, sessionName, out ownsMutex))
        {
            if (!ownsMutex)
            {
                MessageBox.Show("Last Exit is already running. Switch to its game window.",
                    "Last Exit", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            try
            {
                ContentDirectory = ExtractContent();
                AppDomain.CurrentDomain.AssemblyResolve += ResolveAssembly;
                if (!SetDllDirectory(ContentDirectory))
                    throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
                RunGame();
            }
            catch (Exception error)
            {
                MessageBox.Show("Last Exit could not start.\n\n" + error.Message,
                    "Last Exit", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }

    private static string ExtractContent()
    {
        var assembly = Assembly.GetExecutingAssembly();
        string fingerprint;
        using (var stream = assembly.GetManifestResourceStream("LastExit.Payload"))
        using (var hash = SHA256.Create())
            fingerprint = BitConverter.ToString(hash.ComputeHash(stream)).Replace("-", "").Substring(0, 20);

        string destination = Path.Combine(DataDirectory, "Builds", fingerprint);
        if (File.Exists(Path.Combine(destination, ".complete")))
            return destination;

        Directory.CreateDirectory(Path.GetDirectoryName(destination));
        string staging = destination + "-" + Guid.NewGuid().ToString("N");
        Directory.CreateDirectory(staging);
        try
        {
            using (var stream = assembly.GetManifestResourceStream("LastExit.Payload"))
            using (var archive = new ZipArchive(stream, ZipArchiveMode.Read))
                archive.ExtractToDirectory(staging);
            File.WriteAllText(Path.Combine(staging, ".complete"), fingerprint);
            Directory.Move(staging, destination);
        }
        finally
        {
            if (Directory.Exists(staging))
                Directory.Delete(staging, true);
        }
        return destination;
    }

    private static Assembly ResolveAssembly(object sender, ResolveEventArgs args)
    {
        string name = new AssemblyName(args.Name).Name;
        if (name != "Microsoft.Web.WebView2.Core" && name != "Microsoft.Web.WebView2.WinForms")
            return null;
        return Assembly.LoadFrom(Path.Combine(ContentDirectory, name + ".dll"));
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void RunGame()
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new GameWindow());
    }
}

internal sealed class GameWindow : Form
{
    private readonly WebView2 browser = new WebView2();
    private readonly Label loading = new Label();
    private const string Origin = "https://last-exit.example/";

    internal GameWindow()
    {
        Text = "Last Exit";
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        ClientSize = new Size(1366, 900);
        MinimumSize = new Size(800, 600);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Color.FromArgb(24, 25, 22);
        browser.Dock = DockStyle.Fill;
        browser.DefaultBackgroundColor = BackColor;
        loading.Text = "Loading Last Exit…";
        loading.ForeColor = Color.FromArgb(237, 232, 216);
        loading.Dock = DockStyle.Fill;
        loading.TextAlign = ContentAlignment.MiddleCenter;
        loading.Font = new Font("Segoe UI", 16);
        Controls.Add(browser);
        Controls.Add(loading);
        Shown += InitializeBrowser;
    }

    private async void InitializeBrowser(object sender, EventArgs args)
    {
        try
        {
            var environment = await CoreWebView2Environment.CreateAsync(
                null, Path.Combine(Program.DataDirectory, "Profile"));
            await browser.EnsureCoreWebView2Async(environment);
            var core = browser.CoreWebView2;
            core.Settings.AreDevToolsEnabled = false;
            core.Settings.AreDefaultContextMenusEnabled = false;
            core.Settings.IsStatusBarEnabled = false;
            core.Settings.IsZoomControlEnabled = false;
            core.SetVirtualHostNameToFolderMapping("last-exit.example",
                Program.ContentDirectory, CoreWebView2HostResourceAccessKind.DenyCors);
            core.NavigationStarting += (s, e) =>
            {
                e.Cancel = !e.Uri.StartsWith(Origin, StringComparison.OrdinalIgnoreCase);
            };
            core.NewWindowRequested += (s, e) => e.Handled = true;
            core.NavigationCompleted += (s, e) =>
            {
                if (e.IsSuccess)
                {
                    loading.Hide();
                    browser.Focus();
                }
                else
                    loading.Text = "The game could not load. Close this window and reopen Last Exit.";
            };
            core.Navigate(Origin + "index.html");
        }
        catch (WebView2RuntimeNotFoundException)
        {
            loading.Text = "Microsoft Edge WebView2 Runtime is required.";
            if (MessageBox.Show("Install Microsoft's free WebView2 Runtime to play Last Exit.\n\n" +
                "Open Microsoft's download page?", "Last Exit",
                MessageBoxButtons.YesNo, MessageBoxIcon.Information) == DialogResult.Yes)
                System.Diagnostics.Process.Start("https://developer.microsoft.com/microsoft-edge/webview2/");
            Close();
        }
        catch (Exception error)
        {
            MessageBox.Show("The game window could not start.\n\n" + error.Message,
                "Last Exit", MessageBoxButtons.OK, MessageBoxIcon.Error);
            Close();
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
            browser.Dispose();
        base.Dispose(disposing);
    }
}
