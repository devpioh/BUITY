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
