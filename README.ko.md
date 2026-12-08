# 재부팅 차단기

[English](README.md)

- 장시간 학습, 시뮬레이션 중 Windows 업데이트 자동 재부팅을 막는 프로그램
- 업데이트 다운로드와 설치는 그대로 진행, 자동 재부팅만 보류
- 설치 없이 실행 파일 하나로 동작
- Windows 표시 언어가 한국어면 한국어, 그 밖에는 영어로 표시

## 화면과 버튼

### 버튼

- [재부팅 차단]
  - 자동 재부팅 차단을 켬
  - 누르면 UAC 관리자 승인 창 표시
  - 유지 관리 기간 정책 기록, 날짜 갱신 예약 작업 등록
  - "차단 설정 확인 필요" 상태에서 누르면 정책과 예약 작업 복구
  - 차단이 정상으로 켜져 있거나 충돌 상태면 비활성화
- [차단 해제]
  - 차단을 끄고 Windows 기본 동작으로 복귀
  - 이 프로그램이 쓴 정책 값과 예약 작업만 삭제
  - 지울 설정이 없으면 비활성화

### 상태 표시

| 표시 | 뜻 |
|---|---|
| 장치 차단 설정 켜짐 | 차단 적용 중 |
| 장치 차단 설정 꺼짐 | 차단하지 않음 |
| 차단 설정 확인 필요 | 정책이나 예약 작업 일부만 남음. [재부팅 차단]으로 복구 |
| 다른 정책 또는 작업과 충돌 | 다른 유지 관리 기간 정책이나 같은 이름의 예약 작업이 있음 |
| 이전 차단 설정 사용 중 | 이전 버전 설정이 남아 있음. [재부팅 차단]으로 전환 |

- 상태는 15초마다, 그리고 창이 활성화될 때마다 다시 읽음
- 창 아래쪽 안내문에 재부팅 대기 중인 업데이트가 있으면 한 줄 추가 표시

## 요구 사항

- Windows 11 24H2 이상, 2026년 2월 보안 업데이트(KB5077181, 빌드 26100.7840) 이후
- Pro, Enterprise, Education, IoT Enterprise 에디션 (Home 미지원)
- 켜고 끌 때 관리자 승인 필요
- Intune 같은 MDM으로 Windows 업데이트 정책을 관리하는 PC는 미지원

## 사용법

1. `bin/RestartGuard.exe` 내려받아 실행
2. [재부팅 차단] 클릭, UAC 승인, "장치 차단 설정 켜짐" 확인
3. 작업이 끝나면 직접 재부팅해 대기 중인 업데이트 마무리
4. 차단이 더 필요 없으면 [차단 해제] 클릭

- 프로그램 삭제 전 [차단 해제] 먼저 실행
- 실행 파일만 지우면 정책 값과 예약 작업이 남음

## 동작 방식

- Windows 11 유지 관리 기간(maintenance window) 정책 사용
- 재부팅만 기간에 묶음 (`MaintenanceWindowUpdateActions` = 3)
- 기간은 어제 00:00부터 2시간, 반복 없음
  - 이미 지난 기간이라 자동 재부팅할 시간이 남지 않음
  - 오늘 날짜를 쓰면 00:00~02:00 사이에 켤 때 기간 안에 들어가므로 어제 날짜 사용
- 90일보다 오래된 한 번짜리 기간은 Windows가 무시하므로 예약 작업으로 매일 날짜 갱신
  - 작업 이름 `LocalRestartGuard-RenewWindow-v3`, SYSTEM 계정으로 실행
  - 매일 03:00와 부팅 시 실행, 시작 날짜를 어제로 다시 씀
  - System32의 Windows PowerShell에 고정 명령 전달
  - 사용자가 바꿀 수 있는 위치의 실행 파일은 실행하지 않음
- 레지스트리 변경은 트랜잭션(KTM)으로 처리, 실패하면 아무 값도 바뀌지 않음
- 다른 관리자가 설정한 유지 관리 기간은 건드리지 않고 충돌로 표시
- 이전 버전 값(사용 시간, `NoAutoRebootWithLoggedOnUsers`)이 남아 있으면 정리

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

## 막지 못하는 경우

- 기한(deadline) 정책이 있는 PC에서 기한이 지난 업데이트
- 차단을 켜기 전에 이미 시작된 재시작 절차
- 사용자가 직접 고른 재시작

## 빌드

- Windows에서 `build.cmd` 실행
- .NET Framework 4.x에 들어 있는 `csc.exe` 사용
- 결과물은 `bin\RestartGuard.exe`

| 파일 | 내용 |
|---|---|
| `src/RestartGuard.cs` | 정책 값 읽기와 쓰기, 실행 인자 처리 |
| `src/GuardWindow.cs` | 창과 상태 표시 |
| `src/RenewalTask.cs` | 시작 날짜를 갱신하는 예약 작업 |
| `src/Strings.cs` | 한국어와 영어 화면 문구 |
| `src/app.manifest` | 일반 권한 실행, DPI 설정 |
| `src/Guard.ico` | 아이콘 |
| `bin/RestartGuard.exe` | 실행 파일 |

## 라이선스

- MIT ([LICENSE](LICENSE))

## 참고

- [Enforce update compliance with maintenance windows](https://learn.microsoft.com/en-us/windows/deployment/update/enforce-update-compliance-maintenance-windows)
- [Update Policy CSP](https://learn.microsoft.com/en-us/windows/client-management/mdm/policy-csp-update)
