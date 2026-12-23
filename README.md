# BUITY · Base UI Library

BUITY는 Unity 6000.3 이상에서 uGUI 화면의 생명주기와 애니메이션, 실행 순서를 관리하기 위한 라이브러리다. 현재 **v0.2 개발 중**이며 [수동 Tick](src/Packages/com.devpioh.buity/README.md)과 [순수 C# UI 생명주기](docs/proj-specs/spec-0006@lifecycle.md), [UI 서비스와 핸들](docs/proj-specs/spec-0005@core.md)을 .NET 8에서 검증했다. Unity 패키지 로드와 팝업 샘플 검증은 남아 있다.

## 처음 읽는 순서

1. [설계 인덱스](docs/proj-specs/spec-0001@design-index.md)에서 관심 있는 기능을 찾는다.
2. [로드맵](docs/proj-specs/spec-0003@roadmap.md)과 [검증 계획](docs/proj-specs/spec-0009@testing.md)에서 버전별 목표와 완료 조건을 확인한다.
3. 각 문서 상단의 Q 번호로 [85개 설계 결정](docs/proj-specs/spec-0002@decision-log.md)에서 합의한 내용을 확인한다.

첫 검증 사례는 이미 씬에 배치된 보상 팝업이다. v0.2에서 열고 닫고, v0.3에서 등장과 퇴장을 직접 재생하고, v0.4에서 대기와 스킵이 포함된 순서를 실행한다. 이후 기능은 요청이 있을 때 선택한다.

## 저장소 구성

| 경로 | 현재 용도 |
| --- | --- |
| [docs/proj-specs/](docs/proj-specs/) | 설계 문서와 [기술 스택](docs/proj-specs/tech-stack.md) |
| [docs/work-plans/](docs/work-plans/plan-index.md) | 활성 작업 목록과 작업별 이력 |
| [docs/work-note/](docs/work-note/), [docs/work-tech/](docs/work-tech/), [docs/work-review/](docs/work-review/) | 조사와 제안, 기술 검토, 리뷰 기록 |
| [docs/ai-rules/](docs/ai-rules/) | [AGENTS.md](AGENTS.md)에서 참조하는 작업 규칙 |
| `src/` | UPM 패키지 원본과 독립 .NET 빌드 프로젝트 |
| [scripts/](scripts/), [tests/](tests/test-code-index.md) | 문서 관리 도구와 .NET 및 문서 자동 테스트 |

Unity 개발 프로젝트와 UPM 패키지의 배치는 [아키텍처 구성안](docs/proj-specs/spec-0004@architecture.md)을 참고한다.

## Core 빌드와 테스트

.NET 8 SDK를 설치하고 저장소 루트에서 실행한다. Core는 net8.0과 netstandard2.1로 빌드하고 NUnit은 net8.0에서 실행한다. 첫 실행에는 테스트 패키지와 SDK에 없는 참조 팩을 복원한다.

```sh
dotnet build src/DotNet/Buity.Core -c Release
dotnet test tests/DotNet/Buity.Core.Tests -c Release
```

## 문서 조회와 검증

Python 3.10 이상에서 저장소 루트를 기준으로 실행한다.

```sh
python3 scripts/doc-manager.py summary spec-0001
python3 scripts/doc-manager.py validate
python3 tests/test_docs.py
```

첫 명령은 설계 인덱스의 도입부를 보여 준다. 두 번째는 문서 메타데이터와 활성 목록을 검사하고, 세 번째는 임시 공간에서 관리 도구를 테스트한다. Markdown 링크는 별도로 확인한다. 문서 발급과 상태 변경 방법은 [문서 관리 CLI](docs/ai-rules/doc-gen-cli-rule.md)에 정리되어 있다.
