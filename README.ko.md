# Lilly Apparel Layer Manager

RimWorld 1.7에서 로드된 모든 ApparelLayerDef의 drawOrder를 모드별로 탐색하고 편집하는 모드입니다.

## 주요 기능
- 게임 기본 레이어와 다른 모드가 추가한 ApparelLayerDef를 소유 모드별로 표시합니다.
- 전체 모드 또는 특정 모드를 선택해 레이어 목록을 좁힐 수 있습니다.
- 각 레이어의 원본 drawOrder와 편집값을 함께 확인할 수 있습니다.
- 레이어 목록 오른쪽 열에서 선택한 ApparelLayerDef의 가림 영역, 공통 Behind 및 방향별 Behind 기본값을 편집합니다.
- 렌더링 기본값은 drawOrder와 같은 적용/취소 흐름을 사용합니다.
- 선택한 레이어가 apparel.layers에 포함된 모든 의류 ThingDef를 가장 오른쪽 아이콘 그리드에 표시합니다.
- 아이콘 그리드는 의류 Def의 게임 UI 아이콘과 이름을 표시합니다. 목록 항목을 버튼이나 체크박스로 만들지 않습니다.
- 즉시 적용을 누르면 현재 게임의 레이어 값이 바뀌고, 폰이 착용 중인 의류 정렬과 폰 렌더링 캐시, 의류 진열대의 그래픽 캐시도 갱신합니다. `[Lilly Apparel Layer Manager][Trace]` 로그에서 실제 변경된 레이어와 폰/진열대 갱신 수를 확인할 수 있습니다.
- 설정은 Mod Settings에 저장되며 다음 게임 실행에도 자동 적용됩니다.
- 현재 로드되지 않은 모드의 레이어 설정은 보존됩니다.

## 사용 방법
1. Options의 Mod Settings에서 Lilly Apparel Layer Manager를 엽니다.
2. 레이어 관리자 열기를 눌러 큰 편집 창을 엽니다.
3. 왼쪽에서 전체 모드 또는 레이어를 소유한 모드를 선택합니다.
4. 중앙에서 편집할 ApparelLayerDef를 선택하고 설정값 입력란에 정수를 입력합니다.
5. 레이어 목록 오른쪽에서 가림 영역, Behind 및 네 방향별 Behind 기본값을 편집합니다.
6. 가장 오른쪽에서 해당 레이어를 사용하는 의류 목록을 확인합니다.
7. 즉시 적용을 눌러 drawOrder와 렌더링 기본값을 함께 저장하고 현재 게임에 반영합니다.

## 화면 구성
- 왼쪽 모드 목록: 전체 모드와 레이어 소유 모드를 표시합니다.
- 중앙 레이어 목록: 레이어 이름, 원본 drawOrder 및 편집값을 표시합니다.
- 레이어 오른쪽 렌더링 기본값 열: 선택 레이어의 가림 영역, 공통 Behind, North/East/South/West별 Behind를 편집합니다. 목록이 길면 독립 스크롤을 사용합니다.
- 가장 오른쪽 의류 목록: 선택 레이어를 사용하는 의류를 아이콘 그리드로 표시합니다.
- 각 열은 필요한 검색 또는 스크롤을 독립적으로 유지합니다. 모드/레이어 항목은 일반 선택 행이며, 의류 그리드는 체크박스 없는 아이콘 목록입니다.

## 버튼 동작
- 즉시 적용: drawOrder 입력값을 검증하고 저장한 뒤 렌더링 기본값 변경과 함께 적용합니다.
- 순서 초기화: 저장된 drawOrder override만 제거하고 각 Def의 최초 캡처값을 복원합니다. 렌더링 기본값은 유지합니다.
- 변경 취소: 아직 적용하지 않은 drawOrder와 렌더링 기본값 초안을 모두 마지막 적용 상태로 되돌립니다.

즉시 적용하지 않고 창을 닫으면 해당 창에서 입력한 변경은 저장되지 않습니다.

## 적용 범위와 주의사항
- 변경 대상은 ApparelLayerDef의 drawOrder입니다. ThingDef별 개별 순서를 설정하는 기능은 아닙니다.
- 의류 아이콘 목록은 ThingDef가 선택 레이어를 apparel.layers에 포함하는지 기준으로 구성합니다. 의류의 LastLayer만을 기준으로 목록을 제한하지 않습니다.
- 즉시 적용은 현재 로드된 Def에 반영됩니다. 설정값은 게임 시작 시 Def 로드가 끝난 뒤 다시 적용됩니다.
- 착용 의류 정렬은 현재 존재하는 폰에 대해 갱신합니다. 현재 지도에 놓인 의류 진열대도 그래픽을 다시 생성합니다.
- 다른 모드가 게임 실행 중 같은 drawOrder를 변경하면 마지막으로 실행된 변경이 우선할 수 있습니다. 해당 모드와 함께 사용할 때는 로드 순서와 적용 시점을 확인하십시오.
- RimWorld 1.7 전용이며 Harmony 3.0이 필요합니다.

## 순수 로직 회귀 테스트

게임 DLL 없이 실행할 수 있는 테스트는 다음 명령으로 수행합니다.

```powershell
dotnet run --project Tests/Lilly.ApparelLayerManager.Tests.csproj --configuration Release
```

와일드카드 패턴, 의미 영역의 완전 포함, 머리/몸통 렌더 중심 분류, ThingDef 영역 소스 선택 및 레이어 기본값 우선순위를 검사합니다. 이 테스트는 Harmony IL 연결, Def patch 적용 및 실제 게임 렌더링 검증을 대체하지 않습니다.

## 빌드
- .NET SDK 10
- RimWorld 게임 루트의 Assembly-CSharp.dll 및 UnityStubs.dll
- 저장소 루트의 Build.bat 또는 GitHub Actions 사용

빌드 결과는 Assemblies/Lilly.ApparelLayerManager.dll에 위치합니다.

## 라이선스
Copyright (C) 2026 Lilly. GNU General Public License version 3 only (GPL-3.0-only). 자세한 내용은 LICENSE를 확인하십시오.


## 모더 통합 가이드

ThingDef XML 확장 형식과 API 사용 조건은 [모더 통합 가이드](MODDING_GUIDE.ko.md)를 참조하십시오.

## 렌더링 기능 상태

- 공통 또는 방향별 Behind를 설정할 수 있습니다. North/East/South/West 방향마다 몸통·머리 뒤 배치를 독립적으로 지정합니다.
- 방향별 Render Order와 Visibility를 ThingDef/레이어 확장으로 설정할 수 있습니다. Render Order는 값이 클수록 앞에 그립니다.
- ThingDef에 렌더 확장이 있으면 해당 Behind 값이 우선합니다. 확장이 없으면 의류의 마지막 ApparelLayerDef(`LastLayer`) 기본값을 사용합니다. 여러 레이어가 있어도 Behind fallback은 마지막 레이어 하나로 결정합니다.
- 기존 머리/몸통 parent tag와 메시, 방향별 렌더 워커의 오프셋·크기 계산을 유지합니다.
- 같은 머리/몸통 중심에서 더 큰 LastLayer.drawOrder를 가진 비-Behind 의류가 하위 의류의 의미 영역을 전부 포함하면 하위 의류 그래픽 요청을 생략합니다. 동일 영역은 완전 포함으로 처리하고, 부분 중첩과 동순위는 숨기지 않습니다.
- ThingDef 확장에 areas가 명시되면 해당 목록이 우선하고, areas 생략(null)은 모든 apparel.layers Def 기본 영역의 합집합을 상속합니다. 명시적 빈 areas는 가림 없음입니다. 전역 전체 영역 옵션은 ThingDef 확장 자체가 없는 의류에만 적용됩니다.
- 가림은 Apparel 노드 자신의 요청에만 적용하고 사용자 지정 자식 렌더 노드와 다른 렌더 노드는 보존합니다.
- 숨겨진 의류 요청은 매번 vanilla `ParallelPreDraw`의 행렬 계산 전에 원본 요청 목록으로 복원한 뒤 다시 필터링합니다. 숨겨진 의류의 LastLayer.drawOrder가 외부 모드에 의해 바뀌어도 재표시 판정 대상에서 사라지지 않도록 합니다.
- 다른 Harmony 패치가 요청 목록을 Manager가 필터링한 뒤 수정한 경우에는 원본 요청으로 복원하고 해당 프레임의 가림을 건너뜁니다.
- 코드와 CI 빌드는 완료되어도 실제 게임의 네 방향 및 모드 조합 검증은 별도로 필요합니다.

## XML 예제 및 커스텀 머리 레이어

```xml
<modExtensions>
  <li Class="Lilly.ALM.RenderExtension" MayRequire="Lilly.ApparelLayerManager">
    <areas>BackAccessory</areas>
    <behind>true</behind>
  </li>
</modExtensions>
```

Mod Options의 머리 레이어 패턴은 DefName 전체에 `*`와 `?` 와일드카드를 적용합니다. 바닐라 Overhead와 EyeCover는 항상 머리 렌더 중심으로 분류됩니다. Harmony 3.0이 필요합니다.

다른 모드에서 사용할 공개 C# 판별 API와 상세 예제는 [한국어 모더 통합 가이드](MODDING_GUIDE.ko.md)를 참조하십시오.


## 방향별 렌더링

- 레이어 기본값과 개별 의류의 방향별 Behind를 지원합니다. Manager 레이어 기본값 UI에서 네 방향을 각각 설정할 수 있습니다.
- **renderOrder**와 방향별 **northOrder/eastOrder/southOrder/westOrder**는 의류 사이의 방향별 앞뒤 순서를 지정합니다.
- **visible**과 방향별 **northVisible/eastVisible/southVisible/westVisible**은 특정 방향에서 의류 렌더 노드를 표시하지 않도록 합니다.
- 공개 XML 형식과 우선순위는 [모더 통합 가이드](MODDING_GUIDE.ko.md)의 방향별 렌더링 설정을 참조하십시오.
