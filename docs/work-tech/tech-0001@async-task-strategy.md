---
id: tech-0001
uid: 7ff182ed-856c-4669-9e01-f87a0e0155db
created: 2026-12-24
updated: 2026-12-24
---

# BUITY 비동기 처리 설계와 Task·ValueTask 선택 기준

> 작성: Codex · 2026-12-24 · BUITY v0.2 Core의 비동기 처리 방식 검토 및 후속 API 설계 제안

## 핵심 요약

**현재 UI 생명주기의 공개 API는 `Task`로 유지하고, 이미 열린 UI에 대한 반복 요청부터 최적화하는 것을 권장한다.** .NET 8에서 이미 열린 UI를 다시 요청하면 호출당 72 B가 할당됐다. 반면 열기 진행 중 취소 토큰 없이 같은 작업을 기다릴 때는 0 B였다. 이 차이는 완료된 열기 작업을 재사용할 근거가 된다.

새 API에는 호출 빈도, 동기 완료 비율, 결과를 기다리는 호출자 수를 기준으로 반환 타입을 선택한다. 단일 호출자가 즉시 소비하는 자원 캐시 조회나 시퀀스 단계는 `ValueTask` 후보로 둔다. 프레임별 보간과 갱신은 동기 `Tick`으로 처리한다.

이 문서는 기술 검토와 제안을 담는다. 현재 공개 계약은 [Core 인터페이스](../proj-specs/spec-0005@core.md)와 [UI 생명주기 명세](../proj-specs/spec-0006@lifecycle.md)를 따른다.

## 개념과 전제

- **동기 완료**는 호출 시점에 결과가 준비되어 호출자가 대기 없이 진행할 수 있는 경우다. 결과가 없는 성공은 `Task.CompletedTask`로 표현할 수 있다. 결과가 있는 경우 `Task.FromResult<T>`의 재사용 여부는 런타임과 결과값에 따라 달라진다.
- **비동기 대기**가 발생하면 컴파일러가 생성한 상태 머신은 재개에 필요한 상태를 보존한다. `async ValueTask`도 대기 과정에서 힙 할당이 발생할 수 있다. 반환 타입만 변경해도 기존 `TaskCompletionSource`와 취소 등록의 비용은 남는다.
- **결과 보관 방식**이 소비 규칙에 영향을 준다. `ValueTask<T>`는 결과값, 기존 `Task<T>` 또는 `IValueTaskSource<T>`를 담을 수 있다. 재사용 가능한 소스는 소비 후 풀로 돌아갈 수 있으므로 호출자는 반환된 값을 한 번만 소비하는 것을 기본으로 한다. 여러 번 기다리거나 `Task.WhenAll`에 전달할 때는 최초 소비 전에 `AsTask()`를 한 번 호출하고 변환한 작업을 공유한다. 이때 새 할당이 생길 수 있다.

## 외부 라이브러리의 구현 방식

세 라이브러리는 서로 다른 방식으로 할당을 줄인다. C#의 `await` 문법을 지원하는 타입이 모두 .NET의 `ValueTask`를 내부 표현으로 쓰는 것은 아니다.

| 구현 | 비용을 줄이는 방식 | BUITY에서 고려할 점 |
|---|---|---|
| [UniTask](https://github.com/Cysharp/UniTask/blob/master/src/UniTask/Assets/Plugins/UniTask/Runtime/UniTask.cs) | 자체 구조체와 메서드 빌더, `IUniTaskSource` 및 토큰을 사용한다. [PlayerLoop와 풀링](https://github.com/Cysharp/UniTask)을 지원한다. | Unity 실행 시점과 소스 수명까지 관리한다. 선택형 어댑터에서 변환 비용과 소비 규칙을 확인한다. |
| [MagicOnion UnaryResult](https://github.com/Cysharp/MagicOnion/blob/main/src/MagicOnion.Abstractions/UnaryResult.cs) | `UnaryResult<T>` 구조체에 즉시 결과 또는 응답 작업을 보관한다. [StreamingHub](https://cysharp.github.io/MagicOnion/streaminghub/getting-started)는 `Task`와 `ValueTask` 계열을 모두 지원한다. | API의 역할에 따라 반환 타입을 달리한 사례다. RPC 구현은 프로젝트 측에서 담당한다. |
| [Unity 6000.3 Awaitable](https://docs.unity.com/en-us/engine/6000.3/manual/scripting/programming-distribute-work-threads/async-await-support/async-awaitable-introduction) | 클래스 인스턴스를 풀에서 재사용한다. 같은 인스턴스를 두 번 기다리면 동작이 보장되지 않는다. | 완료 시 후속 코드가 동기 실행될 수 있다. Unity 연결부에서 재진입과 실행 프레임을 확인한다. |

## 선택지와 장단점

| 선택지 | 장점 | 주의점 | 적합한 조건 |
|---|---|---|---|
| `Task`, `Task<T>` | 여러 호출자가 같은 작업을 기다리고 조합할 수 있다. | 반복해서 새 완료 작업을 만들면 할당이 누적된다. | 중복 요청, 병렬 합류, 결과 공유 |
| `ValueTask<T>` | 동기 성공 시 결과를 직접 반환할 수 있다. | 구조체 복사와 호출자 상태 머신 크기가 증가할 수 있다. | 호출이 잦고 동기 성공 비율이 높으며 한 번만 소비하는 조회 |
| `ValueTask` | `default`로 즉시 성공을 표현하고 재사용 소스도 연결할 수 있다. | `Task.CompletedTask`도 재사용되므로 동기 성공만으로는 이득이 불분명하다. | 단일 소비를 보장하고 측정으로 이점이 확인된 단계 |
| 동기 `Tick` | 매 프레임 대기 객체를 만들 필요가 없다. | 진행 상태와 종료 조건을 엔진이 관리한다. | 시간 누적, 보간, 프레임별 평가 |

## 현재 Core의 동작과 측정 결과

[UIService](../../src/Packages/com.devpioh.buity/Runtime/Core/Services/UIService.cs)는 등록된 뷰의 [UILifecycle](../../src/Packages/com.devpioh.buity/Runtime/Core/Lifecycle/UILifecycle.cs)에 열기를 위임한다. `OpenHandleAsync`는 열기 진행 중에는 기존 요청에 합류하지만, 이미 열린 상태에서는 `Task.FromResult<IUIHandle>(handle!)`을 호출한다. 후속 호출자가 취소 토큰을 제공하면 `WaitForCallerAsync`가 원래 작업과 해당 호출자의 취소를 따로 관찰한다.

### 측정 조건과 재현 방법

기준 커밋은 `9d8c300`이다. macOS ARM64, .NET SDK 8.0.423, 런타임 8.0.29에서 Release 빌드를 사용했다.

1. 저장소 루트에서 `dotnet build src/DotNet/Buity.Core -c Release -f net8.0 -m:1`을 실행한다. `dotnet fsi --optimize+`에서 빌드한 `Buity.Core.dll`을 참조한다.
2. 모든 훅이 `Task.CompletedTask`를 반환하는 팝업을 `UIService`에 등록하고 한 번 연다. 기본 취소 토큰을 사용한다. 열기 진행 중 합류 측정은 별도 인스턴스에서 `OnOpenAsync`가 미완료 `TaskCompletionSource<bool>.Task`를 반환하도록 한다.
3. 표의 각 연산을 10,000회 워밍업한다. 같은 스레드에서 100,000회 반복 전후의 `GC.GetAllocatedBytesForCurrentThread()` 차이를 반복 수로 나눈다. 세 번 측정하고 마지막 결과는 측정 구간 밖에서 `GC.KeepAlive`로 유지한다.
4. 완료된 작업은 `GetAwaiter().GetResult()`로 결과를 읽는다. 진행 중 합류는 반환된 작업만 받아 두고 측정 종료 후 원래 열기를 완료한다. 닫기와 재열기는 매회 새로 얻은 핸들을 다음 닫기에 사용한다.

| 구분 | 반복 연산 | 1회당 할당량 · 3회 동일 |
|---|---|---:|
| 실제 Core | 이미 열린 팝업의 `OpenAsync` 호출과 결과 읽기 | 72 B |
| 실제 Core | 진행 중인 열기에 취소 토큰 없이 합류 | 0 B |
| 실제 Core | 핸들 닫기와 재열기 한 쌍 | 560 B |
| 반환 방식 단독 비교 | `Task.FromResult<IUIHandle>(handle)` 생성과 결과 읽기 | 72 B |
| 반환 방식 단독 비교 | 최초 열기에서 받은 완료 작업의 결과 읽기 | 0 B |
| 반환 방식 단독 비교 | `new ValueTask<IUIHandle>(handle)` 생성과 결과 읽기 | 0 B |

단독 비교는 반환 방식의 비용을 분리한 실험이다. **완료 작업을 재사용하도록 수정한 Core의 할당량은 아직 측정하지 않았다.** 560 B에는 새 표시 수명, 핸들, 요청과 취소 처리 등도 포함된다. 이 수치 전체를 반환 타입 변경으로 절감할 수 있다고 해석하면 안 된다.

## 프로젝트 적용 제안

### UI 생명주기

열기 성공 시 기존 `request.Result.Task`를 현재 표시 수명 동안 보관하고, 이미 열렸을 때만 재사용하는 방안을 먼저 비교한다. 닫기나 폐기로 전환하면 이전 결과를 다시 반환하지 않도록 참조를 해제한다. 실패하거나 취소된 요청은 저장하지 않는다. 아래는 기존 취소와 폐기 검사를 통과한 뒤의 분기 예시다.

```csharp
// OpenCoreAsync의 성공 분기에서 핸들을 생성한 직후
openedTask = request.Result.Task;
request.Result.SetResult(handle);
```

```csharp
// OpenHandleAsync에서 취소 및 폐기 검사 직후
if (closing == null && State == UILifecycleState.Opened)
    return openedTask!;
```

중복 닫기와 폐기는 기존 공유 작업을 유지한다. 훅과 정리 콜백도 동기 성공에 `Task.CompletedTask`를 쓸 수 있으므로 일괄 전환의 우선순위가 낮다.

### 자원 조회와 시퀀스

캐시 적중률이 높은 조회에서는 결과를 직접 반환하고, 캐시 누락 시 이미 존재하는 로드 작업을 감쌀 수 있다. 아래 예시는 호출자가 한 번만 기다리는 내부 API를 가정한다.

```csharp
ValueTask<Resource> GetAsync(string key)
{
    if (cache.TryGetValue(key, out var resource))
        return new ValueTask<Resource>(resource);

    return new ValueTask<Resource>(LoadAsync(key));
}
```

[시퀀스 실행](../proj-specs/spec-0008@sequence-engine.md)에서 단계별 실행 결과를 한 번만 기다린다면 `ValueTask`를 비교 후보로 둔다. 병렬 그룹은 실패 시 나머지 작업의 취소와 종료까지 관찰해야 한다. 이 과정에서 매번 `AsTask()`가 필요하면 처음부터 `Task`를 반환하는 경우와 그룹 전체의 비용을 비교한다.

### Unity 연동과 자체 타입

[선택형 연동 정책](../proj-specs/spec-0019@integrations.md)에 따라 UniTask는 어댑터에서 연결하고 Unity `Awaitable`은 Unity 의존 영역에 한정하는 방안을 권장한다. 자체 `BuityTask`는 표준 타입과 기존 어댑터로 해결하기 어려운 병목이 재현될 때 재검토한다. 자체 빌더와 풀을 관리하려면 소스 반환 시점, 이전 사용 세대의 접근 차단, 취소와 예외 전파, IL2CPP 호환성을 함께 검증해야 한다.

## 적용 시 확인할 사항

- [서비스 테스트](../../tests/DotNet/Buity.Core.Tests/Services/UIServiceTests.cs)와 [상태 전환 테스트](../../tests/DotNet/Buity.Core.Tests/Lifecycle/UILifecycleTransitionTests.cs)를 기준으로 중복 열기의 핸들 공유, 재열기의 새 핸들 발급, 중복 닫기와 폐기의 완료 시점을 확인한다.
- 최초 요청 취소와 후속 대기 취소를 분리한다. 취소 콜백이 훅을 즉시 재개해도 정리와 오류 수집이 끝난 뒤 작업이 완료되는지 확인한다.
- 공개 반환 타입 변경 전에는 인터페이스 구현체, 작업을 저장하는 호출자, `WhenAll` 및 `WhenAny` 사용처를 확인한다. 이미 반환한 `ValueTask`를 여러 호출자가 복사해 기다리지 않도록 한다.
- [성능 목표](../proj-specs/spec-0017@performance.md)의 워밍업 후 정상 재생 GC Alloc 0 B와 화면 전환 시 일회성 할당을 분리한다. 동일 기기에서 변경 전후의 호출 빈도, 동기 완료 비율, GC Alloc과 CPU P95/P99를 비교한다.

## 아직 확인하지 못한 내용

Unity Mono 및 IL2CPP에서의 할당량과 CPU 시간, 실제 비동기 훅이 중단·재개되는 비용, 취소 가능한 후속 요청의 비용은 측정하지 않았다. 현재 수치는 .NET 8의 호출 스레드에 한정된다. 시퀀스와 자원 조회 예시는 향후 설계 후보이며 실제 사용 빈도와 성능 개선 폭은 미확인이다.

## 참고 자료

- [Microsoft .NET Standard 2.1 ValueTask<TResult> 사용 지침](https://learn.microsoft.com/en-us/dotnet/api/system.threading.tasks.valuetask-1?view=netstandard-2.1)
- [Unity 6000.3 Awaitable 완료와 후속 실행](https://docs.unity.com/en-us/engine/6000.3/manual/scripting/programming-distribute-work-threads/async-await-support/async-awaitable-continuations)
- [BUITY 기술 스택과 검증 환경](../proj-specs/tech-stack.md) · [설계 결정 Q71 및 Q84](../proj-specs/spec-0002@decision-log.md)
