using System.Globalization;

// Korean when the Windows display language is Korean, English otherwise.
internal static class Strings
{
    private static readonly bool Korean = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ko";

    private static string Pick(string ko, string en) { return Korean ? ko : en; }

    internal static readonly string AppName = Pick("재부팅 차단기", "Restart Guard");
    internal static readonly string FontName = Pick("Malgun Gothic", "Segoe UI");

    internal static readonly string Banner = Pick("Windows 업데이트 자동 재부팅", "Windows Update automatic restart");
    internal static readonly string BlockButton = Pick("재부팅 차단", "Block restarts");
    internal static readonly string ReleaseButton = Pick("차단 해제", "Allow restarts");

    internal static readonly string OnStatus = Pick("장치 차단 설정 켜짐", "Restart block is on");
    internal static readonly string OnDetail = Pick(
        "차단 해제 전까지 로그인 상태와 관계없이 설정을 갱신합니다.",
        "The setting is renewed until you allow restarts again, whether or not anyone is signed in.");
    internal static readonly string ConflictStatus = Pick("다른 정책 또는 작업과 충돌", "Conflict detected");
    internal static readonly string ConflictDetail = Pick(
        "이 앱에서 장치 차단이 적용되었다고 확인할 수 없습니다.",
        "Another policy or scheduled task is in the way, so the block cannot be confirmed.");
    internal static readonly string RepairStatus = Pick("차단 설정 확인 필요", "Check required");
    internal static readonly string RepairDetail = Pick(
        "재부팅 차단을 다시 누르면 정책과 갱신 작업을 복구합니다.",
        "Click Block restarts again to repair the policy and the renewal task.");
    internal static readonly string LegacyStatus = Pick("이전 차단 설정 사용 중", "Older setting in use");
    internal static readonly string LegacyDetail = Pick(
        "재부팅 차단을 누르면 로그아웃 중에도 적용되는 설정으로 전환합니다.",
        "Click Block restarts to switch to the setting that also works while signed out.");
    internal static readonly string OffStatus = Pick("장치 차단 설정 꺼짐", "Restart block is off");
    internal static readonly string OffDetail = Pick(
        "재부팅 차단을 누르면 로그아웃 후에도 적용됩니다.",
        "Click Block restarts. It keeps working after you sign out.");

    internal static readonly string Note = Pick(
        "업데이트 다운로드와 설치는 계속됩니다. 강제 기한이 지났거나 재시작 절차가 이미 시작된 경우에는 재부팅될 수 있습니다.",
        "Updates still download and install. The PC can still restart if an update deadline has passed or a restart is already under way.");
    internal static readonly string RebootPending = Pick(
        "이 PC에는 현재 재부팅 대기 중인 업데이트가 있습니다.",
        "An update on this PC is waiting for a restart.");
    internal static readonly string Working = Pick("Windows 설정을 변경하고 있습니다…", "Changing Windows settings…");
    internal static readonly string ApprovalCanceled = Pick(
        "관리자 승인이 취소되어 설정을 유지했습니다.",
        "Administrator approval was canceled. Nothing was changed.");

    internal static readonly string PolicyConflict = Pick(
        "기존 유지 관리 정책이 있어 변경할 수 없습니다.",
        "An existing maintenance window policy prevents this change.");
    internal static readonly string ChangeInProgress = Pick(
        "다른 변경이 진행 중입니다. 잠시 후 다시 시도하세요.",
        "Another change is in progress. Try again in a moment.");
    internal static readonly string NoVersionInfo = Pick(
        "Windows 버전 정보를 읽을 수 없어 차단 설정을 적용하지 못했습니다.",
        "Could not read the Windows version, so the block was not applied.");
    internal static readonly string Unsupported = Pick(
        "유지 관리 기간을 지원하는 Windows 11 Pro 이상 및 최신 누적 업데이트가 필요합니다.",
        "Requires Windows 11 Pro or higher with a cumulative update that supports maintenance windows.");
    internal static readonly string ManagedByMdm = Pick(
        "이 PC의 장치 관리 정책이 유지 관리 기간을 관리합니다.",
        "Maintenance windows on this PC are managed by device management (MDM).");
    internal static readonly string NeedAdmin = Pick(
        "설정 변경에는 관리자 권한이 필요합니다.",
        "Administrator rights are required to change the setting.");
    internal static readonly string UseApp = Pick(
        "앱에서 차단 또는 해제를 선택하세요.",
        "Use the buttons in the app to block or allow restarts.");
    internal static readonly string ForeignTask = Pick(
        "같은 이름의 다른 예약 작업이 있습니다.",
        "Another scheduled task with the same name exists.");
    internal static readonly string TaskDescription = Pick(
        "로그아웃 중에도 Windows 업데이트 자동 재부팅 보류 설정을 갱신합니다.",
        "Renews the Windows Update automatic restart hold, even while signed out.");
}
