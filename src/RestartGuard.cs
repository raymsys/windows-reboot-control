using System;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Threading;


using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Windows.Forms;
using Microsoft.Win32;
using Microsoft.Win32.SafeHandles;

// Build with the .NET Framework 4.x csc.exe:
// csc /target:winexe /codepage:65001 /win32icon:Guard.ico /win32manifest:app.manifest /out:재부팅차단기.exe RestartGuard.cs GuardWindow.cs RenewalTask.cs
internal sealed class RestartPolicy
{
    internal const string UpdatePath = @"SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate";
    private const string Legacy = "LocalRestartGuard_Hours_v1";
    private const string Owner = "LocalRestartGuard_AddedValues_v2";
    private const string Options = "AUOptions";
    private const string Block = "NoAutoRebootWithLoggedOnUsers";
    private readonly RegistryHive hive;
    private readonly string path;

    internal RestartPolicy(RegistryHive hive, string path) { this.hive = hive; this.path = path; }

    internal sealed class State
    {
        internal bool Configured, Owned, LegacyOwned, Conflict, Stale;
        internal bool CanBlock { get { return !Conflict && (!Configured || Stale); } }
        internal bool CanRelease { get { return Owned || LegacyOwned; } }
    }

    private static object Value(RegistryKey k, string name) { return k == null ? null : k.GetValue(name); }

    private static bool OwnsLegacy(RegistryKey key)
    {
        object start = Value(key, "ActiveHoursStart"), end = Value(key, "ActiveHoursEnd");
        if (!(start is int) || !(end is int)) return false;
        int a = (int)start, b = (int)end;
        int span = (b - a + 24) % 24;
        return a >= 0 && a < 24 && b >= 0 && b < 24 && span >= 1 && span <= 18
            && Equals(Value(key, "SetActiveHours"), 1) && Equals(Value(key, Legacy), a * 24 + b);
    }

    internal const string Stamp = "LocalRestartGuard_Window_v3";
    internal const string DateKey = "MaintenanceWindowStartDate";
    internal static readonly string[] WindowKeys = {
        "MaintenanceWindowEnabled", "MaintenanceWindowUpdateActions", "MaintenanceWindowStartTime",
        "MaintenanceWindowDurationHours", "MaintenanceWindowRepeatScheduleOption" };
    internal static readonly object[] WindowValues = { 1, 3, "00:00", 2, 1 };

    internal static string Yesterday(DateTime now)
    {
        return now.Date.AddDays(-1).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    }

    private static bool OldMask(object v) { return v is int && (int)v >= 1 && (int)v <= 3; }

    private static State Inspect(RegistryKey wu, RegistryKey au)
    {
        State s = new State();
        s.LegacyOwned = OwnsLegacy(wu) || OldMask(Value(au, Owner));
        string stamp = Value(wu, Stamp) as string;
        DateTime date;
        s.Owned = DateTime.TryParseExact(stamp, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out date);
        s.Configured = s.Owned && Equals(Value(wu, DateKey), stamp);
        for (int i = 0; i < WindowKeys.Length; i++)
            s.Configured &= Equals(Value(wu, WindowKeys[i]), WindowValues[i]);
        s.Stale = s.Configured && (date >= DateTime.Today || date < DateTime.Today.AddDays(-89));
        s.Conflict = s.Owned ? !s.Configured : wu != null &&
            (Value(wu, Stamp) != null || wu.GetValueNames().Any(n => n.StartsWith("MaintenanceWindow", StringComparison.OrdinalIgnoreCase)));
        return s;
    }
    internal State Read()
    {
        using (RegistryKey root = RegistryKey.OpenBaseKey(hive, RegistryView.Registry64))
        using (RegistryKey wu = root.OpenSubKey(path))
        using (RegistryKey au = root.OpenSubKey(path + @"\AU"))
            return Inspect(wu, au);
    }

    private RegistryKey OpenForChange(string subkey, SafeFileHandle transaction)
    {
        SafeRegistryHandle handle;
        int disposition;
        const int access = 0x0001 | 0x0002 | 0x0100;
        int error = RegCreateKeyTransacted(new IntPtr((int)hive), subkey, 0, null, 0, access,
            IntPtr.Zero, out handle, out disposition, transaction, IntPtr.Zero);
        if (error != 0) throw new Win32Exception(error);
        return RegistryKey.FromHandle(handle, RegistryView.Registry64);
    }

    internal void Change(bool enable)
    {
        using (SafeFileHandle tx = CreateTransaction(IntPtr.Zero, IntPtr.Zero, 0, 0, 0, 0, null))
        {
            if (tx.IsInvalid) throw new Win32Exception(Marshal.GetLastWin32Error());
            using (RegistryKey wu = OpenForChange(path, tx))
            using (RegistryKey au = OpenForChange(path + @"\AU", tx))
            {
                State s = Inspect(wu, au);
                if (enable && s.Conflict)
                    throw new InvalidOperationException("기존 유지 관리 정책이 있어 변경할 수 없습니다.");
                if (!enable && !s.CanRelease) return;
                if (enable)
                {
                    string stamp = Yesterday(DateTime.Now);
                    for (int i = 0; i < WindowKeys.Length; i++)
                        wu.SetValue(WindowKeys[i], WindowValues[i]);
                    wu.SetValue(DateKey, stamp);
                    wu.SetValue(Stamp, stamp);
                }
                else if (s.Owned)
                {
                    for (int i = 0; i < WindowKeys.Length; i++)
                        if (Equals(Value(wu, WindowKeys[i]), WindowValues[i])) wu.DeleteValue(WindowKeys[i]);
                    if (Equals(Value(wu, DateKey), Value(wu, Stamp))) wu.DeleteValue(DateKey);
                    wu.DeleteValue(Stamp);
                }
                object old = Value(au, Owner);
                if (OldMask(old))
                {
                    int added = (int)old;
                    if ((added & 1) != 0 && Equals(Value(au, Options), 4)) au.DeleteValue(Options);
                    if ((added & 2) != 0 && Equals(Value(au, Block), 1)) au.DeleteValue(Block);
                    au.DeleteValue(Owner);
                }
                if (OwnsLegacy(wu))
                    foreach (string name in new[] { "SetActiveHours", "ActiveHoursStart", "ActiveHoursEnd", Legacy })
                        wu.DeleteValue(name);
            }
            if (!CommitTransaction(tx)) throw new Win32Exception(Marshal.GetLastWin32Error());
        }
    }
    [DllImport("ktmw32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern SafeFileHandle CreateTransaction(IntPtr attributes, IntPtr id,
        int options, int isolationLevel, int isolationFlags, int timeout, string description);
    [DllImport("ktmw32.dll", SetLastError = true)]
    private static extern bool CommitTransaction(SafeFileHandle transaction);
    [DllImport("advapi32.dll", EntryPoint = "RegCreateKeyTransactedW", CharSet = CharSet.Unicode)]
    private static extern int RegCreateKeyTransacted(IntPtr root, string path, int reserved,
        string keyClass, int options, int access, IntPtr security, out SafeRegistryHandle key,
        out int disposition, SafeFileHandle transaction, IntPtr extended);
}

internal static class Program
{
    internal static void Apply(RestartPolicy policy, bool enable)
    {
        using (Mutex gate = new Mutex(false, @"Global\LocalRestartGuard-Window-v3"))
        {
            bool acquired;
            try { acquired = gate.WaitOne(10000); } catch (AbandonedMutexException) { acquired = true; }
            if (!acquired) throw new InvalidOperationException("다른 변경이 진행 중입니다. 잠시 후 다시 시도하세요.");
            try
            {
                if (enable)
                {
                    EnsureSupported();
                    bool created = RenewalTask.Ensure();
                    try { policy.Change(true); }
                    catch { if (created && !policy.Read().Owned) RenewalTask.Remove(); throw; }
                }
                else
                {
                    policy.Change(false);
                    RenewalTask.Remove();
                }
            }
            finally { gate.ReleaseMutex(); }
        }
    }

    private static void EnsureSupported()
    {
        using (RegistryKey root = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64))
        using (RegistryKey os = root.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion"))
        using (RegistryKey mdm = root.OpenSubKey(@"SOFTWARE\Microsoft\PolicyManager\current\device\Update"))
        {
            if (os == null)
                throw new InvalidOperationException("Windows 버전 정보를 읽을 수 없어 차단 설정을 적용하지 못했습니다.");
            int build;
            string edition = Convert.ToString(os.GetValue("EditionID"));
            if (!int.TryParse(Convert.ToString(os.GetValue("CurrentBuild")), out build) ||
                build < 26100 || ((build == 26100 || build == 26200) && Convert.ToInt32(os.GetValue("UBR", 0)) < 7840) ||
                !(edition.StartsWith("Professional") || edition.StartsWith("Enterprise") || edition.StartsWith("Education") || edition.StartsWith("IoTEnterprise")))
                throw new NotSupportedException("유지 관리 기간을 지원하는 Windows 11 Pro 이상 및 최신 누적 업데이트가 필요합니다.");
            if (mdm != null && (Equals(mdm.GetValue("IgnoreWindowsUpdateGroupPolicies"), 1) ||
                Equals(mdm.GetValue("MaintenanceWindowEnabled_ProviderSet"), 1)))
                throw new InvalidOperationException("이 PC의 장치 관리 정책이 유지 관리 기간을 관리합니다.");
        }
    }
    internal static bool IsAdmin()
    {
        using (WindowsIdentity id = WindowsIdentity.GetCurrent())
            return new WindowsPrincipal(id).IsInRole(WindowsBuiltInRole.Administrator);
    }

    internal static void ShowError(Exception e)
    {
        MessageBox.Show(e.Message, "재부팅 차단기", MessageBoxButtons.OK, MessageBoxIcon.Error);
    }

    [STAThread]
    private static int Main(string[] args)
    {
        try
        {
            RestartPolicy policy = new RestartPolicy(RegistryHive.LocalMachine, RestartPolicy.UpdatePath);
            if (args.Length == 0)
            {
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new GuardWindow(policy));
                return 0;
            }
            if (!IsAdmin()) throw new UnauthorizedAccessException("설정 변경에는 관리자 권한이 필요합니다.");
            if (args.Length != 1 || (args[0] != "--on" && args[0] != "--off"))
                throw new ArgumentException("앱에서 차단 또는 해제를 선택하세요.");
            Apply(policy, args[0] == "--on");
            return 0;
        }
        catch (Exception e) { ShowError(e); return 1; }
    }
}
