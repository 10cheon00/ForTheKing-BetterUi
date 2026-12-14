# For The King BetterUI

포더킹 1편의 UI 모드 개발을 위한 C# 프로젝트입니다. 현재 범위는 의존성 복원과 빌드 환경 검증까지입니다. 플러그인 진입점, UI 변경, 패치, 멀티플레이 동작은 구현하지 않았습니다.

## Feature

아래는 **개발 예정인 UI 기능**입니다. 플레이어가 다음 행동을 미리 계획할 수 있도록 정보를 보여 주되, 아이템 사용이나 거래 등은 기존 게임에서 허용하는 시점에만 가능합니다.

### 주요 기능

| 요구사항 | 기능 | 동작 |
| --- | --- | --- |
| 1, 3 | 던전 인벤토리 열람 | 다른 플레이어의 턴이나 다음 방으로 넘어가기 위해 **준비 완료**를 누른 뒤에도 내 무기와 소지품을 확인할 수 있습니다. 읽기 전용으로 열리며, 준비 상태를 유지한 채 아이템 설명을 볼 수 있습니다. |
| 2 | 상태이상 발동·해제 예고 | 상태이상 이름 옆에 남은 턴과 결과를 함께 표시합니다. 예를 들어 **죽음 표시 · 2턴 후 사망**과 **중독 · 3턴 후 해제**를 구분합니다. |
| 4 | 파티원 위치 표시 | 평지에서도 캐릭터 머리 위에 이름과 위치 아이콘을 표시합니다. 내 캐릭터에는 ‘나’를 붙이고 같은 타일에 있는 파티원의 이름은 한곳에 모아 표시합니다. |
| 5 | 낮과 밤 전환 예고 | 타임라인에 **2라운드 후 밤** 또는 **1라운드 후 낮**처럼 다음 전환까지 남은 시간을 표시합니다. 파티원 전체가 한 번씩 턴을 마치면 한 라운드가 지납니다. |
| 7 | 방문한 상점 바로 열기 | 이미 방문한 마을·성·항구를 클릭하면 `Shift` 키를 누르지 않고도 판매 목록을 볼 수 있습니다. 다른 플레이어의 턴이나 원격 열람 중에는 거래할 수 없습니다. |
| 8 | 패시브 스킬 툴팁 | 캐릭터 능력치 창에서 ‘격려’나 ‘전투 고취’에 마우스를 올리면 발동 조건과 효과를 보여 줍니다. 캐릭터 고유 스킬인지, 어떤 장비로 얻은 스킬인지도 표시합니다. |
| 9 | 가격 상승·재입고 예고 | 상점별로 가격 인상과 상품 재입고 일정을 따로 표시합니다. 시간이 기준이면 남은 라운드를, 퀘스트 진행이 기준이면 갱신 조건을 안내합니다. 재입고가 없는 상점도 구분합니다. |
| 10 | 스커지 거점 안내 | 활성화된 스커지의 거점을 지도에서 강조합니다. 스커지 아이콘을 클릭하면 캐릭터를 이동시키지 않고 거점을 살펴본 뒤 내 위치로 시점을 되돌릴 수 있습니다. |

### 아군의 전투 행동 실시간 관전 (11번)

다른 플레이어의 턴에도 내 턴과 같은 위치에 행동 선택 패널을 표시합니다. 아군이 공격을 확정하기 전부터 **선택한 행동, 공격 대상, 이번 행동에 배분한 집중력 개수**를 보여 줍니다. 행동을 바꾸거나 취소하고 집중력을 추가하거나 회수하면 관전 화면에도 반영합니다.

- 관전 중에는 하늘색 테두리와 눈 모양 아이콘, 플레이어 이름, **읽기 전용** 문구로 내 턴과 구분합니다.
- 관전자는 행동이나 대상을 바꾸거나 집중력을 조절할 수 없습니다. 확정 버튼은 숨기고 내 턴이 돌아오면 기존 조작을 복구합니다.
- 멀티플레이에서 확정 전 선택 정보가 다른 플레이어에게 전달되는지는 구현 전에 확인해야 합니다.

### 기존 모드 활용 검토 (6번)

공격 전에 **굴림 성공 개수별 확률과 예상 피해량**을 비교하는 기능입니다. 예를 들어 인지 판정이 3회인 공격이라면 0개부터 3개까지 각 성공 횟수에 해당하는 확률과 피해량을 한눈에 보여 주는 것이 목표입니다.

[Damage Preview](https://thunderstore.io/c/for-the-king/p/sadboys/Damage_Preview/)의 피해량별 확률 표시로 이 요구사항을 충족할 수 있는지 먼저 확인한 뒤 별도 구현 여부를 결정합니다.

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
