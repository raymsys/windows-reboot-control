# 재부팅 차단기

며칠씩 걸리는 학습이나 시뮬레이션을 Windows PC에서 돌리다 보면, 그사이 Windows 업데이트가 PC를 재부팅해 작업이 끊길 수 있습니다. 재부팅 차단기는 이 자동 재부팅만 막는 프로그램입니다. 업데이트 다운로드와 설치는 그대로 진행됩니다.

창에는 [재부팅 차단]과 [차단 해제] 버튼 두 개가 있고, 설치 과정 없이 실행 파일 하나로 동작합니다.

## 요구 사항

- Windows 11 24H2 이상, 2026년 2월 보안 업데이트(KB5077181, 빌드 26100.7840) 이후
- Pro, Enterprise, Education, IoT Enterprise 에디션 (Home 에디션은 지원하지 않습니다)
- 켜고 끌 때 관리자 승인
- Intune 같은 MDM으로 Windows 업데이트 정책을 관리하는 PC에서는 켜지지 않습니다.

## 사용법

1. `bin/재부팅차단기.exe`를 내려받아 실행합니다.
2. [재부팅 차단]을 누르고 UAC 창에서 승인합니다. 창에 "장치 차단 설정 켜짐"이 나오면 적용된 것입니다.
3. 작업이 끝나면 PC를 직접 재부팅해 대기 중인 업데이트를 마무리합니다.
4. 차단이 더 필요 없으면 [차단 해제]를 누릅니다.

프로그램을 지울 때는 먼저 [차단 해제]를 누르세요. 실행 파일만 지우면 정책 값과 예약 작업이 남습니다.

## 동작 방식

Windows 11의 유지 관리 기간(maintenance window) 정책을 씁니다. 업데이트 동작을 정해 둔 시간 안에서만 하게 하는 정책인데, 재부팅만 기간에 묶고 기간은 이미 지나간 어제 0시부터 2시간으로 잡습니다. 앞으로 남은 기간이 없으니 자동 재부팅도 일어나지 않습니다.

```text
HKLM\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate
  MaintenanceWindowEnabled               REG_DWORD  1
  MaintenanceWindowUpdateActions         REG_DWORD  3   (재부팅만)
  MaintenanceWindowRepeatScheduleOption  REG_DWORD  1   (반복 안 함)
  MaintenanceWindowStartDate             REG_SZ     어제 날짜
  MaintenanceWindowStartTime             REG_SZ     00:00
  MaintenanceWindowDurationHours         REG_DWORD  2
  LocalRestartGuard_Window_v3            REG_SZ     어제 날짜 (이 프로그램이 쓴 값이라는 표시)
```

Windows는 90일보다 오래된 한 번짜리 기간을 무시합니다. 그래서 `LocalRestartGuard-RenewWindow-v3` 예약 작업이 SYSTEM 계정으로 매일 03:00와 부팅할 때 시작 날짜를 어제로 다시 씁니다. 이 작업은 사용자가 바꿀 수 있는 위치에 있는 실행 파일을 부르지 않고, System32의 Windows PowerShell에 고정된 명령을 넘겨 실행합니다.

그 밖에는 이렇게 동작합니다.

- 레지스트리는 트랜잭션(KTM)으로 바꿉니다. 중간에 실패하면 아무 값도 바뀌지 않습니다.
- 다른 관리자가 잡아 둔 유지 관리 기간이 있으면 건드리지 않고 충돌로 표시합니다.
- [차단 해제]는 이 프로그램이 쓴 값과 예약 작업만 지웁니다.
- 이전 버전이 쓰던 사용 시간 값과 `NoAutoRebootWithLoggedOnUsers` 값이 남아 있으면 정리합니다.

## 막지 못하는 경우

- 기한(deadline) 정책이 걸린 PC에서 기한이 지난 업데이트
- 재시작 절차가 이미 시작된 뒤에 켠 경우
- 사용자가 직접 재시작을 고른 경우

## 빌드

Windows에 들어 있는 .NET Framework 4.x의 `csc.exe`로 빌드합니다. `src` 폴더에서 실행하세요.

```bat
C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe /target:winexe /codepage:65001 /win32icon:Guard.ico /win32manifest:app.manifest /out:재부팅차단기.exe RestartGuard.cs GuardWindow.cs RenewalTask.cs
```

| 파일 | 내용 |
|---|---|
| `src/RestartGuard.cs` | 정책 값 읽기와 쓰기, 실행 인자 처리 |
| `src/GuardWindow.cs` | 창과 상태 표시 |
| `src/RenewalTask.cs` | 시작 날짜를 갱신하는 예약 작업 |
| `src/app.manifest` | 일반 권한 실행, DPI 설정 |
| `src/Guard.ico` | 아이콘 |
| `bin/재부팅차단기.exe` | 위 명령으로 빌드한 실행 파일 |

## 라이선스

MIT 라이선스로 배포합니다. 자세한 내용은 [LICENSE](LICENSE)를 보세요.

## 참고

- [Enforce update compliance with maintenance windows](https://learn.microsoft.com/en-us/windows/deployment/update/enforce-update-compliance-maintenance-windows)
- [Update Policy CSP](https://learn.microsoft.com/en-us/windows/client-management/mdm/policy-csp-update)
