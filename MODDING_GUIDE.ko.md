# Lilly Apparel Layer Manager - 모더 통합 가이드

> **개발 중 API 안내:** 데이터 타입, 설정 저장, Mod Options 편집 UI, 커스텀 머리 레이어 분류, Behind 깊이 및 의미 영역 기반 가림 코드는 구현되어 있습니다. 가림은 동일 렌더 중심에서 더 큰 drawOrder의 비-Behind 의류가 하위 의류의 모든 영역을 포함할 때만 적용됩니다. 실제 게임의 네 방향 렌더링 및 다른 모드 조합 검증은 아직 완료되지 않았으므로, 검증이 끝나기 전에는 이 기능에 의존하는 모드를 Workshop이나 정식 릴리스로 배포하지 마세요.

## 1. 지원 환경 및 의존성

- 대상 게임: RimWorld 1.7
- Manager PackageId: `Lilly.ApparelLayerManager`
- 현재 제공하는 데이터 확장 클래스: `Lilly.ApparelLayerManager.ApparelRenderCoverageExtension`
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

## 2. ThingDef에 가림 영역 지정

의류 ThingDef의 `modExtensions`에 다음 클래스를 추가합니다.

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

- `areas`: 해당 의류가 가리는 의미 영역 목록입니다. 여러 영역을 지정할 수 있습니다.
- `Behind`: 해당 의류를 같은 머리/몸통 렌더 중심의 기본 폰 그래픽 뒤에 배치하도록 요청합니다.
- `areas`를 비우면 가림 영역이 없는 명시적 예외가 됩니다. ApparelLayerDef 기본값으로 돌아가지 않습니다.
- `Behind`를 생략하면 C# bool 기본값인 `false`입니다.
- 확장 자체를 생략하면 Mod Options의 ApparelLayerDef별 기본값 또는 전역 Extension 없는 의류 처리 옵션을 사용합니다.

## 3. 지원 영역 ID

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

## 4. 권장 예제

### 등 악세서리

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

### 가슴 악세서리

```xml
<modExtensions>
  <li Class="Lilly.ApparelLayerManager.ApparelRenderCoverageExtension">
    <areas>
      <li>ChestAccessory</li>
    </areas>
  </li>
</modExtensions>
```

### 상의와 하의 영역을 모두 덮는 외투

```xml
<modExtensions>
  <li Class="Lilly.ApparelLayerManager.ApparelRenderCoverageExtension">
    <areas>
      <li>TorsoUpper</li>
      <li>TorsoLower</li>
    </areas>
  </li>
</modExtensions>
```

위 예시는 XML 스키마 예시입니다. Behind는 Harmony 렌더 워커의 최종 고도 계산 후처리에, 영역 가림은 PawnRenderTree의 요청 캐시 후처리에 연결되어 있습니다. 영역 가림은 가려지는 Apparel 노드 자신의 그래픽 요청만 제거하며 자식 노드 요청은 보존합니다. 실제 게임 렌더링 검증은 진행 중입니다.

## 5. 확장이 없는 의류

ThingDef에 확장이 없으면 사용자의 Manager 설정이 적용됩니다.

1. 전역 옵션 **Extension이 없는 의류는 전체 영역을 가리는 것으로 취급**이 켜져 있으면 해당 머리/몸통 렌더 중심의 전체 영역으로 간주합니다.
2. 전역 옵션이 꺼져 있으면 의류의 모든 `apparel.layers`에 설정된 기본 영역을 합집합으로 사용합니다.
3. 연결된 레이어 기본 영역이 하나도 없으면 가림 영역이 없는 것으로 취급합니다.
4. 확장이 없는 의류의 Behind 값은 `apparel.layers`의 마지막 ApparelLayerDef(`LastLayer`) 기본값을 사용합니다. 여러 레이어가 있어도 Behind fallback은 마지막 레이어 하나이며 전역 전체 가림 옵션과 독립적입니다.

ThingDef 확장이 있으면 확장의 `Behind` 값이 항상 우선합니다. 명시적인 `false`도 레이어 기본값을 덮어씁니다.

초기 바닐라 기본값:

| ApparelLayerDef | 초기 영역 | Behind |
|---|---|---|
| `OnSkin` | 미설정 | false |
| `Middle` | `TorsoUpper`, `TorsoLower` | true |
| `Shell` | `TorsoUpper`, `TorsoLower` | true |
| `Belt` | `WaistAccessory` | false |
| `Overhead` | `HeadTop` | false |
| `EyeCover` | `Eyes` | false |

이는 레이어 단위 시작값입니다. 특정 의류의 영역이 다르면 ThingDef 확장으로 명시적인 예외를 지정하세요.

## 6. 커스텀 머리 레이어

바닐라 `Overhead`와 `EyeCover`는 항상 머리 렌더 중심으로 취급합니다.

기본 커스텀 패턴은 다음과 같습니다.

- `*_Overhead`
- `*_EyeCover`

따라서 DefName을 `MyMod_Overhead` 또는 `MyMod_EyeCover`로 지정한 커스텀 ApparelLayerDef를 기본 머리 레이어 규칙에 연결할 수 있습니다. 패턴은 사용자가 Mod Options에서 변경할 수 있으므로 모더는 기본 규칙을 전제로만 사용하고, 사용자 설정 변경 가능성을 안내해야 합니다.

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

## 7. 가림 판정 규칙

- 의류 렌더 우선순위는 각 의류의 마지막 ApparelLayerDef(`LastLayer.drawOrder`)를 사용합니다. 숫자가 더 큰 레이어가 가림을 적용할 수 있는 앞쪽 의류입니다.
- 가림 주체는 `Behind=false`인 의류만 해당합니다. 더 높은 drawOrder의 비-Behind 의류가 같은 머리/몸통 중심에 있는 하위 의류의 영역을 전부 포함하면 하위 의류의 그래픽 요청을 생략합니다.
- 영역 집합이 정확히 같아도 완전 포함이므로 생략합니다. 일부 영역만 겹치면 하위 의류 전체를 생략하지 않습니다. drawOrder가 같으면 서로 숨기지 않습니다.
- Behind 의류는 가림 주체가 되지 않지만 더 높은 일반 의류의 영역이 자신의 영역을 전부 포함하면 가려질 수 있습니다.
- 빈 영역 집합은 가림 주체나 대상이 아닙니다. 머리와 몸통 영역은 서로 가리지 않습니다.
- 렌더 요청은 PawnRenderTree의 캐시가 만들어진 뒤 처리합니다. 가려진 Apparel 노드 자신의 그래픽 요청만 제거하고 자식 노드 요청과 다른 렌더 노드는 보존합니다. 설정 또는 drawOrder가 바뀌면 Pawn 그래픽 캐시를 무효화해 다시 판정합니다.

## 8. 동작상 한계

- 가림 판정은 의미 영역의 완전 포함 규칙을 사용합니다. 실제 투명 픽셀, 방향별 실루엣, 텍스처 마스크를 분석하지 않습니다.
- 머리 영역과 몸통 영역은 별개의 렌더 중심이며 서로 가리지 않습니다.
- 이 API는 렌더링 전용입니다. 착용 가능 여부, 레이어 충돌, 방어력, 보온성, 제작, 인벤토리, 세이브 데이터는 변경하지 않습니다.
- 같은 drawOrder 항목은 서로 가리지 않습니다. 부분 영역 겹침만으로 의류 전체를 숨기지 않습니다.
- 실제 배포 전에 네 방향, 초상화, 침대, 크롤링, 변형된 Pawn 렌더 트리 및 다른 렌더 패치 모드와 조합을 테스트해야 합니다.

## 9. API 변경 정책

이 문서의 XML 클래스 이름, enum 식별자 및 필드명은 외부 Def에서 사용하는 공개 계약입니다. 이름을 변경하거나 영역 값을 제거할 때는 호환성 영향을 검토하고 이 문서와 소비 모드 예제를 같은 변경에서 갱신합니다. 공개 C# 유틸리티 API가 추가되면 이 문서에 메서드 시그니처와 사용 조건을 함께 기록합니다.
