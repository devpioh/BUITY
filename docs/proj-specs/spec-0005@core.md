---
id: spec-0005
uid: 6b924706-5519-4e6d-a994-c3dd74fc9b08
created: 2026-12-23
updated: 2026-12-23
---

# 최소 인터페이스와 시간 제어

[설계 인덱스](spec-0001@design-index.md) · [결정 기록](spec-0002@decision-log.md) · Q11, Q13–16, Q35, Q40, Q85

## v0.2 Core 인터페이스

```csharp
public interface IUIService
{
    Task<IUIHandle> OpenAsync<TView>(CancellationToken cancellation = default);
}

public interface IUIHandle
{
    bool IsOpen { get; }
    Task CloseAsync(CancellationToken cancellation = default);
}

public interface ITickable
{
    void Tick(float deltaSeconds);
}
```

- UIService.Register로 IUILifecycleHooks를 구현한 구체 클래스의 인스턴스를 타입별로 하나씩 등록한다. 중복 등록과 미등록 열기는 타입 이름을 포함한 InvalidOperationException으로 실패한다.
- [UILifecycle](spec-0006@lifecycle.md)이 열기에 성공하면 표시별 핸들을 반환한다. 중복 열기는 같은 핸들을 공유한다. ActiveHandleCount는 Opened 상태의 등록 수다. 실패·취소한 열기에는 핸들을 발급하지 않는다.
- 닫기 시작부터 IsOpen은 false다. 닫기 중 재호출은 같은 정리를 기다리고 완료 후에는 이전 핸들을 분리한다. 재열기에는 새 핸들을 발급한다.
- UnregisterAsync로 생명주기를 폐기하고 오류 발생 시에도 등록을 제거한다. 등록되지 않은 타입의 해제는 즉시 완료한다.
- 주입한 서비스와 같은 인스턴스를 UI.Bind로 연결할 수 있다. UI.OpenAsync는 해당 서비스로 위임하고 UI.Unbind는 일치하는 연결만 제거한다. 다른 서비스로 덮어쓰거나 연결 없이 열면 InvalidOperationException이 발생한다.
- 타입 입력, 결과 반환, 콜백 및 실제 씬 등록은 후속 작업이다.

## 구현된 수동 Tick

`Buity.Core.ManualTicker.Tick(ITickable target, float deltaSeconds)`은 대상 하나를 동기 호출한다. 대상이 null이면 `ArgumentNullException`, 음수·NaN·무한대이면 `ArgumentOutOfRangeException`을 던진다. 대상을 먼저 검사한다. 0을 포함한 유효한 초 값은 누적 없이 한 번 전달하며 대상의 예외는 그대로 전파한다.

## Unity 시간 제어 계획

Unity 연결부가 활성 작업만 한 프레임에 한 번 갱신한다. 기존 PlayerLoop 항목을 보존하고 중복 등록 및 해제를 테스트한다. 수동 테스트에서는 드라이버를 끈다. Tick은 음수와 유한하지 않은 시간을 거부한다. 역방향 탐색은 별도 평가 경로로 처리한다. 정지 중 UI와 게임 시간에 맞춘 UI의 시간 공급자를 구분한다.
