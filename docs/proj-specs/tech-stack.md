# BUITY 기술 스택

[설계 인덱스](spec-0001@design-index.md) · [설계 결정 Q81~Q85](spec-0002@decision-log.md)

## 제품 설계 기준

- Unity 6000.3 이상과 uGUI를 기준으로 한다. UI Toolkit은 확장 후보로 둔다.
- 시간 제어, 보간, 시퀀스 실행은 Unity에 의존하지 않는 C#으로 설계한다.
- 하나의 저장소에서 핵심 UPM 패키지와 선택 패키지를 분리한다. 핵심 패키지의 개발 버전은 `com.devpioh.buity@0.2.0-pre.1`이다. [아키텍처와 패키지 경계](spec-0004@architecture.md)를 참고한다.
- UniTask, DOTween, Addressables, SOAP는 선택형 어댑터로 연결한다. 핵심 패키지는 외부 플러그인 없이 컴파일할 수 있어야 한다. 세부 정책은 [외부 연동](spec-0019@integrations.md)에 따른다.

## 검증 환경

macOS arm64에서 .NET SDK 8.0.423, C# 9로 동일한 Core 원본을 net8.0과 netstandard2.1 대상으로 빌드했다. SDK에 없는 NETStandard.Library.Ref 2.1.0은 빌드용으로만 복원한다. 테스트는 net8.0에서 실행한다. 루트 global.json은 설치된 .NET 8 SDK 중 최신 기능 대역을 선택한다. NUnit 3.14.0, NUnit3TestAdapter 4.5.0, Microsoft.NET.Test.Sdk 17.8.0은 테스트에서만 사용한다.

```sh
dotnet build src/DotNet/Buity.Core -c Release -m:1
dotnet build src/DotNet/Buity.Core -c Release -f netstandard2.1 -p:Nullable=disable -t:Rebuild --no-restore
dotnet test tests/DotNet/Buity.Core.Tests -c Release
```

Unity 개발 프로젝트는 아직 구성되지 않았다. [버전별 검증 계획](spec-0009@testing.md)은 구현 후 확인할 시나리오를 담는다.

현재 실행 가능한 문서 도구는 Python 3.10 이상의 표준 라이브러리를 사용한다. 저장소 루트에서 실행한다.

| 검증 대상 | 명령 |
| --- | --- |
| 관리 문서의 ID, UID, 발급 기록, 상태와 활성 목록 | `python3 scripts/doc-manager.py validate` |
| 문서 관리 CLI 자체 테스트 | `python3 tests/test_docs.py` |
