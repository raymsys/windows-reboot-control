using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;

internal sealed class GuardWindow : Form
{
    private readonly RestartPolicy policy;
    private readonly Label status = new Label(), detail = new Label();
    private readonly Button block = new Button(), release = new Button();
    private readonly Timer refresh = new Timer();
    private bool busy;
    private readonly Label note = new Label();

    internal GuardWindow(RestartPolicy policy)
    {
        this.policy = policy;
        SuspendLayout();
        Text = "재부팅 차단기";
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        Font = new Font("Malgun Gothic", 10);
        BackColor = Color.White;
        AutoScaleDimensions = new SizeF(96, 96);
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(460, 298);
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;

        Panel banner = new Panel { BackColor = Color.FromArgb(13, 78, 71) };
        Place(this, banner, 0, 0, 460, 92);
        Label title = new Label { Text = "Windows 업데이트 자동 재부팅", ForeColor = Color.Honeydew };
        Place(banner, title, 21, 12, 415, 25);
        status.ForeColor = Color.White;
        status.Font = new Font(Font.FontFamily, 18, FontStyle.Bold);
        Place(banner, status, 19, 38, 420, 44);
        Place(this, detail, 21, 103, 422, 52);
        ButtonStyle(block, "재부팅 차단", Color.FromArgb(17, 108, 89), Color.White);
        ButtonStyle(release, "차단 해제", Color.White, Color.FromArgb(28, 47, 43));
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
        {
            status.Text = "장치 차단 설정 켜짐";
            detail.Text = "차단 해제 전까지 로그인 상태와 관계없이 설정을 갱신합니다.";
        }
        else if (s.Conflict || task == RenewalTask.Health.Foreign)
        {
            status.Text = "다른 정책 또는 작업과 충돌";
            detail.Text = "이 앱에서 장치 차단이 적용되었다고 확인할 수 없습니다.";
        }
        else if (s.Configured || tracked)
        {
            status.Text = "차단 설정 확인 필요";
            detail.Text = "재부팅 차단을 다시 누르면 정책과 갱신 작업을 복구합니다.";
        }
        else if (s.LegacyOwned)
        {
            status.Text = "이전 차단 설정 사용 중";
            detail.Text = "재부팅 차단을 누르면 로그아웃 중에도 적용되는 설정으로 전환합니다.";
        }
        else
        {
            status.Text = "장치 차단 설정 꺼짐";
            detail.Text = "재부팅 차단을 누르면 로그아웃 후에도 적용됩니다.";
        }
        note.Text = "업데이트 다운로드와 설치는 계속됩니다. 강제 기한이 지났거나 재시작 절차가 이미 시작된 경우에는 재부팅될 수 있습니다.";
        if (UpdateRebootPending()) note.Text += "\r\n이 PC에는 현재 재부팅 대기 중인 업데이트가 있습니다.";
    }

    private static bool UpdateRebootPending()
    {
        object info = null;
        try
        {
            info = Activator.CreateInstance(Type.GetTypeFromProgID("Microsoft.Update.SystemInfo", true));
            return ((dynamic)info).RebootRequired;
        }
        catch (System.Runtime.InteropServices.COMException) { return false; }
        finally { if (info != null) System.Runtime.InteropServices.Marshal.ReleaseComObject(info); }
    }
    private async Task Change(bool enable)
    {
        if (busy) return;
        busy = true;
        block.Enabled = release.Enabled = false;
        detail.Text = "Windows 설정을 변경하고 있습니다…";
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
            if (e.NativeErrorCode == 1223) message = "관리자 승인이 취소되어 설정을 유지했습니다.";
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
