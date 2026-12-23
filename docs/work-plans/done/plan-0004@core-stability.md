---
id: plan-0004
uid: c03a8007-906b-4ea2-8edc-b9eb51a17067
created: 2026-12-23
updated: 2026-12-23
status: done
---

# Core 안정성 개선 및 .NET Standard 2.1 호환성 검증

## 현재 상태

- 목표와 완료 조건: 독립 검토에서 재현된 결함 3건을 해결하고 Core의 두 빌드 대상과 기존 API를 검증한다.
- 완료한 내용: 요청별 취소 처리, 닫기 완료 시 핸들 분리, 예외 순서 보존, 다중 대상 빌드와 nullable 설정 보완.
- 다음 행동: Unity 6000.3 이상 환경에서 로컬 UPM 로드와 Play Mode 검증을 계획한다.
- 검증 결과와 남은 위험: NUnit 49개 통과. 두 대상의 Release 빌드 및 nullable 기본 비활성 호환성 빌드 경고·오류 0개. Unity와 임의 스레드 동시 호출은 검증 범위에서 제외했다.
- 관련 문서: spec-0005, spec-0006, tech-stack.md.

## 확정 결정과 근거

사용자가 권장안에 동의해 빌드용 NETStandard.Library.Ref 2.1.0을 복원하고 기존 계약 위반을 수정했다. 제품 패키지의 외부 의존성은 추가하지 않았다.

## 독립 검토 및 재검토

기준 커밋 289a827에서 발견한 R1~R3 모두 수정 후 독립 검토자가 해결을 확인했다.

- R1. 취소 통지 안에서 준비 훅이 동기 완료될 때 콜백 오류가 다음 요청으로 넘어갔다. 열기 요청이 자기 취소 통지 완료를 기다리고 오류를 수집하도록 변경했다.
- R2. 닫기나 해제 실패 이후 폐기 중에 중복 닫기가 먼저 성공했다. 핸들 분리를 최종 종료 처리로 옮겼다.
- R3. 취소 콜백 오류와 준비 훅 오류의 순서가 뒤집혔다. 첫 재검토에서 반대 순서도 재현해 훅 실패 관측 시점의 삽입 위치를 사용하고 취소 통지가 만든 집계만 풀었다.

## 상세 작업 및 검증

- macOS arm64, .NET SDK 8.0.423. 수정 전 추가한 7개 회귀 사례가 실패했고 재검토 중 추가한 역순 사례도 후속 수정 전에 실패했다. 최종 결과 기존 41개와 신규 8개 모두 통과했다.
- 로컬 캐시에서 테스트 프로젝트를 복원했다. 샌드박스에서 병렬 빌드가 멈춰 해당 프로세스를 종료하고 직렬로 검증했다. 아래 명령은 저장소 루트 기준이다.

```sh
dotnet build src/DotNet/Buity.Core -c Release --no-restore -m:1 -p:UseSharedCompilation=false -t:Rebuild
dotnet build src/DotNet/Buity.Core -c Release -f netstandard2.1 -p:Nullable=disable -t:Rebuild --no-restore -m:1 -p:UseSharedCompilation=false
dotnet test tests/DotNet/Buity.Core.Tests -c Release --no-restore -p:UseSharedCompilation=false -m:1
```
