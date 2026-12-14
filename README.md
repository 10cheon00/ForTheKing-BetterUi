# For The King BetterUI

포더킹 1편의 UI 모드 개발을 위한 C# 프로젝트입니다. 현재 범위는 의존성 복원과 빌드 환경 검증까지입니다. 플러그인 진입점, UI 변경, 패치, 멀티플레이 동작은 구현하지 않았습니다.

## 처음 빌드하기

Windows 또는 Linux에서 [.NET SDK 8.0.428](https://dotnet.microsoft.com/download/dotnet/8.0)을 설치합니다. 같은 8.0.4xx 계열의 이후 패치도 사용할 수 있습니다. 저장소 루트에서 다음 명령을 실행합니다.

```sh
dotnet restore --locked-mode
dotnet build --no-restore -c Debug -p:CheckReferences=true -warnaserror
dotnet build --no-restore -c Release -warnaserror
```

첫 빌드에는 NuGet, BepInEx 패키지 서버와 raw.githubusercontent.com에 접속할 수 있어야 합니다. Steam, 게임 설치, Unity 에디터, Git 서브모듈 초기화는 필요하지 않습니다. 최초 빌드 후 IDE에서 `FtkUi.sln`을 열면 다운로드한 DLL을 참조할 수 있습니다.

- `dotnet restore --locked-mode`는 `src/FtkUi/packages.lock.json`에 기록된 NuGet 패키지 버전과 해시를 사용합니다.
- 첫 빌드는 `build/GameReferences.targets`에서 지정한 게임 참조 DLL 5개를 `.deps/ftk/`에 내려받습니다. 이후 빌드에서도 SHA-256을 확인합니다. 검증에 실패하면 해당 캐시 파일을 삭제하고 다시 빌드하세요.
- `CheckReferences=true`를 지정하면 `build/ReferenceCheck.cs`를 함께 컴파일해 게임, Unity UI, Steamworks, Photon, BepInEx, HarmonyX, MonoMod 후크 타입을 검사합니다. 게임을 실행하거나 후크를 등록하지 않습니다.
- 평소에는 `dotnet build -c Release`로 빌드합니다. 출력은 `src/FtkUi/bin/Release/net35/FtkUi.dll`입니다. 현재는 빌드를 검증하기 위한 DLL로, 게임에 설치해도 모드 기능은 없습니다.

## 의존성 구성

| 항목 | 기준 |
| --- | --- |
| 빌드 도구 | .NET SDK 8.0.428, C# 9 |
| 게임 대상 프레임워크 | .NET Framework 3.5 (`net35`), Microsoft.NETFramework.ReferenceAssemblies 1.0.3 |
| 모드 로더 API | BepInEx.Core 5.4.21, HarmonyX 2.7.0 (간접 참조) |
| 빌드 보조 도구 | BepInEx.Analyzers 1.0.8, BepInEx.PluginInfoProps 1.1.0 |
| Unity | UnityEngine.Modules 2017.2.2, 별도 UnityEngine.UI.dll |
| 게임 참조 | Assembly-CSharp.dll, Assembly-CSharp-firstpass.dll, Photon3Unity3D.dll, MMHOOK_Assembly-CSharp.dll |

게임 참조와 UI DLL의 출처는 [ftk-modding/stripped-binaries의 고정 커밋](https://github.com/ftk-modding/stripped-binaries/tree/ec7a92c272adc229f7518f405567bb1a4620f158)입니다. 해당 커밋은 2022년 3월 19일에 작성되었습니다. 게임 구현이 제거되고 멤버 접근 범위가 변경된 개발용 참조 파일이므로 실제 설치된 게임 버전과 런타임 호환성은 별도로 확인해야 합니다. 참조 DLL을 게임 폴더에 덮어쓰거나 배포물에 포함하지 마세요.

## 참고한 모드

| 프로젝트 | 확인한 구성 |
| --- | --- |
| [FTKAPI](https://github.com/ftk-modding/FTKAPI/blob/master/FTKAPI.csproj) | 공개 참조 DLL과 별도 Unity UI 참조를 사용하고 출력 폴더에 복사하지 않습니다. |
| [DebuggingCommands](https://github.com/amadare42/Ftk-Debugging-Commmands) | MMHOOK_Assembly-CSharp를 참조합니다. 실제 후크를 사용하게 되면 런타임 제공 방식도 결정해야 합니다. |
| [FTKModLib](https://github.com/lulzsun/FTKModLib/blob/main/FTKModLib/FTKModLib.csproj) | C# 9와 로컬 Steam 설치 경로를 사용합니다. 이 프로젝트는 클라우드에서도 빌드할 수 있도록 로컬 경로 의존성을 제거했습니다. |

세 프로젝트가 공통으로 사용하는 net35, BepInEx 5, Unity 2017.2.2를 기준으로 삼았습니다. 의존성을 변경할 때는 `dotnet restore --force-evaluate`로 잠금 파일을 갱신하고 변경 내역을 검토합니다. 게임 참조를 갱신할 때는 고정 커밋과 파일별 SHA-256을 함께 변경한 뒤 캐시를 비우고 위 세 명령을 다시 실행합니다.
