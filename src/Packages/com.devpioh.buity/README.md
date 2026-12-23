# BUITY Core

호출자가 경과 시간(초)을 지정해 대상 하나를 갱신한다. 자동으로 시간을 누적하거나 PlayerLoop에 등록하지 않는다.

```csharp
using Buity.Core;

public sealed class Timer : ITickable
{
    public float Elapsed { get; private set; }

    public void Tick(float deltaSeconds) => Elapsed += deltaSeconds;

    public static float Example()
    {
        var timer = new Timer();
        ManualTicker.Tick(timer, 0.25f);
        return timer.Elapsed; // 0.25
    }
}
```

0초도 한 번 전달한다. 대상이 null이면 ArgumentNullException, 시간이 음수이거나 유한하지 않으면 ArgumentOutOfRangeException이 발생한다. 대상에서 발생한 예외는 호출자가 처리한다.

Unity 6000.3 이상을 대상으로 한다. 현재 검증 범위는 .NET 8이다.

## UI 인스턴스 생명주기

화면별 동작을 `IUILifecycleHooks`로 구현하고 인스턴스마다 `UILifecycle`을 하나씩 만든다. 동기 훅은 `Task.CompletedTask`를 반환한다.

```csharp
using System.Threading.Tasks;
using Buity.Core;

public static class PopupExample
{
    public static async Task RunAsync(IUILifecycleHooks hooks)
    {
        var ui = new UILifecycle(hooks);
        try
        {
            await ui.OpenAsync();
            await ui.CloseAsync();
            await ui.OpenAsync(); // 최초 초기화는 다시 실행하지 않는다.
        }
        finally
        {
            await ui.DisposeAsync(); // 열려 있으면 닫기까지 수행한다.
        }
    }
}
```

- `OnInitializeAsync`에 전달된 수명에는 인스턴스 전체에서 쓸 자원을, `OnOpenAsync`에 전달된 수명에는 이번 표시에서만 필요한 구독을 등록한다. 예를 들어 이벤트 구독 직후 `display.OnCleanup(() => rewards.Changed -= Refresh);`를 호출한다.
- 해제 함수는 등록 역순으로 실행한다. 비동기 해제는 Task를 반환한다. 지연 응답을 적용하기 전에는 해당 표시의 `IsEnded`와 현재 `State`를 확인한다.
- 첫 호출자의 토큰만 실제 열기를 취소한다. 닫기 시작 후 취소는 정리를 중단하지 않는다. 취소에 협조하지 않는 훅도 반환될 때까지 기다린다.
- 같은 실행 컨텍스트에서 호출한다. 훅이나 해제 함수 안에서 현재 전환이 끝나야 완료되는 같은 인스턴스의 요청을 기다리면 서로 대기하게 된다.
