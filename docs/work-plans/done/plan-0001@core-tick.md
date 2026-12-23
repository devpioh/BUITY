---
id: plan-0001
uid: 6737db4d-2264-494b-ab50-4321313fbe06
created: 2026-12-23
updated: 2026-12-23
status: done
---

# BUITY v0.2 개발 기반 구축 및 수동 Tick 구현

## 현재 상태

- 목표와 완료 조건: UPM 원본을 독립 .NET 8 프로젝트로 빌드하고 단일 대상 수동 Tick 계약을 검증한다.
- 완료한 내용: 패키지와 독립 빌드 및 테스트 프로젝트 구성, 수동 Tick 구현, 문서 및 테스트 목록 갱신.
- 다음 행동: 후속 작업에서 순수 C# UI 생명주기와 예외 정리를 검증한다.
- 검증 결과와 남은 위험: .NET 검증 완료. netstandard2.1 참조 팩과 Unity Editor가 없어 Unity 패키지 로드, PlayerLoop 및 팝업 동작은 미검증이다. v0.2 전체는 진행 중이다.
- 관련 문서: spec-0004, spec-0005, spec-0009.

## 확정 결정과 근거

2026-12-23 사용자가 개발 프로젝트는 src/, 자동 테스트는 tests/에 배치하고 단일 대상 전달 및 net8.0 검증으로 이번 작업을 종료하도록 승인했다. 테스트 전용 NUnit 3.14.0, NUnit3TestAdapter 4.5.0, Microsoft.NET.Test.Sdk 17.8.0 추가도 승인했다.

## 상세 작업 및 검증

- macOS arm64에서 기본 SDK 11의 로컬 복원은 참조 팩 불일치로 실패했다. global.json으로 SDK 8.0.423을 선택하고 `dotnet restore tests/DotNet/Buity.Core.Tests --source "$HOME/.nuget/packages"`로 복원했다.
- `dotnet build src/DotNet/Buity.Core -c Release --no-restore` 결과 경고와 오류 각 0개.
- `dotnet test tests/DotNet/Buity.Core.Tests -c Release --no-restore`에서 테스트 빌드 후 샌드박스가 VSTest 소켓을 차단했다. 승인 후 같은 빌드로 `dotnet test tests/DotNet/Buity.Core.Tests -c Release --no-build`를 실행해 11개 모두 통과했다.
- 0초와 양수는 한 번 전달됐고 0.3초와 0.1초는 순서대로 전달됐다. 음수와 비유한 값은 호출 없이 거부됐다. null 대상 검사 순서, 원본 예외 전파, 대상 격리도 기대와 일치했다.
- 문서 도구 테스트 3개 통과. 패키지 JSON과 asmdef, 제품 의존성 및 원본 위치, 문서 링크, Git 제외 규칙을 확인했다.
