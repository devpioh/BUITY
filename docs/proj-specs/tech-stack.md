# BUITY 기술 스택

[설계 인덱스](spec-0001@design-index.md) · [설계 결정 Q81~Q85](spec-0002@decision-log.md)

## 제품 설계 기준

- Unity 6000.3 이상과 uGUI를 기준으로 한다. UI Toolkit은 확장 후보로 둔다.
- 시간 제어, 보간, 시퀀스 실행은 Unity에 의존하지 않는 C#으로 설계한다. .NET SDK 버전과 C# 문법 범위는 첫 빌드에서 검증한다.
- 하나의 저장소에서 핵심 UPM 패키지와 선택 패키지를 분리한다. 패키지 ID와 배포 버전은 미정이다. [아키텍처와 패키지 경계](spec-0004@architecture.md)를 참고한다.
- UniTask, DOTween, Addressables, SOAP는 선택형 어댑터로 연결한다. 핵심 패키지는 외부 플러그인 없이 컴파일할 수 있어야 한다. 세부 정책은 [외부 연동](spec-0019@integrations.md)에 따른다.

## 검증 환경

Unity 개발 프로젝트와 독립 .NET 테스트 프로젝트는 아직 구성되지 않았다. 제품 빌드, 테스트, 정적 분석, 포맷 검사 명령은 미정이다. [버전별 검증 계획](spec-0009@testing.md)은 구현 후 확인할 시나리오를 담는다.

현재 실행 가능한 문서 도구는 Python 3.10 이상의 표준 라이브러리를 사용한다. 저장소 루트에서 실행한다.

| 검증 대상 | 명령 |
| --- | --- |
| 관리 문서의 ID, UID, 발급 기록, 상태와 활성 목록 | `python3 scripts/doc-manager.py validate` |
| 문서 관리 CLI 자체 테스트 | `python3 tests/test_docs.py` |
