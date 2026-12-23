---
id: spec-0005
uid: 6b924706-5519-4e6d-a994-c3dd74fc9b08
created: 2026-12-23
updated: 2026-12-23
---

# 최소 인터페이스와 시간 제어

[설계 인덱스](spec-0001@design-index.md) · [결정 기록](spec-0002@decision-log.md) · Q11, Q13–16, Q35, Q40, Q85

## v0.2 인터페이스 초안

```csharp
public interface IUIService
{
    Task<IUIHandle> OpenAsync<TView>(CancellationToken cancellation);
}

public interface IUIHandle
{
    bool IsOpen { get; }
    Task CloseAsync(CancellationToken cancellation);
}

public interface ITickable
{
    void Tick(float deltaSeconds);
}
```

IUIService와 IUIHandle은 후속 구현 제안이다. 인스턴스 하나의 전환은 [UILifecycle](spec-0006@lifecycle.md)에서 처리한다. 첫 호출은 씬에 등록된 한 가지 팝업을 사용한다. 열기 완료 시 핸들을 돌려주고 닫기 완료 시 비활성 상태를 보장한다. 취소한 열기는 핸들을 공개하지 않고 획득한 자원을 정리한다. 닫기 시작 이후 취소되어도 정리 절차를 끝낸다. 미등록 타입은 타입 이름과 함께 실패시킨다.

서비스를 주입할 수 있게 하고 정적 UI 접근은 같은 인스턴스에 위임한다. 테스트 종료 시 등록을 제거한다. 이후 타입 입력, 결과 반환 및 콜백을 한 실행 경로 위에 추가한다. 빈 인터페이스를 미리 양산하지 않는다.

## 구현된 수동 Tick

`Buity.Core.ManualTicker.Tick(ITickable target, float deltaSeconds)`은 대상 하나를 동기 호출한다. 대상이 null이면 `ArgumentNullException`, 음수·NaN·무한대이면 `ArgumentOutOfRangeException`을 던진다. 대상을 먼저 검사한다. 0을 포함한 유효한 초 값은 누적 없이 한 번 전달하며 대상의 예외는 그대로 전파한다.

## Unity 시간 제어 계획

Unity 연결부가 활성 작업만 한 프레임에 한 번 갱신한다. 기존 PlayerLoop 항목을 보존하고 중복 등록 및 해제를 테스트한다. 수동 테스트에서는 드라이버를 끈다. Tick은 음수와 유한하지 않은 시간을 거부한다. 역방향 탐색은 별도 평가 경로로 처리한다. 정지 중 UI와 게임 시간에 맞춘 UI의 시간 공급자를 구분한다.
