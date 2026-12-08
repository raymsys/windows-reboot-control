using System;
using System.Globalization;
using System.IO;

using System.Text;

// The SYSTEM task runs a fixed command in the Windows PowerShell executable.
// It never launches the user-writable desktop application or a script file.
internal static class RenewalTask
{
    internal const string Name = "LocalRestartGuard-RenewWindow-v3";
    private const string Source = "LocalRestartGuard.MaintenanceWindow.v3";
    private static readonly string Shell = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),
        @"System32\WindowsPowerShell\v1.0\powershell.exe");

    internal static readonly string Script = @"
$ErrorActionPreference = 'Stop'
$path = 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate'
Start-Transaction
try {
    if (Test-Path -LiteralPath $path -UseTransaction) {
        $v = Get-ItemProperty -LiteralPath $path -UseTransaction
        $old = $v.LocalRestartGuard_Window_v3
        if ($old -is [string] -and $old -match '^\d{4}-\d{2}-\d{2}$' -and
            $v.MaintenanceWindowStartDate -ceq $old -and $v.MaintenanceWindowEnabled -eq 1 -and
            $v.MaintenanceWindowUpdateActions -eq 3 -and $v.MaintenanceWindowStartTime -ceq '00:00' -and
            $v.MaintenanceWindowDurationHours -eq 2 -and $v.MaintenanceWindowRepeatScheduleOption -eq 1) {
            $day = [DateTime]::Today.AddDays(-1).ToString('yyyy-MM-dd',[Globalization.CultureInfo]::InvariantCulture)
            Set-ItemProperty -LiteralPath $path -Name MaintenanceWindowStartDate -Value $day -UseTransaction
            Set-ItemProperty -LiteralPath $path -Name LocalRestartGuard_Window_v3 -Value $day -UseTransaction
        }
    }
    Complete-Transaction
} catch { Undo-Transaction -ErrorAction SilentlyContinue; throw }
";
    private static string Args { get { return "-NoLogo -NoProfile -NonInteractive -EncodedCommand " +
        Convert.ToBase64String(Encoding.Unicode.GetBytes(Script)); } }

    private static dynamic Scheduler()
    {
        dynamic service = Activator.CreateInstance(Type.GetTypeFromProgID("Schedule.Service", true));
        service.Connect();
        return service;
    }

    private static dynamic Find(dynamic folder)
    {
        try { return folder.GetTask(Name); }
        catch (Exception e)
        {
            if (e.HResult == unchecked((int)0x80070002) || e.HResult == unchecked((int)0x80070003)) return null;
            throw;
        }
    }

    internal enum Health { Missing, Ready, NeedsRepair, Foreign, Unknown }

    private static Health Inspect(dynamic task)
    {
        if (task == null) return Health.Missing;
        dynamic d = task.Definition;
        if (d.RegistrationInfo.Source != Source) return Health.Foreign;
        if (!task.Enabled || d.Actions.Count != 1 || d.Triggers.Count != 2) return Health.NeedsRepair;
        dynamic action = d.Actions.Item(1);
        return String.Equals((string)action.Path, Shell, StringComparison.OrdinalIgnoreCase) &&
            action.Arguments == Args && d.Triggers.Item(1).Type == 2 && d.Triggers.Item(1).Enabled &&
            d.Triggers.Item(1).DaysInterval == 1 && d.Triggers.Item(2).Type == 8 && d.Triggers.Item(2).Enabled
            ? Health.Ready : Health.NeedsRepair;
    }

    internal static Health Read()
    {
        try { return Inspect(Find(Scheduler().GetFolder(@"\"))); }
        catch { return Health.Unknown; }
    }

    internal static bool Ensure()
    {
        dynamic service = Scheduler(), folder = service.GetFolder(@"\");
        Health previous = Inspect(Find(folder));
        if (previous == Health.Ready) return false;
        if (previous == Health.Foreign) throw new InvalidOperationException("같은 이름의 다른 예약 작업이 있습니다.");
        dynamic d = Build(service);
        folder.RegisterTaskDefinition(Name, d, previous == Health.Missing ? 2 : 4, "S-1-5-18", null, 5,
            "D:P(A;;GA;;;SY)(A;;GA;;;BA)(A;;GR;;;AU)");
        return previous == Health.Missing;
    }

    internal static dynamic Build(dynamic service)
    {
        dynamic d = service.NewTask(0);
        d.RegistrationInfo.Source = Source;
        d.RegistrationInfo.Description = "로그아웃 중에도 Windows 업데이트 자동 재부팅 보류 설정을 갱신합니다.";
        d.Principal.UserId = "S-1-5-18";
        d.Principal.LogonType = 5;
        d.Settings.StartWhenAvailable = true;
        d.Settings.DisallowStartIfOnBatteries = false;
        d.Settings.StopIfGoingOnBatteries = false;
        d.Settings.ExecutionTimeLimit = "PT5M";
        d.Settings.RestartInterval = "PT5M";
        d.Settings.RestartCount = 3;
        dynamic daily = d.Triggers.Create(2);
        daily.StartBoundary = DateTime.Today.AddHours(3).ToString("yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture);
        daily.DaysInterval = 1;
        d.Triggers.Create(8); // At boot, even if nobody signs in.
        dynamic action = d.Actions.Create(0);
        action.Path = Shell;
        action.Arguments = Args;
        return d;
    }

    internal static void Remove()
    {
        dynamic folder = Scheduler().GetFolder(@"\");
        dynamic task = Find(folder);
        if (task != null && task.Definition.RegistrationInfo.Source == Source) folder.DeleteTask(Name, 0);
    }
}
