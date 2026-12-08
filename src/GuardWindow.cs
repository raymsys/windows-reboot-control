using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Forms;

internal sealed class GuardWindow : Form
{
    private readonly RestartPolicy policy;
    private readonly Label status = new Label(), detail = new Label(), note = new Label();
    private readonly Button block = new Button(), release = new Button();
    private readonly Timer refresh = new Timer();
    private bool busy;

    internal GuardWindow(RestartPolicy policy)
    {
        this.policy = policy;
        SuspendLayout();
        Text = Strings.AppName;
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        Font = new Font(Strings.FontName, 10);
        BackColor = Color.White;
        AutoScaleDimensions = new SizeF(96, 96);
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(460, 298);
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;

        Panel banner = new Panel { BackColor = Color.FromArgb(13, 78, 71) };
        Place(this, banner, 0, 0, 460, 92);
        Label title = new Label { Text = Strings.Banner, ForeColor = Color.Honeydew };
        Place(banner, title, 21, 12, 415, 25);
        status.ForeColor = Color.White;
        status.Font = new Font(Font.FontFamily, 18, FontStyle.Bold);
        Place(banner, status, 19, 38, 420, 44);
        Place(this, detail, 21, 103, 422, 52);

        ButtonStyle(block, Strings.BlockButton, Color.FromArgb(17, 108, 89), Color.White);
        ButtonStyle(release, Strings.ReleaseButton, Color.White, Color.FromArgb(28, 47, 43));
        Place(this, block, 21, 160, 202, 42);
        Place(this, release, 237, 160, 202, 42);
        block.Click += async delegate { await Change(true); };
        release.Click += async delegate { await Change(false); };

        note.ForeColor = Color.FromArgb(76, 98, 91);
        note.Font = new Font(Font.FontFamily, 9);
        Place(this, note, 21, 215, 418, 75);

        RenderState();
        refresh.Interval = 15000;
        refresh.Tick += delegate { if (!busy) RenderState(); };
        Activated += delegate { if (!busy) RenderState(); };
        refresh.Start();
        ResumeLayout(true);
    }

    private static void Place(Control parent, Control c, int x, int y, int w, int h)
    {
        c.SetBounds(x, y, w, h);
        parent.Controls.Add(c);
    }

    private static void ButtonStyle(Button b, string text, Color background, Color foreground)
    {
        b.Text = text;
        b.FlatStyle = FlatStyle.Flat;
        b.UseVisualStyleBackColor = false;
        b.BackColor = background;
        b.ForeColor = foreground;
        b.FlatAppearance.BorderColor = Color.FromArgb(179, 199, 189);
        b.Cursor = Cursors.Hand;
    }

    private void RenderState()
    {
        RestartPolicy.State s = policy.Read();
        RenewalTask.Health task = RenewalTask.Read();
        bool tracked = task == RenewalTask.Health.Ready || task == RenewalTask.Health.NeedsRepair;
        block.Enabled = !s.Conflict && task != RenewalTask.Health.Foreign &&
            (s.CanBlock || task != RenewalTask.Health.Ready);
        release.Enabled = s.CanRelease || tracked;

        if (s.Configured && !s.Stale && task == RenewalTask.Health.Ready)
            SetStatus(Strings.OnStatus, Strings.OnDetail);
        else if (s.Conflict || task == RenewalTask.Health.Foreign)
            SetStatus(Strings.ConflictStatus, Strings.ConflictDetail);
        else if (s.Configured || tracked)
            SetStatus(Strings.RepairStatus, Strings.RepairDetail);
        else if (s.LegacyOwned)
            SetStatus(Strings.LegacyStatus, Strings.LegacyDetail);
        else
            SetStatus(Strings.OffStatus, Strings.OffDetail);

        note.Text = Strings.Note;
        if (UpdateRebootPending()) note.Text += "\r\n" + Strings.RebootPending;
    }

    private void SetStatus(string heading, string text)
    {
        status.Text = heading;
        detail.Text = text;
    }

    private static bool UpdateRebootPending()
    {
        object info = null;
        try
        {
            info = Activator.CreateInstance(Type.GetTypeFromProgID("Microsoft.Update.SystemInfo", true));
            return ((dynamic)info).RebootRequired;
        }
        catch (COMException) { return false; }
        finally { if (info != null) Marshal.ReleaseComObject(info); }
    }

    private async Task Change(bool enable)
    {
        if (busy) return;
        busy = true;
        block.Enabled = release.Enabled = false;
        detail.Text = Strings.Working;
        string message = null;
        try
        {
            if (Program.IsAdmin()) Program.Apply(policy, enable);
            else
            {
                ProcessStartInfo info = new ProcessStartInfo(Application.ExecutablePath, enable ? "--on" : "--off")
                    { UseShellExecute = true, Verb = "runas" };
                using (Process helper = Process.Start(info))
                    await Task.Run((Action)helper.WaitForExit);
            }
        }
        catch (Win32Exception e)
        {
            if (e.NativeErrorCode == 1223) message = Strings.ApprovalCanceled; // ERROR_CANCELLED from the UAC prompt
            else Program.ShowError(e);
        }
        catch (Exception e) { Program.ShowError(e); }
        finally
        {
            busy = false;
            RenderState();
            if (message != null) detail.Text = message;
        }
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (busy && e.CloseReason == CloseReason.UserClosing) e.Cancel = true;
        base.OnFormClosing(e);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) refresh.Dispose();
        base.Dispose(disposing);
    }
}
