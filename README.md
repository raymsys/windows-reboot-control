# Restart Guard

[한국어](README.ko.md)

- Keeps Windows Update from restarting the PC during long training runs or simulations
- Updates still download and install; only the automatic restart is held back
- Single executable, no installation
- UI in Korean when the Windows display language is Korean, English otherwise

## Window and buttons

### Buttons

- Block restarts
  - Turns the restart block on
  - Shows the UAC prompt for administrator approval
  - Writes the maintenance window policy and registers the renewal task
  - In the "Check required" state, repairs the policy and the task
  - Disabled while the block is on and healthy, or when there is a conflict
- Allow restarts
  - Turns the block off and returns Windows to its default behavior
  - Removes only the policy values and the task this program created
  - Disabled when there is nothing to remove

### Status

| Status | Meaning |
|---|---|
| Restart block is on | The block is in effect |
| Restart block is off | Not blocking |
| Check required | Only part of the policy or task is left. Click Block restarts to repair |
| Conflict detected | Another maintenance window policy or a task with the same name exists |
| Older setting in use | A setting from an earlier version is left. Click Block restarts to switch |

- Status is read again every 15 seconds and whenever the window is activated
- The note at the bottom gets an extra line when an update is waiting for a restart

## Requirements

- Windows 11 24H2 or later with the February 2026 security update (KB5077181, build 26100.7840) or newer
- Pro, Enterprise, Education or IoT Enterprise edition (Home not supported)
- Administrator approval to turn the block on or off
- Not supported on PCs whose Windows Update policies are managed through MDM such as Intune

## Usage

1. Download and run `bin/RestartGuard.exe`
2. Click Block restarts, approve the UAC prompt, check for "Restart block is on"
3. When the job is done, restart the PC yourself so pending updates can finish
4. Click Allow restarts when the block is no longer needed

- Click Allow restarts before deleting the program
- Deleting only the executable leaves the policy values and the scheduled task behind

## How it works

- Uses the Windows 11 maintenance window policy
- Only restarts are tied to the window (`MaintenanceWindowUpdateActions` = 3)
- The window is a one-time slot from 00:00 to 02:00 yesterday
  - It has already passed, so no time is left for an automatic restart
  - Today's date is avoided because turning the block on between 00:00 and 02:00 would fall inside the window
- Windows ignores one-time windows more than 90 days old, so a scheduled task renews the date every day
  - Task name `LocalRestartGuard-RenewWindow-v3`, runs as SYSTEM
  - Runs daily at 03:00 and at startup, sets the start date back to yesterday
  - Passes a fixed command to the built-in Windows PowerShell in System32
  - Never runs an executable from a location the user can modify
- Registry changes go through a KTM transaction; on failure nothing is changed
- A maintenance window set up by someone else is left alone and shown as a conflict
- Values left by earlier versions (active hours, `NoAutoRebootWithLoggedOnUsers`) are cleaned up

```text
HKLM\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate
  MaintenanceWindowEnabled               REG_DWORD  1
  MaintenanceWindowUpdateActions         REG_DWORD  3   (restart only)
  MaintenanceWindowRepeatScheduleOption  REG_DWORD  1   (no repeat)
  MaintenanceWindowStartDate             REG_SZ     yesterday
  MaintenanceWindowStartTime             REG_SZ     00:00
  MaintenanceWindowDurationHours         REG_DWORD  2
  LocalRestartGuard_Window_v3            REG_SZ     yesterday (marks the values as written by this program)
```

## What it cannot block

- Updates past their deadline on PCs with a deadline policy
- A restart that was already under way before the block was turned on
- A restart the user starts manually

## Building

- Run `build.cmd` on Windows
- Uses the `csc.exe` that ships with .NET Framework 4.x
- Output: `bin\RestartGuard.exe`

| File | Contents |
|---|---|
| `src/RestartGuard.cs` | Reading and writing the policy values, command-line handling |
| `src/GuardWindow.cs` | Window and status display |
| `src/RenewalTask.cs` | Scheduled task that renews the start date |
| `src/Strings.cs` | Korean and English UI text |
| `src/app.manifest` | Runs without elevation, DPI awareness |
| `src/Guard.ico` | Icon |
| `bin/RestartGuard.exe` | Executable |

## License

- MIT ([LICENSE](LICENSE))

## References

- [Enforce update compliance with maintenance windows](https://learn.microsoft.com/en-us/windows/deployment/update/enforce-update-compliance-maintenance-windows)
- [Update Policy CSP](https://learn.microsoft.com/en-us/windows/client-management/mdm/policy-csp-update)
