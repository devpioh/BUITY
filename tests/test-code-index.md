# 테스트 코드 목록

| 번호 | 검증 대상·용도 | 테스트 이름 | 테스트 파일 경로 | 실행 선택자 |
| --- | --- | --- | --- | --- |
| 1 | 문서 발급·인수인계·무결성 | DocsTest | tests/test_docs.py | python tests/test_docs.py |
| 2 | 수동 Tick 전달·경계값·예외 | ManualTickerTests | tests/DotNet/Buity.Core.Tests/ManualTickerTests.cs | dotnet test tests/DotNet/Buity.Core.Tests -c Release --filter FullyQualifiedName~ManualTickerTests |
| 3 | 정상 전환·폐기·격리 | UILifecycleTests | tests/DotNet/Buity.Core.Tests/Lifecycle/UILifecycleTests.cs | dotnet test tests/DotNet/Buity.Core.Tests -c Release --filter FullyQualifiedName~UILifecycleTests |
| 4 | 중복·취소·예약 전환 | UILifecycleTransitionTests | tests/DotNet/Buity.Core.Tests/Lifecycle/UILifecycleTransitionTests.cs | dotnet test tests/DotNet/Buity.Core.Tests -c Release --filter FullyQualifiedName~UILifecycleTransitionTests |
| 5 | 실패 복구와 예외 보존 | UILifecycleFailureTests | tests/DotNet/Buity.Core.Tests/Lifecycle/UILifecycleFailureTests.cs | dotnet test tests/DotNet/Buity.Core.Tests -c Release --filter FullyQualifiedName~UILifecycleFailureTests |
| 6 | 수명별 자원 정리 | UILifetimeTests | tests/DotNet/Buity.Core.Tests/Lifecycle/UILifetimeTests.cs | dotnet test tests/DotNet/Buity.Core.Tests -c Release --filter FullyQualifiedName~UILifetimeTests |
| 7 | 타입 등록·표시 핸들·정적 위임 | UIServiceTests | tests/DotNet/Buity.Core.Tests/Services/UIServiceTests.cs | dotnet test tests/DotNet/Buity.Core.Tests -c Release --filter FullyQualifiedName~UIServiceTests |
| 8 | 취소 콜백 오류 순서·실패 시 중복 닫기 | UIStabilityTests | tests/DotNet/Buity.Core.Tests/Lifecycle/UIStabilityTests.cs | dotnet test tests/DotNet/Buity.Core.Tests -c Release --filter FullyQualifiedName~UIStabilityTests |

현재 만들어진 테스트의 검증 대상과 실행 위치를 빠르게 확인하는 목록이다.
테스트 작성·선택·실행 및 목록 관리 기준은 `../docs/ai-rules/test-code-rule.md`를 따른다.
