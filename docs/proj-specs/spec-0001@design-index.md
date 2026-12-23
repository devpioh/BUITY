---
id: spec-0001
uid: fd6a53cb-2972-4e32-bdb3-d368610f0191
created: 2026-12-23
updated: 2026-12-23
---

# BUITY v0.1 설계 인덱스

[개요](../../README.md) · [결정 기록](spec-0002@decision-log.md)

결정 기록은 합의한 방향을 담는다. 본문의 타입명, 코드, 수치 예시와 세부 처리 순서는 구현 제안이다. v0.4 이후 기능은 개별 요청에 따라 범위를 정한다.

## 핵심 설계

- [기술 스택과 현재 검증 환경](tech-stack.md)
- [아키텍처와 패키지 경계](spec-0004@architecture.md)

## 버전별 구현 범위

[개발 순서와 완료 조건](spec-0003@roadmap.md)에 따라 같은 보상 팝업으로 기능을 단계별로 검증한다.

| 버전 | 보상 팝업 동작 | 관련 설계 |
| --- | --- | --- |
| v0.2 | 열기, 닫기, 다시 열기 | [최소 인터페이스와 시간 제어](spec-0005@core.md) · [UI 생명주기와 인스턴스](spec-0006@lifecycle.md) |
| v0.3 | 등장과 퇴장 연출 재생 | [애니메이션 런타임](spec-0007@animation-engine.md) |
| v0.4 | 모의 응답 대기, 결과 표시, 스킵과 취소 | [시퀀스 실행과 체크포인트](spec-0008@sequence-engine.md) |

## 요청별 선택 기능

- [애니메이션 제작 환경](spec-0010@animation-editor.md)
- [화면 이동과 입력](spec-0011@navigation.md)
- [데이터 바인딩](spec-0012@data-binding.md)
- [비동기 요청과 실패 복구](spec-0013@request.md)
- [공통 UI와 이미지](spec-0014@components.md)
- [Virtual Scroll](spec-0015@virtual-scroll.md)
- [Red Dot 동기화](spec-0016@red-dot.md)
- [외부 연동](spec-0019@integrations.md)

## 검증과 진단

- [버전별 검증 계획](spec-0009@testing.md)
- [성능과 메모리](spec-0017@performance.md)
- [진단과 명시적 검증](spec-0018@diagnostics.md)
