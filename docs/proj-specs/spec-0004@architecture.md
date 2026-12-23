---
id: spec-0004
uid: f4bd5008-6cfa-4a12-91a5-66be3f2ce08e
created: 2026-12-23
updated: 2026-12-23
---

# 아키텍처와 패키지 경계

[설계 인덱스](spec-0001@design-index.md) · [결정 기록](spec-0002@decision-log.md) · Q1–5, Q10–12, Q24, Q40, Q81–85

## 저장소 구성

| 경로 | 역할 |
|---|---|
| src/Packages/ | 핵심 및 선택 UPM 패키지의 제품 소스 |
| src/DotNet/ | 패키지의 순수 C# 원본을 직접 컴파일하는 빌드 프로젝트 |
| src/UnityProject/ | 로컬 패키지를 참조하는 Unity 개발 프로젝트와 uGUI 샘플 (예정) |
| tests/Unity/ | Edit Mode와 Play Mode 자동 테스트 (예정) |
| tests/DotNet/ | 동일한 순수 C# 소스에 대한 독립 테스트. 복사본을 유지하지 않는다 |
| docs/ | 결정 기록, 모듈별 목표, 검증 기준 |

핵심 패키지는 `com.devpioh.buity`로 개발한다. 최소 Unity 버전은 6000.3이다. 독립 빌드는 .NET 8과 C# 9를 사용한다. Unity 호환성은 별도 검증한다. 라이선스와 패키지별 배포 버전은 미정이다.

## 의존 방향

순수 C# 시간·보간 및 시퀀스 실행 계층은 UnityEngine, UnityEditor, uGUI와 외부 플러그인을 참조하지 않는다. 시퀀스는 작업 계약만 알고 Unity 연동부가 애니메이션을 작업으로 감싼다. UI 서비스는 기본 열기와 닫기에 선택 엔진을 요구하지 않는다. UI Toolkit은 확장 후보로 둔다.

모듈은 책임 단위다. 각 기능에 별도 패키지를 강제하지 않는다. Virtual Scroll과 Red Dot은 전체 화면 관리자 없이 사용할 수 있게 한다. 선택 의존성을 제거한 상태에서도 핵심 샘플이 컴파일되어야 한다.
