---
id: spec-0019
uid: 648bf283-8ef1-4d5b-a885-e1704c72f5cc
created: 2026-12-23
updated: 2026-12-23
---

# 외부 연동

[설계 인덱스](spec-0001@design-index.md) · [결정 기록](spec-0002@decision-log.md) · Q2, Q6, Q15, Q19, Q64, Q84

**요청 시 확장**

UniTask는 비동기 경계, DOTween은 연출, Addressables는 자원, SOAP는 바인딩 어댑터에서 연결한다. SOAP가 없는 프로젝트는 기본 SO를 사용한다. SOAP의 상세 API는 구현 시 결정한다.

## 동작 제안

Odin Inspector와 Newtonsoft.Json은 선택 사항이다. MagicOnion 호출은 프로젝트에 둔다. PRoll 연계는 추후 검토한다. 유료 에셋 원본은 저장소에서 제외한다. SO 카탈로그와 자동 생성 및 직접 등록을 지원한다.

## 확인 사례

플러그인이 하나도 없는 상태에서 핵심 빌드를 검증한 뒤 어댑터별로 추가·제거한다. 누락 의존성으로 핵심 어셈블리에 컴파일 오류가 발생하지 않아야 한다.
