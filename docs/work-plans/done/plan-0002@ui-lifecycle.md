---
id: plan-0002
uid: 7abdf544-bc22-4df8-8ce1-a8501f5e8346
created: 2026-12-23
updated: 2026-12-23
status: done
---

# 순수 C# UI 생명주기 및 상태 전환 구현

## 현재 상태

- 목표와 완료 조건: Unity 없이 UI 인스턴스 하나의 초기화·열기·닫기·재열기·폐기와 실패 복구를 검증한다.
- 완료한 내용: Buity.Core의 UILifecycle, UILifecycleState, IUILifecycleHooks, UILifetime 구현 및 NUnit 테스트와 명세 갱신.
- 다음 행동: 후속 작업에서 UI 서비스 및 핸들의 범위와 등록 정책을 정한다.
- 검증 결과와 남은 위험: Release 빌드 오류·경고 0개, NUnit 33개 통과. 활성 핸들 수와 Unity Play Mode는 미검증이다.
- 관련 문서: spec-0005, spec-0006, spec-0009, tests/test-code-index.md.

## 확정 결정과 근거

2026-12-23 사용자 설계 인터뷰 Q1~15에서 읽기 전용 7개 상태, 첫 열기 시 초기화, 화면별 훅 주입, 두 수명의 정리 등록, 요청 병합과 취소 및 실패 정책을 결정했다. 상세 계약은 spec-0006에 기록했다. 동일 실행 컨텍스트에서 동작하며 임의 스레드 간 동시 호출은 지원하지 않는다.

## 상세 작업 및 검증

- macOS arm64, .NET 8, C# 9. 기존 복원 캐시를 사용해 `dotnet build src/DotNet/Buity.Core -c Release --no-restore -p:UseSharedCompilation=false` 성공.
- 샌드박스에서 VSTest의 로컬 소켓 바인딩이 거부되어 승인 후 `dotnet test tests/DotNet/Buity.Core.Tests -c Release --no-restore -p:UseSharedCompilation=false` 실행. 생명주기 22개, 기존 Tick 11개 통과, 건너뜀 0개.
- 열기 → 중복 닫기 → 재열기 → 닫기 → 폐기에서 초기화 1회, 열기와 닫기 각 2회, 표시 해제 2회, 최종 해제 1회를 확인했다. 준비 실패 후 초기화 없이 재시도했고 정리 실패 시 잔여 자원을 해제한 뒤 재열기를 차단했다.
- TaskCompletionSource로 요청 순서를 제어해 전환 중 취소와 예약을 검증했다. 외부 제품 의존성 추가 없이 기존 프로젝트를 사용했다.
