# Lilly Apparel Layer Manager - 모더 통합 가이드

> **개발 중 API 안내:** 데이터 타입, 설정 저장, Mod Options 편집 UI, 커스텀 머리 레이어 분류, 공통/방향별 Behind, 방향별 렌더 순서·표시 여부 및 의미 영역 기반 가림 코드는 구현되어 있습니다. 동일 렌더 중심의 의류 가림은 실제 방향별 최종 렌더 깊이를 사용합니다. 실제 게임의 네 방향 렌더링 및 다른 모드 조합 검증은 아직 완료되지 않았으므로, 검증이 끝나기 전에는 이 기능에 의존하는 모드를 Workshop이나 정식 릴리스로 배포하지 마세요.

## 1. 지원 환경 및 의존성

- 대상 게임: RimWorld 1.7
- Manager PackageId: `Lilly.ApparelLayerManager`
- 권장 데이터 확장 클래스: `Lilly.ALM.RenderExtension` (ThingDef와 ApparelLayerDef 모두 사용 가능)
- 레거시 클래스 `Lilly.ApparelLayerManager.ApparelRenderCoverageExtension`(ThingDef용)과 `Lilly.ApparelLayerManager.ApparelLayerRenderDefaultsExtension`(ApparelLayerDef용)도 계속 지원됩니다. 기존 XML은 그대로 동작합니다.
- 소비 모드는 Manager를 필수 의존성으로 선언하고 Manager보다 나중에 로드되도록 지정해야 합니다. Manager 자체는 Harmony 3.0 (PackageId: brrainz.harmony)을 필수 의존성으로 요구합니다.

About.xml 의존성 예시:

```xml
<modDependencies>
  <li>
    <packageId>Lilly.ApparelLayerManager</packageId>
    <displayName>Lilly Apparel Layer Manager</displayName>
    <downloadUrl>https://github.com/RimWorldLilly/Lilly-Apparel-Layer-Manager</downloadUrl>
  </li>
</modDependencies>
<loadAfter>
  <li>Lilly.ApparelLayerManager</li>
</loadAfter>
```

Manager가 설치되지 않은 상태에서 아래 확장 클래스를 사용하는 Def를 로드하면 클래스를 해석할 수 없습니다. 선택적 의존성으로 선언하지 마세요.

## 2. 통합 확장 `Lilly.ALM.RenderExtension`

하나의 클래스를 의류 ThingDef와 ApparelLayerDef 양쪽에 붙일 수 있습니다. **적지 않은 필드는 자동으로 상속**되므로, 레이어에 선언한 기본값을 의상 베이스에 중복 선언할 필요가 없습니다.

```xml
<modExtensions>
  <li Class="Lilly.ALM.RenderExtension" MayRequire="Lilly.ApparelLayerManager">
    <areas>BackAccessory</areas>
    <behind>true</behind>
    <southBehind>true</southBehind>
    <renderOrder>350</renderOrder>
    <southOrder>320</southOrder>
  </li>
</modExtensions>
```

| XML 필드 | 의미 | 생략 시 |
|---|---|---|
| `<areas>` | 커버리지 영역. 콤마로 나열해 복수 지정 (`TorsoUpper,TorsoLower`) | 레이어 기본값 합집합 상속 |
| `<behind>` | 전 방향 공통 Behind | 레이어 공통값 상속 |
| `<northBehind>` `<eastBehind>` `<southBehind>` `<westBehind>` | 방향별 Behind. 있는 방향만 적습니다 | 공통값 → 레이어 방향값 순으로 폴백 |
| `<renderOrder>` | 전 방향 공통 렌더 순서 (0~100) | 레이어 공통값 → 바닐라 순서 |
| `<northOrder>` … `<westOrder>` | 방향별 렌더 순서 | 공통값으로 폴백 |

- `areas`를 콤마로 나열하면 여러 영역을 한 줄에 적을 수 있습니다.
- 방향별 Behind는 공통 `<behind>`보다 우선합니다.
- `visibilityByRotation`(방향별 표시 여부)은 통합 클래스에 포함하지 않습니다. 필요하면 레거시 확장 클래스를 함께 사용하세요(아래 10.3).

### 상속 우선순위

필드마다 `의상(개별) → 의상(베이스) → 레이어 → 없음(기본 동작)` 순으로 처음 지정된 값을 사용합니다. Behind는 방향별 필드가 공통 필드보다 먼저 적용됩니다. 이는 기존 리졸버 규칙과 동일하며, 표기만 짧아졌습니다.

## 3. ThingDef에 가림 영역 지정

의류 ThingDef의 `modExtensions`에 통합 확장을 추가합니다.

```xml
<modExtensions>
  <li Class="Lilly.ALM.RenderExtension" MayRequire="Lilly.ApparelLayerManager">
    <areas>BackAccessory</areas>
    <behind>true</behind>
  </li>
</modExtensions>
```

- `areas`: 해당 의류가 가리는 의미 영역 목록입니다. 콤마로 복수를 지정할 수 있습니다.
- `areas` 요소를 생략하면 의류의 모든 `apparel.layers` 기본 영역을 합집합으로 상속합니다.
- 통합 클래스에서 빈 문자열 `<areas></areas>`는 영역 없음으로 해석합니다. 레거시 클래스에서 `<areas />` 빈 목록도 동일한 명시적 예외입니다.
- `behind`: 해당 의류를 같은 머리/몸통 렌더 중심의 기본 폰 그래픽 뒤에 배치하도록 요청합니다. 생략하면 상속값을 사용합니다.
- 확장 자체가 없으면 전역 전체 영역 옵션이 켜진 경우 해당 렌더 중심의 모든 영역을 사용하고, 꺼진 경우 레이어 기본 영역 합집합을 사용합니다.

### ApparelLayerDef에 기본값 선언

개별 의류가 아니라 레이어 자체의 기본값은 해당 모드가 정의한 `ApparelLayerDef`의 `modExtensions`에 선언합니다. 같은 통합 클래스를 사용합니다.

```xml
<modExtensions>
  <li Class="Lilly.ALM.RenderExtension" MayRequire="Lilly.ApparelLayerManager">
    <areas>BackAccessory</areas>
    <southBehind>true</southBehind>
  </li>
</modExtensions>
```

이 기본값은 레이어를 사용하는 의류가 ThingDef에서 해당 필드를 직접 지정하지 않았을 때 적용됩니다. Manager Mod Options에서 사용자 오버라이드를 저장할 수 있으며, 오버라이드를 제거하면 Def에 선언한 값으로 돌아갑니다.

레이어 기본값 우선순위는 다음과 같습니다.

1. Manager Mod Options의 레이어별 사용자 오버라이드
2. `ApparelLayerDef`의 `Lilly.ALM.RenderExtension` 또는 레거시 `ApparelLayerRenderDefaultsExtension`
3. 어느 쪽에도 값이 없으면 가림 영역 없음

ThingDef 확장에 `areas`가 명시되면 레이어 기본값보다 우선합니다. ThingDef 확장은 있지만 `areas` 요소를 생략한 경우에는 그 의류의 모든 `apparel.layers` 기본 영역을 합집합으로 상속합니다.

### 레거시 클래스 (계속 지원)

기존 XML은 그대로 동작합니다. 두 클래스를 함께 붙인 경우, 레거시 클래스에 명시된 값이 통합 클래스보다 우선하고 통합 클래스는 생략된 필드를 채웁니다.

ThingDef용 레거시:

```xml
<modExtensions>
  <li Class="Lilly.ApparelLayerManager.ApparelRenderCoverageExtension">
    <areas>
      <li>BackAccessory</li>
    </areas>
    <Behind>true</Behind>
  </li>
</modExtensions>
```

ApparelLayerDef용 레거시:

```xml
<modExtensions>
  <li Class="Lilly.ApparelLayerManager.ApparelLayerRenderDefaultsExtension">
    <areas>
      <li>BackAccessory</li>
    </areas>
    <Behind>false</Behind>
  </li>
</modExtensions>
```

## 4. 지원 영역 ID

| 영역 ID | 적용 중심 | 의미 |
|---|---|---|
| `TorsoUpper` | 몸통 | 상의 |
| `TorsoLower` | 몸통 | 하의 |
| `ChestAccessory` | 몸통 | 가슴 악세서리 |
| `WaistAccessory` | 몸통 | 허리 악세서리 |
| `BackAccessory` | 몸통 | 등 악세서리 |
| `Eyes` | 머리 | 눈 |
| `Ears` | 머리 | 귀 |
| `HeadTop` | 머리 | 머리 위 및 모자 |

영역은 텍스처 픽셀이나 실제 신체 부위를 자동 분석하는 데이터가 아닙니다. 모더가 의류 그래픽의 용도에 맞게 직접 선택하는 의미적 분류입니다. `bodyPartGroups`는 가림 영역 추론에 사용하지 않습니다.

## 5. 권장 예제

### 등 악세서리 (레이어에 기본값 선언)

```xml
<modExtensions>
  <li Class="Lilly.ALM.RenderExtension" MayRequire="Lilly.ApparelLayerManager">
    <areas>BackAccessory</areas>
    <southBehind>true</southBehind>
  </li>
</modExtensions>
```

의상 베이스는 레이어 기본값을 상속하므로 확장이 필요 없습니다. 바꾸고 싶은 필드만 베이스에 적습니다.

### 가슴 악세서리

```xml
<modExtensions>
  <li Class="Lilly.ALM.RenderExtension" MayRequire="Lilly.ApparelLayerManager">
    <areas>ChestAccessory</areas>
  </li>
</modExtensions>
```

### 상의와 하의 영역을 모두 덮는 외투

```xml
<modExtensions>
  <li Class="Lilly.ALM.RenderExtension" MayRequire="Lilly.ApparelLayerManager">
    <areas>TorsoUpper,TorsoLower</areas>
  </li>
</modExtensions>
```

위 예시는 XML 스키마 예시입니다. Behind는 Harmony 렌더 워커의 최종 고도 계산 후처리에, 영역 가림은 PawnRenderTree의 요청 캐시 후처리에 연결되어 있습니다. 영역 가림은 가려지는 Apparel 노드 자신의 그래픽 요청만 제거하며 자식 노드 요청은 보존합니다. 실제 게임 렌더링 검증은 진행 중입니다.

## 6. 가림 영역 및 Behind 기본값 적용 순서

가림 영역은 ThingDef의 명시적 설정, 레이어 Def 기본값, 전역 옵션 순서로 해석합니다.

1. ThingDef 확장에 `areas`가 명시되어 있으면 해당 목록만 사용합니다. 명시적으로 비어 있으면 가림 영역이 없습니다.
2. ThingDef 확장이 없거나 확장은 있지만 `areas` 요소를 생략했다면, 의류의 모든 `apparel.layers`에 선언된 기본 영역을 합집합으로 사용합니다.
3. 연결된 레이어에 영역 기본값이 하나도 없으면 가림 영역이 없는 것으로 취급합니다.
4. 전역 옵션 **Extension이 없는 의류는 전체 영역을 가리는 것으로 취급**은 ThingDef 확장 자체가 없는 의류에만 적용됩니다. 켜져 있으면 해당 머리/몸통 렌더 중심의 모든 영역을 사용합니다. 확장은 존재하지만 `areas`가 생략된 경우에는 이 옵션보다 레이어 기본 영역 합집합이 우선합니다.

Behind는 가림 영역과 별도입니다. ThingDef 확장이 있으면 ThingDef의 공통/방향별 Behind 설정이 우선하고, 확장이 없으면 `apparel.layers`의 마지막 레이어(`LastLayer`) 기본값을 사용합니다. 전역 전체 영역 옵션은 Behind에 영향을 주지 않습니다.

바닐라 시작 기본값은 Manager의 C# 하드코딩이 아니라 `Patches/ApparelLayerRenderDefaults.xml`에서 Core ApparelLayerDef에 확장을 추가해 선언합니다.

| ApparelLayerDef | 초기 영역 | Behind |
|---|---|---|
| `OnSkin` | 미설정 | false |
| `Middle` | `TorsoUpper`, `TorsoLower` | true |
| `Shell` | `TorsoUpper`, `TorsoLower` | true |
| `Belt` | `WaistAccessory` | false |
| `Overhead` | `HeadTop` | false |
| `EyeCover` | `Eyes` | false |

이는 레이어 단위 기본값입니다. 특정 의류의 영역이 다르면 ThingDef 확장으로 예외를 선언하십시오.

## 7. 커스텀 머리 레이어

바닐라 `Overhead`와 `EyeCover`는 항상 머리 렌더 중심으로 취급합니다.

기본 커스텀 패턴은 다음과 같습니다.

- `*_Overhead`
- `*_EyeCover`
- `*_Earrings`

따라서 DefName을 `MyMod_Overhead`, `MyMod_EyeCover` 또는 `MyMod_Earrings`로 지정한 커스텀 ApparelLayerDef를 기본 머리 레이어 규칙에 연결할 수 있습니다. 패턴은 사용자가 Mod Options에서 변경할 수 있으므로 모더는 기본 규칙을 전제로만 사용하고, 사용자 설정 변경 가능성을 안내해야 합니다.

다른 모드의 C# 코드에서 동일한 분류 기능을 사용할 때는 Manager 어셈블리를 참조하고 다음 공개 API를 사용합니다.

```csharp
using Lilly.ApparelLayerManager;
using RimWorld;

public static bool UsesHeadRenderCenter(ApparelLayerDef layer)
{
    return ApparelLayerRenderUtility.IsHeadAttachedLayer(layer);
}

public static bool MatchesLayerConvention(string defName)
{
    return ApparelLayerRenderUtility.MatchesPattern(defName, "*_Overhead");
}
```

공개 API:
- IsHeadAttachedLayer(ApparelLayerDef): 바닐라 Overhead/EyeCover 또는 현재 Manager 패턴에 일치하는 레이어인지 판별합니다.
- IsHeadAttachedLayerDefName(string): DefName 문자열만으로 동일 판정을 수행합니다.
- MatchesPattern(string, string): DefName 전체에 대소문자 구분 없이 glob 패턴을 적용합니다. 별표는 0개 이상, 물음표는 정확히 한 문자입니다.

## 8. 가림 판정 규칙

- 의류 렌더 우선순위는 각 의류의 마지막 ApparelLayerDef(`LastLayer.drawOrder`)를 사용합니다. 숫자가 더 큰 레이어가 가림을 적용할 수 있는 앞쪽 의류입니다.
- 가림 주체는 `Behind=false`인 의류만 해당합니다. 더 높은 drawOrder의 비-Behind 의류가 같은 머리/몸통 중심에 있는 하위 의류의 영역을 전부 포함하면 하위 의류의 그래픽 요청을 생략합니다.
- 영역 집합이 정확히 같아도 완전 포함이므로 생략합니다. 일부 영역만 겹치면 하위 의류 전체를 생략하지 않습니다. drawOrder가 같으면 서로 숨기지 않습니다.
- Behind 의류는 가림 주체가 되지 않지만 더 높은 일반 의류의 영역이 자신의 영역을 전부 포함하면 가려질 수 있습니다.
- 빈 영역 집합은 가림 주체나 대상이 아닙니다. 머리와 몸통 영역은 서로 가리지 않습니다.
- 렌더 요청은 PawnRenderTree의 캐시가 만들어진 뒤 처리합니다. 가려진 Apparel 노드 자신의 그래픽 요청만 제거하고 자식 노드 요청과 다른 렌더 노드는 보존합니다. 설정 또는 drawOrder가 바뀌면 Pawn 그래픽 캐시를 무효화해 다시 판정합니다.

## 9. 동작상 한계

- 가림 판정은 의미 영역의 완전 포함 규칙을 사용합니다. 실제 투명 픽셀, 방향별 실루엣, 텍스처 마스크를 분석하지 않습니다.
- 머리 영역과 몸통 영역은 별개의 렌더 중심이며 서로 가리지 않습니다.
- 이 API는 렌더링 전용입니다. 착용 가능 여부, 레이어 충돌, 방어력, 보온성, 제작, 인벤토리, 세이브 데이터는 변경하지 않습니다.
- 같은 drawOrder 항목은 서로 가리지 않습니다. 부분 영역 겹침만으로 의류 전체를 숨기지 않습니다.
- 실제 배포 전에 네 방향, 초상화, 침대, 크롤링, 변형된 Pawn 렌더 트리 및 다른 렌더 패치 모드와 조합을 테스트해야 합니다.

## 10. API 변경 정책

이 문서의 XML 클래스 이름, enum 식별자 및 필드명은 외부 Def에서 사용하는 공개 계약입니다. 이름을 변경하거나 영역 값을 제거할 때는 호환성 영향을 검토하고 이 문서와 소비 모드 예제를 같은 변경에서 갱신합니다. 공개 C# 유틸리티 API가 추가되면 이 문서에 메서드 시그니처와 사용 조건을 함께 기록합니다.

통합 클래스 `Lilly.ALM.RenderExtension`은 신규 표기법이며, 레거시 두 클래스는 하위 호환을 위해 유지합니다. 레거시 클래스의 필드(`Behind`, `behindByRotation`, `renderOrderByRotation`, `visibilityByRotation`)는 계속 동작합니다. `inheritLayerBehindDefaultsForMissingRotations` 플래그는 현재 리졸버가 결과에 반영하지 않으므로 신규 XML에 적지 않아도 됩니다(기존 XML에 남아 있어도 동작에는 영향이 없습니다).

## 11. 방향별 렌더링 설정

Manager는 Pawn의 바라보는 방향에 따라 의류의 몸통/머리 뒤 배치(Behind), 의류 사이의 그리기 순서(Render Order), 표시 여부(Visibility)를 개별적으로 제어합니다. 방향은 Pawn의 facing 기준이며 **North**는 후면, **South**는 정면, **East**와 **West**는 양쪽 측면입니다. 단, 크롤링 중 머리가 뒤집히는 경우에는 실제 의류 렌더 워커의 `LayerFor`가 사용하는 유효 방향을 따릅니다. 남향 크롤링에서는 바닐라가 `facing=North`, `flipHead=true`로 바꾸므로 머리 의류와 `oppositeFacingLayerWhenFlipped=true`인 몸통 의류는 방향별 Behind/Render Order를 South 기준으로 판정합니다. 해당 속성이 없는 몸통 의류는 North를 유지합니다.

각 설정은 ApparelLayerDef에서 기본값으로 제공할 수 있고, 개별 의류의 ThingDef에서 덮어쓸 수 있습니다. 권장 표기법은 통합 클래스 `Lilly.ALM.RenderExtension`입니다. 레거시 표기법(`behindByRotation` 등 항목 목록)도 계속 지원됩니다.

### 11.1 방향별 Behind

**Behind=true**는 해당 의류를 자신의 머리 또는 몸통 렌더 중심 뒤에 배치합니다. 이것은 다른 의류와의 상대 순서가 아니라 Pawn의 기본 머리/몸통 그래픽과의 관계입니다. 망토와 외투, 가슴/등 악세서리 사이의 순서는 **renderOrder**를 사용하세요.

통합 표기법 예시:

~~~xml
<modExtensions>
  <li Class="Lilly.ALM.RenderExtension" MayRequire="Lilly.ApparelLayerManager">
    <areas>BackAccessory</areas>
    <behind>false</behind>
    <northBehind>true</northBehind>
    <southBehind>false</southBehind>
  </li>
</modExtensions>
~~~

지원 필드:
- **behind**: 모든 방향에 적용하는 공통 기본값.
- **northBehind / eastBehind / southBehind / westBehind**: 지정한 방향에서만 공통값을 덮어씁니다. 항목이 없는 방향은 공통값, 그 다음 레이어 방향값을 따릅니다.

레거시 표기법도 동일하게 동작합니다:

~~~xml
<modExtensions>
  <li Class="Lilly.ApparelLayerManager.ApparelRenderCoverageExtension">
    <areas>
      <li>BackAccessory</li>
    </areas>
    <Behind>false</Behind>
    <behindByRotation>
      <li>
        <rotation>North</rotation>
        <behind>true</behind>
      </li>
      <li>
        <rotation>South</rotation>
        <behind>false</behind>
      </li>
    </behindByRotation>
  </li>
</modExtensions>
~~~

ThingDef Extension이 없으면 마지막 ApparelLayerDef의 Manager 사용자 설정 방향값, 모드가 제공한 방향값, 공통 Behind 순으로 적용합니다. ThingDef Extension이 있으면 해당 Extension의 공통/방향별 Behind가 우선합니다. Manager의 레이어 기본값 편집 창에서도 공통값과 네 방향의 Behind를 각각 저장할 수 있습니다. 방향별 편집은 **공통값 사용 → 몸통/머리 뒤 → 일반 순서**로 순환합니다.

### 11.2 방향별 Render Order

**renderOrder**는 Pawn 렌더 레이어 숫자(0~100)를 직접 지정합니다. 값이 클수록 앞에 그려집니다. 방향별 값은 공통값을 해당 방향에서 덮어씁니다. 모든 방향의 값이 없으면 바닐라의 노드 레이어와 **DrawData.LayerForRot** 처리를 그대로 사용합니다.

통합 표기법 예시:

~~~xml
<modExtensions>
  <li Class="Lilly.ALM.RenderExtension" MayRequire="Lilly.ApparelLayerManager">
    <areas>BackAccessory</areas>
    <renderOrder>40</renderOrder>
    <northOrder>70</northOrder>
    <southOrder>30</southOrder>
  </li>
</modExtensions>
~~~

레거시 표기법(`renderOrderByRotation` 항목 목록)도 계속 지원됩니다.

적용 우선순위는 ThingDef 방향별 값 → ThingDef 공통값 → 마지막 ApparelLayerDef 방향별 기본값 → 레이어 공통 기본값 → 바닐라입니다. **Behind=true**인 방향에서는 최종 순서가 몸통/머리 뒤쪽으로 제한됩니다.

### 11.3 방향별 표시 여부

**visibilityByRotation**의 **visible=false**는 해당 방향에서 해당 의류 렌더 노드를 생략합니다. 항목이 없는 방향은 레이어 기본값을 따르고, 기본값도 없으면 표시합니다. 이 필드는 통합 클래스에 포함하지 않았으므로 레거시 클래스를 사용하세요.

~~~xml
<modExtensions>
  <li Class="Lilly.ApparelLayerManager.ApparelRenderCoverageExtension">
    <visibilityByRotation>
      <li>
        <rotation>North</rotation>
        <visible>false</visible>
      </li>
    </visibilityByRotation>
  </li>
</modExtensions>
~~~

의류 노드를 그리지 않으면 해당 의류 렌더 노드의 자식도 생성되지 않습니다. 의류에 자체 장식 자식 노드가 있는 경우 이 동작을 고려하세요.

### 11.4 순서 예시: 외투와 망토

정렬값은 먼저 그려지는 뒤쪽 의류에서 나중에 그려지는 앞쪽 의류 순으로 커집니다. 사용자가 설명한 착용 예시는 다음처럼 표현할 수 있습니다.

| Pawn 방향 | 먼저 그리기 → 나중에 그리기 | Render Order 예시 |
|---|---|---|
| 정면 (South) | 등 악세서리 → 망토 → 외투 | 30 → 40 → 50 |
| 후면 (North) | 외투 → 망토 → 등 악세서리 | 30 → 40 → 50 |
| 측면 (East/West) | 외투 → 망토 → 가슴/등 악세서리 | 30 → 40 → 50 |

값이 클수록 앞에 표시됩니다. 외투가 특정 방향에서 보이지 않아야 하면 해당 방향의 **visibilityByRotation**에 **visible=false**를 지정합니다. 순서 숫자를 지정하지 않은 의류는 바닐라 정렬을 유지하므로, 커스텀 순서를 쓰는 그룹 안의 모든 의류에 일관된 숫자 체계를 지정하는 편이 안전합니다.

### 11.5 공개 API

~~~csharp
using Lilly.ApparelLayerManager;
using RimWorld;
using Verse;

bool behind = ApparelRenderCoverageUtility.IsBehind(apparel, Rot4.North);
bool visible = ApparelRenderCoverageUtility.IsVisibleInRotation(apparel, Rot4.North);

int order;
if (ApparelRenderCoverageUtility.TryGetRenderOrder(apparel, Rot4.North, out order))
{
    // 'order' is an absolute pawn render-layer value from 0 to 100.
}
~~~

- **IsBehind(Apparel, Rot4)**: 특정 방향의 Behind 최종값을 반환합니다.
- **TryGetRenderOrder(Apparel, Rot4, out int)**: 방향별 최종 렌더 레이어를 반환합니다. false이면 바닐라 순서를 유지해야 합니다.
- **IsVisibleInRotation(Apparel, Rot4)**: 특정 방향에서 의류를 표시할지 반환합니다.

이 값은 렌더링 전용입니다. 의류 착용 가능성, 의류 레이어 충돌, 방어력, 보온성, 제작, 인벤토리 및 세이브 데이터는 수정하지 않습니다.
