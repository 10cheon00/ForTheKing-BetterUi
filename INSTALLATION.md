# BetterUI 빌드와 의존성 구성

소스 코드에서 `FtkUi.dll`을 만드는 방법입니다. DLL이 준비되어 있다면 [모드 설치 방법](README.md#설치-방법)을 참고하세요.

## 빌드 환경

Windows 또는 Linux에서 [.NET SDK 8.0.428](https://dotnet.microsoft.com/download/dotnet/8.0)을 설치합니다. [global.json](global.json)은 8.0.4xx 계열의 이후 패치도 허용합니다. 저장소 루트에서 `dotnet --version`으로 실제 선택된 SDK를 확인합니다.

첫 빌드에는 NuGet, BepInEx 패키지 서버와 raw.githubusercontent.com에 접속할 수 있어야 합니다. Steam, 게임 설치, Unity 에디터, Git 서브모듈 초기화는 필요하지 않습니다.

## 처음 빌드하기

저장소 루트에서 다음 명령을 순서대로 실행합니다.

```sh
dotnet restore --locked-mode
dotnet build --no-restore -c Debug -p:CheckReferences=true -warnaserror
dotnet build --no-restore -c Release -warnaserror
```

1. **패키지 복원** 단계에서는 [NuGet.Config](NuGet.Config)의 패키지 소스와 [packages.lock.json](src/FtkUi/packages.lock.json)에 고정한 버전 및 해시를 사용합니다.
2. **Debug 빌드**에서는 `CheckReferences=true`로 [ReferenceCheck.cs](build/ReferenceCheck.cs)를 함께 컴파일합니다. 게임, Unity UI, Steamworks, Photon, BepInEx, HarmonyX, MonoMod 후크 타입을 확인합니다. 게임을 실행하거나 후크를 등록하지 않습니다.
3. **Release 빌드**가 성공하면 `src/FtkUi/bin/Release/net35/FtkUi.dll`이 생성됩니다. 게임에는 이 DLL 하나만 설치합니다.

첫 빌드 후에는 IDE에서 [FtkUi.sln](FtkUi.sln)을 열어 개발할 수 있습니다. 일반적인 코드 변경 후에는 `dotnet build -c Release`로 다시 빌드합니다.

## 게임을 실행하지 않고 테스트하기

Windows에서는 [RunAll.cmd](tests/RunAll.cmd)를 더블클릭하면 아래 모의 테스트를 모두 실행합니다. .NET SDK 8만 있으면 됩니다. 테스트는 게임 설치 파일과 저장 데이터를 읽거나 변경하지 않습니다.

터미널에서는 저장소 루트에서 각 기능을 따로 검사할 수 있습니다.

| 기능 | 실행 명령 | 모의 테스트 범위 |
| --- | --- | --- |
| 파티원 위치 | `dotnet run --project tests/PartyMarkers -c Release` | 로컬·온라인 구분, 동명 캐릭터와 초상화 연결, 타일 합류와 분리, 턴 변경, 이동 숫자 및 이름표 겹침, 화면 경계 |
| 모험 기록 | `dotnet run --project tests/CombatLog -c Release` | 판정 순서와 성공 개수, 집중력, 전투·탐험 결과와 색상, 새 기록 표시, 스크롤 유지, 기록 상한 |
| 아군 전투 관전 | `dotnet run --project tests/BattleWatch -c Release` | 행동·대상 변경, 집중력 추가와 회수, 선택 취소, 다른 캐릭터와 이전 턴의 정보 무시, 재전송과 시간 초과 |
| 창 이동과 초기화 | `dotnet run --project tests/PanelDrag -c Release` | 드래그, 창별 위치 저장과 복원, 화면 경계, 해상도 변경, 단축키와 채팅 입력 구분 |
| 파티 장비와 소지품 | `dotnet run --project tests/PartyOverview -c Release` | 캐릭터별 모델 연결, 장비 순서와 수량, 소유권·턴·버튼 상태별 조작 권한, 기본 창 입력 허용 및 복구 |

모의 테스트는 게임의 입력과 데이터를 대신 제공해 모드 코드를 실행합니다. 실제 Unity 화면과 클릭 동작은 다음 방법으로 확인할 수 있습니다.

1. 월드맵의 평지와 마을에서 이름 왼쪽에 초상화가 하나씩 보이고 이동 가능 칸 수가 이름 위에 보이는지 확인합니다. 같은 타일에 두 명을 모아 턴을 넘기면 현재 턴의 캐릭터가 맨 위에 와야 합니다. 한 명을 이동시켜 이름표가 분리되는지, 이름표 너머의 타일을 클릭할 수 있는지도 확인합니다.
2. 전투 중 오른쪽 기록장 아이콘으로 창을 여닫습니다. 집중력을 사용한 공격에서 판정 아이콘의 순서, 금색 칸, 실패한 칸과 성공 개수를 실제 굴림 화면과 대조합니다. 창을 닫은 동안의 기록과 전투 종료 후 기록도 마우스 휠로 확인합니다.
3. 월드맵 이벤트나 던전 함정 판정 후 아이콘과 결과를 확인합니다. 일반 이동, 상점 거래나 메뉴를 여닫는 동작만으로는 기록이 추가되지 않아야 합니다.
4. 온라인에서 두 사람 모두 같은 빌드를 설치하고 전투에 참여합니다. 한 명이 공격을 확정하기 전에 대상과 기술을 바꾸고 집중력을 추가·회수한 뒤 선택을 취소합니다. 상대 화면에서 행동 버튼 자리에 하늘색 관전 창이 표시되고 변경과 취소가 반영되는지 확인합니다. 관전 창을 클릭해도 행동이 실행되지 않고, 턴이 바뀌면 새로 행동하는 쪽에서 기존 버튼을 쓸 수 있어야 합니다. 호스트와 참가자가 역할을 바꿔 반복합니다.
5. 전투 중 예상 데미지 표와 모험 기록 창의 제목줄을 각각 다른 위치로 드래그합니다. 이동 중 대상이 바뀌지 않는지, 이동 후에도 기록 본문을 스크롤할 수 있는지 확인합니다. 게임을 다시 실행해 위치가 유지되는지 확인한 뒤, 기록 창을 닫고 **Ctrl + U**를 누릅니다. 다시 열면 기록 창은 오른쪽 기록장 아이콘 옆에, 예상 데미지 표는 행동 버튼 옆에 나타나야 합니다.
6. 월드맵에서 **Tab**을 눌러 카메라가 이동하지 않고 파티 창이 열리는지 확인합니다. 두 캐릭터의 닉네임 오른쪽에 있는 목록 아이콘을 누른 뒤 한 명만 배낭 아이콘으로 장비 화면에 돌아갑니다. 각 열의 전신 모델과 장착 장비, 배낭 목록을 **I** 창과 대조합니다. 무기와 방어구, 소모품에 마우스를 올려 피해량과 기술, 장비 보정치, 사용 효과를 비교합니다. 내 턴에는 내 열에서 장비를 교체한 뒤 **I** 창에 반영되는지 확인합니다. 동료 열에서는 좌우 클릭으로 장비, 소모품, 골드가 변경되거나 메뉴가 열리지 않아야 합니다. 한 열에서 필터를 바꾸거나 스크롤해도 다른 열은 유지되어야 합니다. 온라인에서 다른 사람의 턴과 던전 준비 완료 후에도 열어 보고, **Esc**로 닫았을 때 준비 상태와 기존 조작이 유지되는지 확인합니다.

## 빌드 ID 확인

저장소 루트에서 PowerShell로 이번 Release DLL의 빌드 ID를 확인할 수 있습니다.

```powershell
$dll = [System.IO.File]::ReadAllBytes((Resolve-Path .\src\FtkUi\bin\Release\net35\FtkUi.dll).Path)
[System.Reflection.Assembly]::Load($dll).ManifestModule.ModuleVersionId.ToString("N").Substring(0, 8)
```

메인 메뉴 오른쪽 위와 `BepInEx/LogOutput.log`에 표시되는 8자리 ID를 비교하면 방금 빌드한 DLL이 로드되었는지 확인할 수 있습니다.

## 의존성 구성

| 항목 | 기준 |
| --- | --- |
| 빌드 도구 | .NET SDK 8.0.428, C# 9 |
| 게임 대상 프레임워크 | .NET Framework 3.5 (`net35`), Microsoft.NETFramework.ReferenceAssemblies 1.0.3 |
| 모드 로더 API | BepInEx.Core 5.4.21, HarmonyX 2.7.0 (간접 참조) |
| 빌드 보조 도구 | BepInEx.Analyzers 1.0.8, BepInEx.PluginInfoProps 1.1.0 |
| Unity | UnityEngine.Modules 2017.2.2, 별도 UnityEngine.UI.dll |
| 게임 참조 | Assembly-CSharp.dll, Assembly-CSharp-firstpass.dll, Photon3Unity3D.dll, MMHOOK_Assembly-CSharp.dll |

[FtkUi.csproj](src/FtkUi/FtkUi.csproj)에서 패키지 의존성을 선언합니다. [GameReferences.targets](build/GameReferences.targets)는 게임 참조 DLL 4개와 Unity UI DLL을 `.deps/ftk/`에 내려받고 빌드할 때마다 SHA-256을 확인합니다. 해시 검증에 실패하면 해당 캐시 파일만 삭제한 뒤 다시 빌드합니다.

게임 참조와 UI DLL의 출처는 [ftk-modding/stripped-binaries의 고정 커밋](https://github.com/ftk-modding/stripped-binaries/tree/ec7a92c272adc229f7518f405567bb1a4620f158)입니다. 게임 구현이 제거되고 멤버 접근 범위가 변경된 개발용 참조 파일이므로 실제 설치된 게임 버전과 런타임 호환성은 별도로 확인해야 합니다. 참조 DLL을 게임 폴더에 덮어쓰거나 배포물에 포함하지 마세요.

## 참고한 모드

| 프로젝트 | 확인한 구성 |
| --- | --- |
| [FTKAPI](https://github.com/ftk-modding/FTKAPI/blob/master/FTKAPI.csproj) | 공개 참조 DLL과 별도 Unity UI 참조를 사용하고 출력 폴더에 복사하지 않습니다. |
| [DebuggingCommands](https://github.com/amadare42/Ftk-Debugging-Commmands) | MMHOOK_Assembly-CSharp를 참조합니다. BetterUI는 이 DLL을 컴파일 시 참조 검사에 사용합니다. |
| [FTKModLib](https://github.com/lulzsun/FTKModLib/blob/main/FTKModLib/FTKModLib.csproj) | C# 9와 로컬 Steam 설치 경로를 사용합니다. 이 프로젝트는 클라우드에서도 빌드할 수 있도록 로컬 경로 의존성을 제거했습니다. |

세 프로젝트가 공통으로 사용하는 net35, BepInEx 5, Unity 2017.2.2를 기준으로 삼았습니다. 의존성을 변경할 때는 `dotnet restore --force-evaluate`로 잠금 파일을 갱신하고 변경 내역을 검토합니다. 게임 참조를 갱신할 때는 고정 커밋과 파일별 SHA-256을 함께 변경한 뒤 캐시를 비우고 위 세 명령을 다시 실행합니다.
