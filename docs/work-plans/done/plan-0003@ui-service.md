---
id: plan-0003
uid: 9422eda6-349b-4a0a-97d6-21d76907f4ff
created: 2026-12-23
updated: 2026-12-23
status: done
---

# UI 서비스와 표시별 핸들 및 인스턴스 등록 관리

## 현재 상태

- 목표와 완료 조건: 등록한 화면을 타입으로 열고 표시별 핸들로 닫는다. 준비 실패 시 활성 핸들 0개, 획득 자원 해제 1회를 검증한다.
- 완료한 내용: 직접 등록과 해제, 주입형 서비스 및 정적 위임, 재열기 후 이전 핸들 격리.
- 다음 행동: Unity 6000.3 이상 환경에서 로컬 UPM 연결과 실제 보상 팝업 및 PlayerLoop 검증 범위를 정한다.
- 검증 결과와 남은 위험: .NET 8 Release 빌드 경고·오류 0개, NUnit 41개 통과. Unity와 netstandard2.1은 미검증이다.
- 관련 명세: spec-0005, spec-0006, spec-0009.

## 확정 결정과 근거

Q11과 Q19의 최소 구현으로 구체 타입당 인스턴스 하나를 직접 등록한다. 열기 성공 시에만 핸들을 생성하고 표시 정리 후 연결을 끊는다. 재열기 시 이전 핸들이 새 표시를 조작하지 못한다. 풀과 카탈로그는 제외했다.

## 상세 작업 및 검증

- macOS arm64, SDK 8.0.423. 기존 복원 캐시를 사용해 `dotnet build src/DotNet/Buity.Core -c Release --no-restore -p:UseSharedCompilation=false` 성공.
- `dotnet test tests/DotNet/Buity.Core.Tests -c Release --no-restore -p:UseSharedCompilation=false`에서 서비스 8개와 기존 33개 모두 통과했다. 중복 열기, 닫기 중 예약 취소, 실패·취소 시 미발급, 등록 해제와 교체, 정적 위임을 확인했다. 준비 실패 시 활성 핸들 0개, 표시 자원 해제 1회를 관측했다.
