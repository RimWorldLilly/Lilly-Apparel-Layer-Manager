# Lilly Apparel Layer Manager 개발 계획

## 계획서 관리
- 갱신일: 2027-01-01
- PackageId: Lilly.ApparelLayerManager
- 저장소: https://github.com/RimWorldLilly/Lilly-Apparel-Layer-Manager
- 기본 브랜치: main
- 대상 게임: RimWorld 1.7 전용
- 빌드: .NET SDK 10
- 작업 방식: 이 문서의 단계를 하나씩 진행한다. 각 단계의 구현과 빌드를 확인한 뒤 다음 단계로 넘어간다.
- 현재 상태: 기존 drawOrder 관리, 데이터/UI, 머리 레이어 분류, Behind 및 Stage 6 의미 영역 가림 코드가 구현되어 있다. CI 빌드와 실제 게임 렌더링 검증은 별도 상태로 관리한다.

## 1. 목표와 범위

기존 Lilly Apparel Layer Manager 저장소를 독립적인 의류 레이어 및 렌더링 관리자 모드로 확장한다.

모드가 소유할 기능:
- 모든 로드된 ApparelLayerDef의 drawOrder 편집
- ApparelLayerDef별 기본 가림 영역 및 뒤쪽 렌더링 설정
- ThingDef에 선택적으로 선언하는 ApparelRenderCoverageExtension 지원
- 우선순위와 가림 영역에 따른 하위 의류 렌더 생략
- 뒤쪽(Behind) 의류를 머리/몸통의 올바른 렌더 중심 뒤에 배치
- 사용자 지정 와일드카드 패턴으로 머리 장착 레이어 분류
- 위 설정을 Mod Options에서 구성하고 세이브에 보존

렌더링 제어는 화면 표시만 변경한다. 의류 착용 상태, 방어력, 능력치, 보온성, 인벤토리, 제작, 저장 데이터 및 게임 로직은 변경하지 않는다.

제외:
- ThingDef별 drawOrder 편집
- 의류 Def의 apparel.layers 자동 변경
- bodyPartGroups를 가림 영역을 추정하는 근거로 사용하는 것
- 텍스처의 실제 투명 픽셀을 분석하는 픽셀 단위 가림 판정
- RimWorld 1.6 이하 지원

## 2. 이미 구현된 기존 기능

기존 기능은 새 기능을 추가해도 보존한다.

- ApparelLayerDef를 소유 모드별로 탐색한다.
- 선택한 레이어의 원본 drawOrder와 편집값을 표시한다.
- 즉시 적용과 변경 취소를 제공한다. 순서 초기화는 drawOrder override만 제거하고 렌더링 기본값은 유지한다.
- 선택한 레이어를 사용하는 ThingDef를 아이콘 그리드로 표시한다.
- 설정을 DefName 기준으로 저장하고 게임 시작 시 적용한다.
- 현재 Pawn의 착용 의류 정렬 및 렌더 캐시, Building_OutfitStand 그래픽 캐시를 갱신한다.
- 현재 로드되지 않은 모드의 저장 설정은 제거하지 않는다.

통합 창의 4열 구조(모드 / 레이어·drawOrder / 선택 레이어의 렌더링 기본값 / 의류 아이콘)로 drawOrder와 렌더링 기본값을 함께 편집한다.

## 3. 가림 영역 데이터 모델

### 3.1 ThingDef의 선택적 확장 속성

각 의류 ThingDef에 다음 DefModExtension을 선택적으로 선언할 수 있게 한다.

```xml
<modExtensions>
  <li Class="Lilly.ApparelLayerManager.ApparelRenderCoverageExtension">
    <areas>
      <li>TorsoUpper</li>
      <li>TorsoLower</li>
    </areas>
    <Behind>true</Behind>
  </li>
</modExtensions>
```

확장 클래스는 Lilly Apparel Layer Manager 어셈블리에 제공한다. 확장 속성은 다음 두 값으로 구성한다.
- `areas`: 가리는 영역의 목록. 여러 개 지정 가능.
- `Behind`: 의류를 해당 머리/몸통 렌더 중심 뒤에 배치할지 여부.

ThingDef 확장에 `areas` 요소가 명시되면 ThingDef 전용 영역으로 사용한다. XML에서 `areas` 요소 자체를 생략하면 null로 유지되어 모든 `apparel.layers`의 Def 기본 영역을 합집합으로 상속한다. `<areas />`처럼 요소를 명시하고 비우면 가림 영역 없음으로 처리한다. ThingDef 확장 자체가 없을 때만 전역 전체 영역 옵션을 적용한다.

### 3.2 의미 영역 목록

초기 영역은 다음과 같이 분리한다.

| 좌표 영역 | 속성 ID | 표시 의미 |
|---|---|---|
| 몸통 | `TorsoUpper` | 상의 영역 |
| 몸통 | `TorsoLower` | 하의 영역 |
| 몸통 | `ChestAccessory` | 가슴 악세서리 영역 |
| 몸통 | `WaistAccessory` | 허리 악세서리 영역 |
| 몸통 | `BackAccessory` | 등 악세서리 영역 |
| 머리 | `Eyes` | 눈 영역 |
| 머리 | `Ears` | 귀 영역 |
| 머리 | `HeadTop` | 머리 위/모자 영역 |

영역 ID는 실제 텍스처 픽셀을 측정하는 값이 아니라 모드가 정의한 의미적 가림 영역이다. 영역이 동일하거나 한쪽 목록이 다른 쪽의 모든 영역을 포함하면 완전 가림으로 판정할 수 있다.

머리와 몸통은 서로 다른 렌더 중심 좌표를 사용한다. 하나의 의류가 머리와 몸통 양쪽 중심에 동시에 속하는 구조가 아니므로 두 좌표 영역을 섞어 판정하지 않는다. 전체 가림 기본값도 해당 의류가 속한 좌표 영역 안에서만 적용한다.

### 3.3 바닐라 RimWorld 1.7 ApparelLayerDef 조사 및 초기 기본값

바닐라 Core에는 아래 6개 ApparelLayerDef가 있다. DefOf 선언은 RimWorldLib의 `ApparelLayerDefOf`에서 확인하고, 레이어 순서/용도 및 실제 점유 부위는 RimWorld Wiki의 Apparel layers 표와 대조했다.

| DefName | 표시명 | drawOrder | 바닐라에서의 용도/점유 영역 | Manager 초기 가림 영역 | Behind 기본값 |
|---|---|---:|---|---|---|
| `OnSkin` | Skin | 0 | 가장 안쪽 의류 레이어. 어깨, 팔, 몸통, 다리 등에 사용되며 바지와 셔츠가 모두 사용 가능 | 미설정 | false |
| `Middle` | Middle | 100 | 두 번째 의류 레이어. 상의와 하의 의류 모두 사용 가능 | `TorsoUpper`, `TorsoLower` | true |
| `Shell` | Outer | 200 | 외투/갑옷 등에 쓰이는 바깥 의류 레이어. 상의와 하의 의류 모두 사용 가능 | `TorsoUpper`, `TorsoLower` | true |
| `Belt` | Utility | 300 | 의류와 별도로 착용하는 유틸리티 슬롯. 바닐라 부위 표에서는 허리(Waist)에 대응 | `WaistAccessory` | false |
| `Overhead` | Headgear | 400 | 모자/헬멧 등 머리 장비. Upper Head 또는 Full Head를 점유하며 귀를 포함할 수 있음 | `HeadTop` (Ears 미설정) | false |
| `EyeCover` | Eyes | 500 | 안대 등 눈 슬롯 장비 | `Eyes` | false |

초기 기본값 선정 근거와 제한:
- `OnSkin`은 레이어 자체가 상의/하의를 구분하지 않고 같은 레이어에 셔츠와 바지가 모두 존재하므로 초기 가림 영역을 미설정으로 둔다. `Middle`과 `Shell`은 두 레이어 모두 상의와 하의로 취급하도록 지정했으므로 각각 `TorsoUpper`와 `TorsoLower`를 기본 선택한다. 이는 레이어 단위의 공통 규칙이며 개별 의류의 실제 실루엣을 분석한 결과가 아니다. 특정 의류만 상의 또는 하의로 제한하거나 액세서리 영역을 별도로 지정하려면 ThingDef의 `ApparelRenderCoverageExtension`을 사용한다.
- `Middle`과 `Shell`은 기본 영역 집합이 동일하고 `drawOrder`도 다르므로, 렌더 파이프라인 조사에서 앞/뒤 방향을 확정한 뒤 앞쪽 레이어가 뒤쪽 레이어의 전체 렌더를 생략하는 결과가 발생할 수 있음을 검증한다. 이것은 현재의 완전 포함 가림 규칙에서 예상되는 결과다. 특정 의류를 겹쳐 표시해야 한다면 ThingDef 확장 속성으로 해당 의류의 영역을 더 좁게 지정하거나 비워야 한다.
- `Belt`는 바닐라 부위 표에서 Waist에 해당하므로 `WaistAccessory`를 초기 선택한다. 다만 모든 유틸리티 장비가 같은 그래픽 위치를 사용하는 것은 아니므로, 등 장비 등 예외는 ThingDef 확장 속성 또는 사용자 조정으로 처리한다.
- `Overhead`는 Upper Head와 Full Head를 사용하는 머리 장비 레이어다. Full Head/Upper Head에 귀가 포함될 수 있지만 모든 모자 그래픽이 귀를 덮는 것은 아니며 레이어만으로 개별 장비를 구분할 수 없다. 따라서 안전한 기본값은 `HeadTop`만 선택하고 `Ears`는 미설정으로 둔다. 귀까지 덮는 헬멧/후드는 ThingDef 확장 속성 또는 사용자의 레이어별 설정으로 명시한다. `Eyes`는 별도의 바닐라 `EyeCover` 슬롯을 위해 여기에 포함하지 않는다.
- `EyeCover`는 눈 슬롯이므로 `Eyes`만 초기 선택한다.
- `OnSkin`, `Belt`, `Overhead`, `EyeCover`의 `Behind` 기본값은 false다. `Middle`과 `Shell`은 사용자가 몸통 뒤쪽 렌더링 대상으로 지정했으므로 `Behind=true`로 시작한다. 이 두 레이어는 가림 영역(TorsoUpper/TorsoLower)과 무관하게 몸통 렌더 중심 뒤쪽에 배치된다.
- 이 값들은 최초 설치 시 사용할 시작 프리셋이다. 사용자가 Mod Options에서 변경할 수 있으며 XML `ApparelRenderCoverageExtension`이 있는 ThingDef의 설정을 덮어쓰지 않는다.
- 미설정 레이어는 가림 영역이 없는 상태로 취급한다. 전역 'Extension 없는 의류 전체 가림' 옵션을 켜면 이 기본 영역 값과 무관하게 해당 머리/몸통 좌표 영역 전체를 가리는 별도 규칙이 적용된다.

조사 근거:
- `ApparelLayerDefOf`의 6개 Core DefOf: https://github.com/RimWorldLilly/RimWorldLib/blob/main/Assembly-CSharp/RimWorld/ApparelLayerDefOf.cs
- `ApparelLayerDef.drawOrder` 필드: https://github.com/RimWorldLilly/RimWorldLib/blob/main/Assembly-CSharp/Verse/ApparelLayerDef.cs
- 레이어의 목적, drawOrder, 각 레이어와 신체 부위의 관계: https://rimworldwiki.com/wiki/Apparel_layers
- 레이어 이름별 drawOrder 값: https://rimworldwiki.com/wiki/Property:Layer

## 4. 가림 영역 기본값 및 우선순위

### 4.1 ApparelLayerDef 기본값

각 ApparelLayerDef는 `ApparelLayerRenderDefaultsExtension`을 통해 공통 가림 영역과 Behind 기본값을 제공한다. 모드가 정의한 레이어라면 해당 ApparelLayerDef의 Def XML에 선언한다. 바닐라 Core 레이어의 초기값은 `Patches/ApparelLayerRenderDefaults.xml`에서 같은 확장을 추가하는 방식으로 제공한다.

Manager Mod Options는 레이어별 사용자 오버라이드만 ModSettings에 저장한다. 사용자가 오버라이드를 제거하면 해당 Def의 기본값으로 복귀한다. Manager는 기본 가림 영역을 C#의 DefName switch 또는 최초 설치용 설정 seed로 만들지 않는다.

레이어 기본값의 소스 우선순위:
1. Manager Mod Options의 사용자 오버라이드
2. 해당 ApparelLayerDef의 `ApparelLayerRenderDefaultsExtension`
3. 어느 쪽에도 선언이 없으면 가림 영역 없음 및 Behind=false

### 4.2 ThingDef의 영역 설정

`ApparelRenderCoverageExtension`에서 `areas` 필드를 다음과 같이 해석한다.

- 요소가 없으면 C# 필드는 null이며, 모든 `apparel.layers`의 기본 가림 영역을 합집합으로 상속한다.
- 영역 항목이 있는 목록이면 ThingDef의 명시적 영역으로 사용한다.
- 요소를 명시하되 비운 `<areas />`는 빈 목록이므로 가림 영역 없음이다. 레이어 기본값으로 fallback하지 않는다.

따라서 하나의 의류가 여러 레이어를 사용하더라도 영역을 직접 지정하지 않았다면 모든 레이어 Def 기본값을 합집합으로 받는다. 사용자 오버라이드는 각 레이어의 Def 기본값을 대체한 후 이 합집합에 반영된다.

### 4.3 ThingDef Extension 없는 의류의 전체 영역 옵션

전역 옵션 **ApparelRenderCoverageExtension이 없는 의류는 전체 영역을 가리는 것으로 취급**은 ThingDef 확장 자체가 없을 때만 적용한다.

- 켜져 있으면 해당 의류의 머리/몸통 렌더 중심에서 가능한 의미 영역 전체를 사용한다.
- 꺼져 있으면 연결된 모든 `apparel.layers` 기본 영역을 합집합으로 사용한다.
- ThingDef 확장이 있지만 `areas` 요소가 생략된 경우에는 전역 옵션을 사용하지 않고 레이어 기본 영역 합집합을 적용한다.
- ThingDef 확장이 있고 `areas`가 명시된 경우에는 전역 옵션과 레이어 기본값을 모두 무시하고 ThingDef 목록만 사용한다.

### 4.4 Behind 기본값

Behind는 의미 영역과 독립된 렌더 깊이 설정이다. ThingDef 확장이 있으면 ThingDef의 공통/방향별 Behind 값이 우선한다. ThingDef 확장이 없으면 `apparel.layers`의 마지막 ApparelLayerDef(`LastLayer`) 설정을 사용한다. 전역 전체 영역 옵션은 Behind 판정에 영향을 주지 않는다.

## 5. 가림 판정 규칙

- 의류별 최종 렌더 우선순위는 기존 ApparelLayerDef.drawOrder를 사용한다.
- ThingDef별 우선순위 값은 추가하지 않는다.
- 더 앞에서 그려지는 의류의 가림 영역이 뒤쪽 의류의 가림 영역을 전부 포함하면 뒤쪽 의류의 렌더 노드를 생략한다.
- 영역이 정확히 같아도 완전 가림으로 처리한다.
- 상위 의류의 영역이 일부만 겹치면 하위 의류 전체를 생략하지 않는다.
- 하위 의류가 여러 영역을 가지면 상위 의류가 그 영역을 모두 포함해야 생략한다.
- 우선순위가 같으면 서로 숨기지 않는다.
- Behind=true 의류는 일반 앞쪽 가림 판정의 가림 주체가 되지 않는다.
- 영역 정보가 없거나 판정할 수 없으면 안전하게 그린다. 정보 부족만으로 의류를 생략하지 않는다.
- 숨김은 PawnRenderNode의 렌더링 단계에서만 적용하며 Apparel 인스턴스를 제거하거나 착용 상태를 변경하지 않는다.

바닐라 `Pawn_ApparelTracker`는 LastLayer.drawOrder 오름차순으로 의류를 정렬한다. Stage 6의 우선순위 정책은 숫자가 더 큰 drawOrder를 앞쪽 가림 주체로 해석한다. 실제 렌더 깊이와 네 방향의 시각적 결과는 게임 내 테스트로 별도 확인한다.

## 6. Behind 렌더링 규칙

`Behind`는 가림 영역과 독립된 깊이 설정이다.

- 몸통 중심 의류에서 Behind=true이면 폰 몸통과 일반 몸통 의류보다 뒤에 그린다. 등 악세서리는 항상 몸통과 옷의 뒤쪽에 표시한다.
- 머리 중심 의류에서 Behind=true이면 폰 머리와 일반 머리 의류보다 뒤에 그린다.
- 머리/몸통 분류는 아래의 바닐라 레이어 및 와일드카드 판정 결과를 사용한다.
- 서로 다른 중심 좌표를 유지한다. 머리 뒤 장식을 몸통 좌표로 옮기거나 등 장식을 머리 좌표로 옮기지 않는다.
- Behind=true 자체는 다른 의류를 가리는 영역을 추가하지 않는다.
- Behind=false 또는 기본값이면 기존 vanilla 및 모드의 렌더 순서를 유지한다.
- 방향별 Behind와 Render Order는 원시 `PawnDrawParms.facing` 대신 해당 의류 워커가 `LayerFor`에서 사용하는 유효 방향을 공유한다. 남향 크롤링의 `flipHead`에서는 머리 워커와 반대 방향 레이어를 사용하는 몸통 워커의 방향 인덱스를 반전한다.

구현 전 렌더 노드의 부모 태그, LayerFor/Altitude 계산, 방향별 렌더링을 조사한다. 임의의 전역 고정값으로 모든 노드를 이동해 중심 좌표와 기존 방향별 순서를 깨뜨리지 않는다.

## 7. 머리 레이어 와일드카드 판정

바닐라의 다음 레이어는 항상 머리 장착 레이어로 취급한다.
- ApparelLayerDefOf.Overhead
- ApparelLayerDefOf.EyeCover

그 외 커스텀 레이어는 Mod Options에 저장된 와일드카드 패턴으로 판정한다.

외부 모더용 공개 문서는 `MODDING_GUIDE.ko.md`와 `MODDING_GUIDE.en.md`로 제공한다. 구현된 공개 XML 확장, enum 식별자, C# API, 의존성·로드 순서, 우선순위, 예제 및 한계를 실제 코드와 대조해 작성한다. 공개 API 또는 XML 스키마가 바뀌면 두 가이드와 README 링크를 같은 변경에서 갱신한다.

기본 패턴:
- `*_Overhead`
- `*_EyeCover`

패턴 규칙:
- `*`: 문자 수에 제한 없이 임의 문자열
- `?`: 임의의 한 문자
- 대소문자 구분 없이 DefName 전체와 비교
- 정규식이 아닌 단순 glob 패턴으로 처리
- 패턴 추가, 편집, 삭제, 기본값 복원을 지원
- 바닐라 Overhead/EyeCover 판정은 사용자 패턴과 관계없이 유지

머리 레이어로 분류된 의류는 vanilla 머리 장착 렌더 노드 경로 및 머리 중심 좌표를 사용하도록 한다. 이 기능은 Harmony 3.0 기반 RimWorld 1.7 렌더 노드 패치가 필요하다.

## 8. Mod Options 메인 레이아웃

Mod Options는 짧은 진입 화면으로 유지한다.

### A. 레이어 순서 및 렌더링 편집
- **레이어 순서 및 의류 목록 열기** 버튼으로 통합 편집창을 연다.
- 하나의 편집창에서 drawOrder와 ApparelLayerDef별 렌더링 기본값을 함께 편집한다.
- 개별 렌더링 기본값 편집창은 사용하지 않는다.

### B. 렌더링 기본 동작
- 전역 체크박스: **Extension이 없는 의류는 전체 영역을 가리는 것으로 취급**
- 툴팁과 상시 표시 설명으로 이 옵션이 ApparelLayerDef 기본 가림 영역보다 우선하고, 해당 의류의 머리/몸통 중심 내부에서만 적용된다는 점을 설명한다.

### C. 머리 레이어 판정
- **머리 레이어 패턴 편집** 버튼
- 현재 등록된 패턴 수 또는 기본 패턴을 간략히 표시한다.
- 패턴 편집창에서 추가, 수정, 삭제, 기본값 복원을 지원한다.

메인 옵션 화면은 세로로 짧게 유지한다. 전역 체크박스는 오른쪽 설명 라벨과 툴팁을 사용한다. 긴 패턴 목록만 별도 창의 독립 스크롤로 제공한다.

### 8.1 통합 4열 레이어 관리자

- 왼쪽: 전체 모드 및 레이어 소유 모드 목록
- 중앙 왼쪽: 레이어 이름, 원본 drawOrder, 편집 drawOrder
- 중앙 오른쪽: 선택 레이어의 렌더링 기본값(몸통 5개 영역, 머리 3개 영역, 공통 Behind, North/East/South/West 방향별 Behind, 기본값 출처 및 사용자 override 제거)
- 가장 오른쪽: 선택한 ApparelLayerDef를 사용하는 의류 아이콘 그리드
- 네 영역은 필요한 검색/스크롤을 독립적으로 유지한다.
- 의류 아이콘 그리드는 체크박스 없이 항목 자체를 시각화하고 선택 상태를 명확히 표시한다.

### 8.2 통합 편집/저장 동작

- 렌더링 기본값은 레이어 선택과 무관하게 DefName별 draft를 유지한다.
- **적용**은 drawOrder 입력을 검증한 뒤 drawOrder override와 변경된 렌더링 기본값을 함께 저장한다.
- **변경 취소**는 drawOrder 및 렌더링 기본값 draft를 마지막 적용 상태로 되돌린다.
- **순서 초기화**는 drawOrder override만 제거한다. 렌더링 기본값과 ThingDef XML 확장은 변경하지 않는다.
- 렌더링 기본값의 **규칙 제거**는 Manager 사용자 override만 제거하고, 해당 모드가 제공한 기본값 또는 Manager 내장 기본 추천값으로 돌아간다.
- 저장 완료 후 렌더링 규칙 snapshot과 관련 Pawn 렌더 캐시를 갱신한다.
- 체크박스는 왼쪽, 텍스트는 오른쪽에 배치한다. 긴 기본값 편집 내용은 해당 열의 독립 스크롤로 표시한다.

### 8.3 머리 레이어 패턴 편집창
- 현재 패턴 목록, 패턴 편집 입력란, 추가/삭제 기능
- `*`와 `?` 사용 예제
- 기본 패턴 복원
- 중복 패턴 제거 및 빈 문자열 거부
- 저장 후 머리 렌더 분류 캐시와 관련 Pawn 렌더 트리를 갱신한다.

## 9. 설정 저장 및 호환성

- drawOrder override, ApparelLayerDef 기본값, 전역 Extension 없음 처리 옵션, 머리 레이어 패턴을 ModSettings에 저장한다.
- ApparelLayerDef와 설정은 DefName 기준으로 연결한다.
- 현재 로드되지 않은 모드의 설정을 삭제하지 않는다.
- 기존 v1.0.x 설정 파일은 새 키가 없을 때 기본 동작으로 정상 로드되어야 한다.
- 기본값:
  - Extension 없는 의류 전체 가림 옵션: 꺼짐
  - 머리 레이어 패턴: `*_Overhead`, `*_EyeCover`
  - 바닐라 OnSkin: 미설정(가림 영역 없음)
  - 바닐라 Middle / Shell: TorsoUpper + TorsoLower
  - 바닐라 Belt: WaistAccessory
  - 바닐라 Overhead: HeadTop (Ears 미설정)
  - 바닐라 EyeCover: Eyes
  - 바닐라 OnSkin / Belt / Overhead / EyeCover Behind: false
  - 바닐라 Middle / Shell Behind: true
  - 그 외 모드 추가 레이어: 미설정(가림 영역 없음), Behind=false
- 기존 drawOrder 저장 데이터는 마이그레이션 없이 유지한다.

## 10. Framework 및 소비 모드 통합

새 렌더링 기능의 소유자는 Lilly Apparel Layer Manager 하나로 통일한다.

- [완료] Framework의 중복 `*_Overhead` / `*_EyeCover` 렌더 Transpiler와 해당 Mod Options 토글을 제거했다. 기존 설정 XML의 토글 키는 inert 값으로 직렬화해 호환성을 유지한다.
- [완료] Framework의 다른 공통 장비 설정 기능과 `HideBaseBodyWhenWorn` 기능은 유지했다. 레거시 `EquipmentApparelLayerUtility`는 공개 호환 API로 남기고 Manager가 로드되면 Manager 판별 API에 위임한다.
- [완료] Lilly-Clothes는 코드 판별을 Manager API로 통일하고, About.xml, csproj, Build.bat, GitHub Actions에 Manager 필수 의존성을 연결했다.
- [완료] Lilly-Clothes의 커스텀 레이어 등록은 Framework `EquipmentApparelLayerManager`로 위임하며, 프리셋 drawOrder는 Framework 공통 Extension을 사용한다.
- 다른 소비 모드의 Def 적용은 별도 단계에서 진행하며, 이 Stage 7에서는 Lilly-Clothes의 Def/XML을 변경하지 않았다.
- 기존 Framework 빌드와 Manager가 없는 설치 조합의 vanilla Overhead/EyeCover 동작을 유지하는지 실제 게임에서 확인해야 한다.



### 단계 3 UI 구현 내용

- Mod Options는 레이어 관리자 진입, 전역 전체 가림 옵션, 머리 레이어 패턴 진입의 짧은 세 구역을 유지한다.
- 레이어 관리자 창은 모드 / 레이어·drawOrder / 선택 레이어 렌더링 기본값 / 의류 아이콘의 4열 통합 레이아웃을 사용한다.
- 렌더링 기본값은 영역 8개, 공통 Behind, 방향별 Behind를 기존 규칙으로 편집한다. 선택 레이어를 바꿔도 각 DefName의 draft를 유지한다.
- 상단 적용은 drawOrder와 렌더링 기본값을 함께 저장한다. 변경 취소는 둘 다 마지막 적용값으로 복구한다. 순서 초기화는 drawOrder override만 제거한다.
- 사용자 규칙 제거는 해당 Manager override만 제거하고 모드 제공 기본값/내장 기본값을 복원한다.
- 긴 렌더링 기본값 목록은 해당 열의 별도 스크롤 영역에서 표시한다. 머리 레이어 패턴은 기존 별도 창을 유지한다.
- 실제 게임 내 화면 크기별 열 폭, 스크롤, 저장/취소 UI 조작은 별도 확인한다.

## 11. 작업 단계 및 완료 기준

한 단계씩 진행한다. 각 단계가 끝나면 구현 내용, 빌드 결과, 게임 내 검증 여부를 구분해 기록하고 다음 단계로 넘어간다.

| 단계 | 작업 | 완료 기준 | 상태 |
|---|---|---|---|
| 0 | 기존 저장소 기준 복원 및 본 계획서 확정 | 미완성 코드 없음, 기존 drawOrder 기능 보존, 요구사항 계획 문서화 | 완료 |
| 0-A | 바닐라 ApparelLayerDef 및 초기 기본값 선정 | 6개 Def 조사, 레이어별 안전 기본값과 미설정 사유 계획서 기록 | 완료 |
| 1 | RimWorld 1.7 렌더링 파이프라인 재조사 | 오름차순 정렬과 렌더 노드 경로 구분, 머리/몸통 부모 태그 및 mesh 경로, LayerFor/Altitude, 숨김 훅 부작용과 IL 패치 제한 문서화 | 완료 (실제 1.7 런타임 IL 및 렌더 방향 확인은 게임 테스트에 포함) |
| 2 | 확장 데이터 및 설정 모델 구현 | ApparelRenderCoverageExtension, 영역 enum, ApparelLayerDef 기본값, 전역 옵션, 패턴 저장 및 구버전 설정 로드. 외부 모더용 한국어/영어 MODDING_GUIDE 작성 | 완료 (GitHub Actions 빌드 성공) |
| 3 | Mod Options 메인 레이아웃과 설정 UI 구현 | 세 구역 레이아웃, 레이어 규칙 편집, 전체 가림 옵션, 머리 패턴 편집, 한/영 번역 | 코드 및 CI 빌드 완료, 실제 게임 UI 검증 대기 |
| 4 | 머리 레이어 glob 판정 및 렌더 노드 연결 | 기본/사용자 패턴 판정, 바닐라 레이어 보존, Framework와 Harmony 순서 통합, 미일치 IL 경고, 머리 중심 렌더링 | 코드 및 CI 빌드 완료, 실제 게임 내 IL/네 방향 렌더 검증 대기 |
| 5 | Behind 렌더링 | 몸통 뒤 악세서리와 머리 뒤 악세서리가 각자의 렌더 중심을 유지하며 바닐라 뒤쪽 깊이에 표시 | 코드 및 CI run #30 완료, 실제 게임 검증 대기 |
| 6 | 우선순위 기반 가림 판정 | 같은 중심에서 더 큰 drawOrder의 비-Behind 영역 집합이 하위 의류 영역을 전부 포함할 때만 하위 그래픽 요청 생략, 자식 노드 보존 | 코드 및 CI run #32~#34 성공, 실제 게임 검증 대기 |
| 7 | Framework/소비 모드 통합 | 중복 머리 렌더 패치 제거, Lilly-Clothes의 Manager API 전환 및 의존성/문서 갱신 | 코드 완료, Framework CI run #308~#310 성공, Clothes CI run #272 성공, 실제 게임 검증 대기 |
| 8 | 회귀 테스트, 문서와 릴리스 | 기존 drawOrder 동작, 설정 복원, 대량 의류, 렌더링, 모드 조합 테스트, README/About 가이드 링크 및 CI 빌드 성공 | 대기 |

## 11-A. 단계 1 렌더링 파이프라인 조사 결과

RimWorld 1.7 참조 소스에서 확인한 사항:

1. **착용 목록 정렬**: `Pawn_ApparelTracker.SortWornApparelIntoDrawOrder()`는 각 Apparel의 `def.apparel.LastLayer.drawOrder`를 비교해 오름차순으로 정렬한다. 이 목록 순서가 곧 화면 앞/뒤를 의미하지는 않는다.
2. **동적 의류 노드 생성**: `PawnRenderTree.SetupDynamicNodes()`가 `DynamicPawnRenderNodeSetup_Apparel.GetDynamicNodes()` 결과를 받아 노드와 부모를 연결한다. `ProcessApparel()`은 iterator로 구현되어 실제 조건 분기는 컴파일러 생성 `MoveNext`에 들어간다.
3. **머리/몸통 렌더 중심**: `PawnRenderNodeTagDefOf.ApparelHead`와 `ApparelBody`가 별도 노드 태그다. `PawnRenderNode_Apparel` 생성자는 `props.parentTagDef == ApparelHead`일 때 `useHeadMesh=true`로 설정하고, MeshSetFor도 머리 메시와 몸통 메시를 분리해 선택한다. 따라서 생성 이후 parent만 바꾸는 방식은 메시 중심까지 바꾸지 못할 수 있다.
4. **의류 전용 렌더 워커**: 몸통 의류는 `PawnRenderNodeWorker_Apparel_Body`, 머리 의류는 `PawnRenderNodeWorker_Apparel_Head`를 사용한다. Body 워커의 OffsetFor/ScaleFor에는 RenderAsPack의 방향·체형별 오프셋이 있으므로 이를 대체하거나 제거하지 않는다. Body LayerFor는 flipHead와 oppositeFacingLayerWhenFlipped를 고려한다. Head 워커 CanDrawNow는 Headgear 플래그와 HeadgearVisible, 초상화 설정도 검사한다.
5. **LayerFor와 altitude**: 기본 `PawnRenderNodeWorker.LayerFor`는 DrawData의 방향별 LayerForRot 또는 baseLayer에 debugLayerOffset을 더한다. AltitudeFor는 하위 워커의 TransformLayer를 거친 뒤 PawnRenderUtility.AltitudeForLayer로 변환한다. Behind 구현은 XY Offset, 메시 선택, 방향별 DrawData를 건드리지 않고 해당 렌더 중심의 기준 레이어와 비교해야 한다.
6. **숨김 훅의 부작용과 Stage 6 구현 선택**: `PawnRenderNode.AppendRequests()`는 노드 Worker.CanDrawNow가 false면 즉시 반환해 자식 노드도 순회하지 않는다. 따라서 Stage 6은 이 값을 바꾸지 않는다. 대신 `PawnRenderTree.ParallelPreDraw`가 vanilla 요청/행렬을 만든 뒤 요청 캐시에서 가려지는 `PawnRenderNode_Apparel` 자신의 요청만 제거하고 자식 및 비의류 요청을 보존한다.
7. **기존 Framework 구현 참고**: Lilly-Framework는 `AccessTools.Method(DynamicPawnRenderNodeSetup_Apparel, "ProcessApparel")`에서 `AccessTools.EnumeratorMoveNext`로 iterator MoveNext를 찾고, Overhead/EyeCover 필드 비교를 사용자 predicate로 교체한다. 이 코드는 이 Manager의 구현 참고 자료일 뿐, 독립적으로 실제 게임 렌더링까지 검증되었다고 간주하지 않는다.

구현 결정 및 미확정 사항:
- 머리 레이어 분류는 단순히 노드 parent를 사후 변경하지 않는다. 가능하면 ProcessApparel의 head/body 분기에서 분류 predicate를 바꾸어 노드 생성 시점부터 올바른 parentTagDef와 head mesh가 선택되도록 한다.
- 가림 판정은 실제 `PawnRenderNode_Apparel` 인스턴스의 Apparel ThingDef 및 그 LastLayer를 기준으로 계산한다. 단, 사용자에게 공개할 의미 영역은 bodyPartGroups에서 자동 추론하지 않는다.
- 렌더 숨김은 일반 Pawn Body/Head 노드가 아니라 Apparel 전용 노드로 한정한다. Worker.CanDrawNow의 조기 반환으로 자식 노드도 숨겨지는지 별도 검사한다.
- Behind는 머리/몸통 각각의 실제 기본 노드 LayerFor 값과 비교해 레이어만 이동한다. 앞/뒤에 해당하는 부호 및 필요한 간격은 네 방향 렌더 테스트로 확정하며, 임의의 부호나 고정 전역 altitude를 먼저 사용하지 않는다.
- 공개 RimWorldLib의 decompiled source에는 iterator가 생성한 `<ProcessApparel>d__5.MoveNext` 본문이 포함되어 있지 않다. 따라서 코드 소스만으로 IL 패턴을 최종 확정할 수 없다. Manager의 초기 패치 구현에서는 실제 로드된 1.7 대상 메서드의 IL을 진단하고, 예상 패턴 불일치 시 vanilla 렌더링을 유지하며 정확한 경고를 남긴다.
- Harmony 3.0은 렌더 노드 분류 패치에 필요한 필수 의존성이다. 로컬 Workshop 경로와 CI의 ModBase/dll/0Harmony.dll 참조를 csproj/Build.bat/workflow/About.xml에서 함께 관리한다.

참고 코드:
- https://github.com/RimWorldLilly/RimWorldLib/blob/main/Assembly-CSharp/RimWorld/Pawn_ApparelTracker.cs
- https://github.com/RimWorldLilly/RimWorldLib/blob/main/Assembly-CSharp/Verse/DynamicPawnRenderNodeSetup_Apparel.cs
- https://github.com/RimWorldLilly/RimWorldLib/blob/main/Assembly-CSharp/Verse/PawnRenderTree.cs
- https://github.com/RimWorldLilly/RimWorldLib/blob/main/Assembly-CSharp/Verse/PawnRenderNode.cs
- https://github.com/RimWorldLilly/RimWorldLib/blob/main/Assembly-CSharp/Verse/PawnRenderNode_Apparel.cs
- https://github.com/RimWorldLilly/RimWorldLib/blob/main/Assembly-CSharp/Verse/PawnRenderNodeWorker.cs
- https://github.com/RimWorldLilly/RimWorldLib/blob/main/Assembly-CSharp/Verse/PawnRenderNodeWorker_Apparel_Body.cs
- https://github.com/RimWorldLilly/RimWorldLib/blob/main/Assembly-CSharp/Verse/PawnRenderNodeWorker_Apparel_Head.cs
- https://github.com/RimWorldLilly/RimWorldLib/blob/main/Assembly-CSharp/RimWorld/PawnRenderNodeTagDefOf.cs

## 11-B. 단계 4 구현 상세 설계

- Manager는 `Lilly.ApparelLayerManager` Harmony ID로 Harmony 3.0 패치를 등록한다.
- 대상은 RimWorld 1.7 `DynamicPawnRenderNodeSetup_Apparel.ProcessApparel` iterator의 컴파일된 `MoveNext` 메서드다.
- Framework와 Manager가 같은 vanilla 비교 IL을 동시에 독립적으로 치환하는 충돌을 피하기 위해 Manager Transpiler는 `[HarmonyAfter("Lilly.Framework")]`로 적용한다. Framework가 먼저 실행되어 그 비교가 `EquipmentApparelLayerUtility.IsHeadAttachedLayerForRendering(ApparelLayerDef)` 호출로 바뀐 경우 Manager는 해당 호출 operand만 Manager의 공개 판별 메서드로 교체한다. Framework가 없거나 해당 치환이 실행되지 않은 경우에는 vanilla Overhead/EyeCover 비교 IL의 두 알려진 형태를 Manager predicate 호출로 대체한다.
- 현재 Framework는 중복 Transpiler를 제거했다. Manager가 vanilla 비교 IL을 직접 교체해 커스텀 머리 레이어를 분류한다. 이전 Framework 빌드가 함께 로드된 경우를 위한 호환 경로로 Framework predicate 호출 operand 교체와 `[HarmonyAfter("Lilly.Framework")]`는 유지한다. Manager가 없으면 vanilla Overhead/EyeCover만 원래대로 머리 노드에 연결되며 커스텀 레이어 재지정은 제공되지 않는다.
- 공개 API는 `ApparelLayerRenderUtility.IsHeadAttachedLayer(ApparelLayerDef)`, `IsHeadAttachedLayerDefName(string)`, `MatchesPattern(string, string)`로 제공한다. 바닐라 Overhead/EyeCover는 사용자 패턴 목록이 비어 있어도 항상 true다.
- glob은 DefName 전체 문자열을 대소문자 구분 없이 비교한다. `*`는 0개 이상의 임의 문자, `?`는 정확히 한 문자를 의미한다. 정규식이나 접미사 전용 비교가 아니다.
- 예상 IL 두 패턴 또는 Framework predicate 호출을 찾지 못하면 원본 IL을 수정하지 않고 경고를 남긴다. 바닐라 렌더 동작은 보존하며 커스텀 머리 레이어 분류 확장만 비활성 상태로 남긴다.
- Harmony 3.0을 About.xml 필수 의존성과 loadAfter에 추가한다. 로컬 Build.bat은 Workshop `2009463077/1.7/Assemblies/0Harmony.dll`을 검사하고, GitHub Actions는 ModBase `dll/0Harmony.dll`을 참조하도록 csproj 및 workflow를 함께 갱신한다.
- 단계 4 검증은 CI 빌드와 IL 패치 대상/패턴 검출 진단을 구분한다. 실제 머리 메시 선택과 네 방향 렌더링은 게임 내 테스트가 완료되기 전까지 성공으로 표시하지 않는다.

### 단계 4 구현 내용

- 공개 C# 유틸리티 ApparelLayerRenderUtility를 추가해 Def 인스턴스, DefName 및 glob 패턴 판별을 제공한다.
- Harmony 3.0 부트스트랩과 DynamicPawnRenderNodeSetup_Apparel.ProcessApparel iterator MoveNext Transpiler를 연결한다.
- Framework가 먼저 적용된 경우 Framework의 head-layer predicate 호출 operand를 Manager predicate로 교체하고, Framework가 없는 경우 vanilla Overhead/EyeCover 비교 IL을 직접 교체한다.
- 이번 단계의 렌더링 변경은 머리/몸통 부모 노드 선택에 한정한다. 가림 판정이나 Behind 깊이 이동은 변경하지 않는다.

## 11-C. 단계 5 Behind 렌더링 구현 상세

> CI run #29는 `Apparel` 타입의 `RimWorld` using 누락으로 C# 빌드 단계에서 실패했다. `ApparelRenderCoverageUtility.cs`에 `using RimWorld;`를 추가했고 run #30에서 C# 빌드, DLL 검증, DLL/버전 메타데이터 커밋 및 아티팩트 업로드가 성공했다. 실제 게임 렌더링 테스트는 미완료다.

### Behind 값 해석
- ThingDef에 `ApparelRenderCoverageExtension`이 있으면 `Behind` 필드가 항상 우선한다. 명시적 `false`도 ApparelLayerDef 기본값을 덮어쓴다.
- 확장이 없으면 `apparel.layers`의 마지막 레이어인 `ApparelProperties.LastLayer`를 조회하고 해당 DefName의 `LayerRenderDefaults.Behind`를 적용한다.
- 여러 ApparelLayerDef를 사용하는 의류도 Behind fallback은 `LastLayer` 하나만 사용한다. 가림 영역은 Stage 6에서 별도 합집합 규칙으로 판정한다.
- 전역 Extension 없는 의류 전체 가림 옵션은 영역 가림 동작만 제어하며 Behind fallback에는 영향을 주지 않는다.
- 설정이 없거나 Manager 설정을 읽을 수 없으면 vanilla 렌더 고도를 유지한다.

### 렌더 고도 처리
- 패치는 `PawnRenderNodeWorker.AltitudeFor(PawnRenderNode, PawnDrawParms)`의 Postfix에 연결한다. 원본 메서드가 먼저 실행되므로 Body/Head 전용 워커의 방향별 `LayerFor`, `DrawData`, 하위 `TransformLayer` 결과를 유지한다.
- 대상은 `PawnRenderNode_Apparel`뿐이며 부모 태그가 `ApparelHead` 또는 `ApparelBody`인 노드만 처리한다.
- 기준 노드는 각각 `PawnRenderNodeTagDefOf.Head` 또는 `PawnRenderNodeTagDefOf.Body`에서 찾는다. 해당 중심의 실제 고도보다 `PawnRenderNode.SubInterval`만큼 낮게 제한한다.
- 바닐라 `PawnRenderUtility.Layer_Carried_Behind`도 깊이 기준으로 사용한다. 최종 고도는 기존 결과와 기준 제한값 중 더 낮은 값을 선택한다.
- 기존 parent tag 및 `PawnRenderNode_Apparel.useHeadMesh` 결정은 변경하지 않는다. 메시 선택, 위치 오프셋, RenderAsPack의 BeltOffset/BeltScale, flip/crawling 로직을 대체하지 않는다.
- 기준 노드를 찾지 못하거나 예외가 발생하면 vanilla 고도를 유지하고 경고/오류를 기록한다.

### 구현 및 검증 경계
- 이 단계는 Behind의 런타임 고도 적용만 구현한다. 가림 영역에 따라 다른 Apparel 노드를 생략하는 기능은 Stage 6 범위다.
- C# 컴파일 성공은 실제 게임의 깊이와 그리기 순서가 의도대로 보이는 것을 보증하지 않는다. TEST-06/07, 네 방향, 초상화, 침대/크롤링, headgear visibility 및 다른 렌더 패치 조합을 게임에서 확인해야 한다.

참고 코드:
- https://github.com/RimWorldLilly/RimWorldLib/blob/main/Assembly-CSharp/Verse/PawnRenderNodeWorker.cs
- https://github.com/RimWorldLilly/RimWorldLib/blob/main/Assembly-CSharp/Verse/PawnRenderNodeWorker_Apparel_Body.cs
- https://github.com/RimWorldLilly/RimWorldLib/blob/main/Assembly-CSharp/Verse/PawnRenderNodeWorker_Apparel_Head.cs
- https://github.com/RimWorldLilly/RimWorldLib/blob/main/Assembly-CSharp/Verse/PawnRenderNode_Apparel.cs
- https://github.com/RimWorldLilly/RimWorldLib/blob/main/Assembly-CSharp/Verse/PawnRenderTree.cs
- https://github.com/RimWorldLilly/RimWorldLib/blob/main/Assembly-CSharp/Verse/PawnRenderUtility.cs

## 11-D. 단계 6 의미 영역 기반 의류 가림 구현 상세

### 가림 영역 해석
- ThingDef에 `ApparelRenderCoverageExtension`이 있고 `areas` 요소가 명시되면 그 목록을 사용한다. 요소 생략(null)은 모든 `apparel.layers` Def 기본 영역의 합집합을 상속하고, 명시적 빈 목록은 가림 영역 없음이다. 전역 전체 영역 옵션은 ThingDef 확장 자체가 없을 때만 적용한다.
- Extension이 없고 전역 전체 영역 옵션이 켜져 있으면 의류 노드가 속한 렌더 중심의 모든 의미 영역을 사용한다.
- Extension이 없고 전역 옵션이 꺼져 있으면 ThingDef의 모든 `apparel.layers`에 설정된 영역을 합집합으로 사용한다. 일부 레이어가 미설정이어도 나머지 레이어의 영역은 유지한다.
- 영역을 머리/몸통 렌더 중심에 맞게 필터링한다. Eyes/Ears/HeadTop은 Head에만, TorsoUpper/TorsoLower/ChestAccessory/WaistAccessory/BackAccessory는 Body에만 유효하다. 서로 다른 중심 간 비교는 하지 않는다.
- Behind는 Stage 5 규칙을 유지한다. Extension이 있으면 그 값이 우선하며, 없으면 LastLayer의 Behind 기본값을 사용한다. 전역 전체 영역 옵션은 Behind에 영향을 주지 않는다.

### 우선순위 및 완전 포함
- 각 의류의 우선순위는 `apparel.def.apparel.LastLayer.drawOrder`를 사용한다. 숫자가 더 큰 drawOrder를 앞쪽 의류로 취급한다.
- 가림 주체는 Behind=false이고 유효한 가림 영역이 있는 의류다.
- 가림 주체와 대상은 같은 Pawn의 같은 Head 또는 Body 렌더 중심이어야 한다.
- 가림 주체 drawOrder가 대상보다 커야 한다. 동순위는 서로 숨기지 않는다.
- 가림 주체의 영역 집합이 대상의 영역 집합을 모두 포함하면 대상의 그래픽 요청을 생략한다. 정확한 집합 일치도 완전 포함으로 처리한다.
- 일부 영역만 겹치면 하위 의류 전체를 숨기지 않는다. 영역 집합이 비어 있거나 잘못된 중심의 영역만 있으면 가림 대상/주체 모두 되지 않는다.
- Behind 의류는 다른 의류를 숨기지 않는다. 다만 더 높은 일반 의류에 의해 자신의 모든 영역이 포함되는 경우에는 숨겨질 수 있다.

### 렌더 요청 처리 및 캐시
- `PawnRenderTree.ParallelPreDraw` Prefix에서 이전 프레임의 비필터 `drawRequests` snapshot을 복원한다. vanilla 메서드는 복원된 모든 요청의 행렬과 material 상태를 다시 계산한다. Postfix에서 현재 요청을 다시 평가하고 필터링한다. `CanDrawNow`는 false로 바꾸지 않는다.
- 가려진 `PawnRenderNode_Apparel` 자신의 `PawnGraphicDrawRequest`만 제거하고, 자식 노드 요청 및 비의류 렌더 요청은 유지한다.
- 렌더 트리별 `ConditionalWeakTable` 캐시는 비필터 전체 요청의 node-reference 순서, Apparel node 순서, 각 Apparel의 현재 LastLayer.drawOrder, render-rule revision 및 필터 결과를 기억한다. 동일 입력이면 비싼 영역 집합 계산을 생략하지만, 숨겨진 Apparel의 drawOrder도 비교 대상에서 누락되지 않는다.
- 다른 Harmony 패치가 필터 적용 후 request 목록을 변경했다면 저장된 비필터 요청을 복원하고 그 프레임은 가림을 생략하는 fail-open 정책을 사용한다. 필터 오류 때도 원본 요청을 복원하고 해당 트리 캐시를 무효화한다.
- Mod Options의 전역 영역 옵션, 레이어 기본값, 머리 패턴 및 drawOrder가 바뀌면 snapshot/revision을 갱신하고 Pawn graphics cache를 무효화한다.
- 설정은 immutable snapshot으로 렌더 경로에 제공한다. 렌더 호출 중 ModSettings 컬렉션을 직접 순회하거나 수정하지 않는다.

### 검증 경계
- 이 단계는 영역 집합의 완전 포함 관계만 사용한다. 투명 픽셀, 텍스처 마스크, 방향별 실루엣 분석은 하지 않는다.
- 비필터 요청 목록을 매 프레임 복원한 뒤 vanilla가 행렬을 재계산한다. 빠른 경로는 비필터 전체 node-reference 순서, 모든 Apparel node reference와 LastLayer.drawOrder, render-rule revision을 비교한다. 이전 프레임에 숨겨졌던 Apparel도 비교 대상이다. 변경이 있으면 영역 집합과 가림 집합을 다시 계산한다.
- RimWorld 1.7 `PawnRenderTree.ParallelPreDraw` 소스를 다시 대조했다. 이 메서드는 `oldParms.ShouldRecache`가 false여도 `drawRequests` 전체에 대해 `TryGetMatrix` 및 material 갱신 루프를 실행한다. 따라서 Prefix에서 복원한 원본 요청의 행렬은 현재 프레임 값으로 다시 기록된다.
- 다른 Harmony 패치가 필터된 request list를 바꾼 경우 원본 비필터 snapshot을 복원하고 현재 프레임은 가림을 생략한다. 이 충돌 보호 경로도 실제 모드 조합 테스트가 필요하다.
- GitHub Actions run #32(기능 구현), #33(요청 캐시 최적화), #34(LastLayer.drawOrder 변경 감지)가 모두 C# Release 빌드, DLL 확인, 버전 메타데이터 커밋 및 아티팩트 업로드에 성공했다. 최종 자동 빌드 버전은 1.3.55다.
- CI 컴파일은 Harmony 런타임 필터 적용, 자식 요청 보존 또는 네 방향의 실제 표시를 보증하지 않으므로 게임 내 검증이 별도로 필요하다.

참고 코드:
- https://github.com/RimWorldLilly/RimWorldLib/blob/main/Assembly-CSharp/Verse/PawnRenderTree.cs
- https://github.com/RimWorldLilly/RimWorldLib/blob/main/Assembly-CSharp/Verse/PawnRenderNode.cs
- https://github.com/RimWorldLilly/RimWorldLib/blob/main/Assembly-CSharp/Verse/PawnGraphicDrawRequest.cs
- https://github.com/RimWorldLilly/RimWorldLib/blob/main/Assembly-CSharp/RimWorld/Pawn_ApparelTracker.cs
- https://github.com/RimWorldLilly/RimWorldLib/blob/main/Assembly-CSharp/RimWorld/ApparelProperties.cs

## 12. 기술 조사 및 위험

- `Pawn_ApparelTracker.SortWornApparelIntoDrawOrder`는 LastLayer.drawOrder 오름차순으로 목록을 정렬한다. 이 사실만으로 최종 렌더링의 앞/뒤 방향을 판단하지 말고 DynamicPawnRenderNodeSetup_Apparel의 생성 순서와 layerOffsets까지 확인한다.
- 커스텀 머리 레이어 분류는 RimWorld 1.7 `DynamicPawnRenderNodeSetup_Apparel.ProcessApparel`의 컴파일된 IEnumerator MoveNext를 패치하는 방식이 기존 검토안이다. 실제 CI 빌드 대상 Assembly-CSharp에서 IL 패턴을 검사하고 실패 시 안전하게 vanilla 처리를 유지해야 한다.
- Behind는 head/body 각각의 부모 노드와 transform을 유지해야 한다. 임의로 전역 고정 altitude를 부여하지 않는다.
- 가림 판정은 의미 영역 집합 비교다. Stage 6은 더 큰 LastLayer.drawOrder의 비-Behind 의류가 같은 중심의 하위 의류 영역을 전부 포함할 때만 그래픽 요청을 제거한다. 부분 가림, 투명 텍스처, 방향별 실루엣을 자동 인식하지 않는다.
- 여러 ApparelLayerDef를 가진 의류의 areas 합집합 및 Behind 기본값 충돌 규칙은 1단계 렌더링 조사에서 확정한다.
- 패치 대상 메서드가 예상한 형식과 다르거나 렌더 노드를 확인할 수 없으면 해당 의류를 숨기지 않고 vanilla 렌더링을 유지한다.
- 설정 UI 오류가 Mod Options 전체 진입을 막지 않도록 작업별 예외를 격리한다.
- 새 Harmony 의존성을 추가할 경우 로컬 Build.bat, csproj, GitHub Actions의 참조 경로를 동시에 갱신한다.

조사 참고:
- https://github.com/RimWorldLilly/RimWorldLib/blob/main/Assembly-CSharp/RimWorld/Pawn_ApparelTracker.cs
- https://github.com/RimWorldLilly/RimWorldLib/blob/main/Assembly-CSharp/Verse/DynamicPawnRenderNodeSetup_Apparel.cs
- https://github.com/RimWorldLilly/RimWorldLib/blob/main/Assembly-CSharp/Verse/PawnRenderTree.cs
- https://github.com/RimWorldLilly/RimWorldLib/blob/main/Assembly-CSharp/Verse/PawnRenderNodeWorker.cs
- https://github.com/RimWorldLilly/RimWorldLib/blob/main/Assembly-CSharp/Verse/PawnRenderNodeWorker_Apparel_Body.cs
- https://github.com/RimWorldLilly/RimWorldLib/blob/main/Assembly-CSharp/Verse/PawnRenderNodeWorker_Apparel_Head.cs
- https://github.com/RimWorldLilly/RimWorldLib/blob/main/Assembly-CSharp/Verse/PawnRenderNode_Apparel.cs

## 13. 검증 계획

| 테스트 | 내용 | 상태 |
|---|---|---|
| TEST-01 | 기존 drawOrder 편집, 즉시 적용, 취소 및 drawOrder override 초기화 | 기존 기능 |
| TEST-02 | Extension이 있는 ThingDef의 다중 areas 및 Behind | 코드 구현, CI/게임 검증 대기 |
| TEST-03 | Extension 없는 의류의 모든 ApparelLayerDef 기본값 합집합 | 코드 구현, CI/게임 검증 대기 |
| TEST-04 | Extension 없는 의류 전체 영역 옵션 on/off 및 우선순위 | 코드 구현, CI/게임 검증 대기 |
| TEST-05 | 머리 패턴 기본값, 사용자 패턴, 별표/물음표, 대소문자 | glob 알고리즘 13개 순수 테스트 run #43 성공, Manager 패턴 설정 및 실제 머리 노드 연결은 게임 검증 대기 |
| TEST-06 | 등 악세서리가 몸통과 몸통 의류 뒤에 표시 | 코드 및 CI 완료, 실제 게임 확인 대기 |
| TEST-07 | 머리 악세서리가 머리 뒤에 표시 | 코드 및 CI 완료, 실제 게임 확인 대기 |
| TEST-08 | 완전 포함, 동일 영역, 부분 중첩, 동순위 가림 판정 | 영역 완전 포함 순수 테스트 run #43 성공, 실제 의류 조합은 게임 검증 대기 |
| TEST-09 | 같은 좌표 영역 내에서만 전체 가림 적용 및 Behind 주체 제외 | Head/Body 의미 영역 분류 순수 테스트 run #43 성공, 실제 가림 및 Behind 상호작용은 게임 검증 대기 |
| TEST-10 | 의류 착용 상태, 스탯, 방어력, 보온성 및 저장 데이터 불변 | 대기 |
| TEST-11 | 구버전 설정 로드 및 미설치 모드 Def 설정 보존 | 대기 |
| TEST-12 | Lilly Framework, Lilly-Clothes 및 다른 렌더 패치 모드 조합 | 대기 |
| TEST-13 | GitHub Actions Release 빌드 및 DLL 반영 | run #39~#43 성공. #37/#38의 non-fast-forward 커밋 충돌을 재현·기록하고 최신 main 동기화/오래된 소스 거부 로직 추가 후 후속 실행 성공 |
| TEST-14 | 실제 RimWorld 1.7 게임 로드 및 장착 렌더링 | 실제 게임 환경 필요, 대기 |
| TEST-15 | 이전 프레임에 숨겨진 Apparel의 LastLayer.drawOrder를 외부에서 변경하고 SetAllGraphicsDirty 없이 재표시 | 코드 보완, run #39 Release 빌드·DLL 반영 성공, 실제 게임 확인 대기 |
| TEST-16 | 다른 Harmony 패치가 drawRequests를 필터 후 변경하는 충돌 상황에서 원본 요청 복원 및 해당 프레임 fail-open | 코드 보완, run #39 Release 빌드·DLL 반영 성공, 실제 모드 조합 확인 대기 |
| TEST-17 | glob matcher, 완전 포함 집합 연산, Head/Body 영역 분류 순수 로직 테스트 | run #43 성공: 운영 소스 직접 링크, 외부 패키지/게임 DLL 없이 25개 검증 통과 |

빌드 성공, 모드 로드 성공, 실제 렌더링 동작 확인은 각각 별도로 보고한다.


### 단계 7 완료 기록 (2027-01-01)

- Framework: 중복 Harmony transpiler 제거, UI 토글 제거, 레거시 설정 키 보존, `EquipmentApparelLayerManager.IsValidDefName` 공개, 레거시 분류 유틸리티를 Manager API로 위임. Framework CI runs #308, #309, #310 성공.
- Clothes: 몸체 숨김/악세사리/텍스처 경로/카테고리 분류를 Manager API로 통일, 커스텀 레이어 등록을 Framework 공통 API에 위임, 기존 drawOrder override 보존과 함께 Framework 공통 Extension으로 이관. Manager 의존성 및 로컬/CI 참조 경로 추가. Clothes CI run #272 성공.
- 변경 범위는 C# 코드, About 의존성 메타데이터, 빌드 설정과 문서다. `Lilly-Clothes`의 Def/XML 파일은 수정하지 않았다.
- 남은 검증: 실제 RimWorld 1.7에서 Manager 포함 조합의 머리/몸통 장착 렌더링, 사용자 패턴 변경, Clothes 기본 몸체 숨김, 프리셋 drawOrder, Framework 단독 설치 및 Manager 제거 시 vanilla 동작을 확인한다.


### 2027-01-01 렌더 요청 캐시 복원 보완

- [x] 이전 구현은 가려진 Apparel 요청을 drawRequests에서 제거한 채 다음 ParallelPreDraw 호출에 넘겼다. 숨겨진 항목의 LastLayer.drawOrder가 외부 모드에서 바뀌면 해당 요청이 캐시에 없어져 재표시하지 못할 수 있는 문제를 코드 검토로 확인했다.
- [x] Prefix에서 이전 프레임의 전체 비필터 drawRequests snapshot을 복원한다. vanilla의 ParallelPreDraw는 recache 여부와 무관하게 각 요청의 matrix 계산 루프를 실행하므로 현재 프레임의 행렬을 다시 채운다.
- [x] Postfix는 전체 unfiltered request node 순서, 모든 Apparel node 및 현재 drawOrder, render-rule revision이 동일할 때만 이전 SuppressedApparel 집합을 재사용한다.
- [x] 다른 Harmony 패치가 filtered request list를 바꾼 경우 unfiltered snapshot을 복원하고 현재 프레임 가림을 생략하는 fail-open 경로를 추가했다.
- [x] CI Release 빌드 및 DLL 반영 확인: 코드 변경 run #39, 빌드 동기화 워크플로 run #40/#41 성공. 현재 버전 1.3.67.
- [ ] TEST-15/16, 네 방향 렌더링 및 특수 상황 실제 게임 검증.


### CI 경쟁 상태 보완 기록 (2027-01-01)

- run #37/#38은 C# Release 컴파일과 DLL 파일 검증은 통과했지만, 빌드 도중 새 소스/문서 커밋이 main에 들어오면서 DLL/버전 자동 커밋의 push가 non-fast-forward로 거절됐다.
- GitHub Actions에 빌드 전 main 동기화와 DLL 커밋 직전 원격 변경 검사를 추가했다. 원격에 새 C# 소스가 들어오면 오래된 DLL을 커밋하지 않고, 소스가 바뀌지 않았다면 최신 main으로 fast-forward 또는 rebase한 뒤 버전 커밋을 수행한다.
- 수정 워크플로 run #40과 #41 성공. run #39부터 최신 렌더 요청 캐시 복원 코드의 Release 빌드, DLL 확인 및 DLL/버전 metadata push가 성공했다.


### 순수 로직 회귀 테스트 추가

- [x] 운영 코드에서 사용하는 glob matcher를 의존성 없는 `ApparelLayerPatternMatcher`로 분리하고 공개 호환 API는 해당 구현에 위임한다.
- [x] semantic area enum과 영역 집합/중심 판정 로직을 Unity/Verse 의존성 없는 소스 파일로 분리한다.
- [x] Tests 콘솔 프로젝트를 추가하고 패키지 복원이나 게임 DLL 없이 production source를 직접 링크한다.
- [x] GitHub Actions에서 game-referenced Release build 전에 순수 로직 회귀 테스트를 실행하도록 연결한다.
- [x] GitHub Actions run #43에서 TEST-17 성공: glob 13개, area containment 6개, render-center classification 6개.


### TEST-17 CI 결과 (2027-01-01)

- GitHub Actions run #43: 순수 C# 회귀 테스트 성공, RimWorld 1.7 Release 빌드 성공, DLL 검증 및 자동 커밋/아티팩트 업로드 성공.
- 검증 항목: glob matching 13개, semantic area containment 6개, Head/Body render-center 분류 6개. 총 25개 assertion.
- 이 테스트는 운영 C# 소스 파일을 테스트 프로젝트에 직접 링크한다. Harmony IL, `PawnRenderTree` 런타임 패치 및 실제 네 방향 렌더링은 여전히 게임 검증 범위다.


## Stage 8 — 방향별 렌더링 설정 (2027-01-01)

### 목적
실제 착용 순서와 Pawn의 화면 방향별 렌더링 순서를 분리한다. 몸통/머리 기준 Behind는 의류 간 상대 순서와 별도 속성으로 유지한다.

### 구현 내용
- [x] ApparelLayerRenderDefaultsExtension: 레이어 공통/방향별 Behind, 공통/방향별 Render Order, 방향별 Visibility 기본값.
- [x] ApparelRenderCoverageExtension: 개별 ThingDef 공통/방향별 Behind, 방향별 Render Order 및 Visibility 오버라이드.
- [x] Manager 레이어 기본값 UI: 공통 Behind와 North/East/South/West 개별 오버라이드. 각 방향은 공통값 사용/몸통·머리 뒤/일반 순서의 3상태로 편집.
- [x] 구버전 Behind XML 및 ModSettings 데이터 호환 유지.
- [x] 방향별 최종 렌더 깊이를 이용해 의류 가림 우선순위를 계산하고 캐시 snapshot도 방향별 depth 기준으로 변경.
- [x] 표시 여부를 PawnRenderNode.AppendRequests에서 처리하여 커스텀 apparel worker와 자식 노드 억제 지원.
- [x] 커스텀 Render Order에서도 PawnRenderSubWorker.TransformLayer 처리 유지.
- [x] 타 모더용 한국어/영어 XML 예제, 우선순위, 공개 API, 기능 한계 문서화.
- [x] 방향별 우선순위 순수 로직 테스트 및 RimWorld 1.7 Release CI 빌드.
- [ ] 실제 게임에서 North/East/South/West의 등 악세서리/망토/외투/가슴 악세서리 조합 확인.
- [ ] Portrait, bed visibility, crawling, render flags, custom child node, 다른 Harmony 렌더 패치 조합 확인.

### 설정 우선순위
- Render Order: ThingDef 방향별 → ThingDef 공통 → LastLayer ApparelLayerDef 방향별 → 레이어 공통 → 바닐라.
- ThingDef에 Behind Extension이 있으면 명시된 방향별 값이 해당 방향의 공통 Behind를 덮어쓴다. 기본적으로 나머지 방향은 ThingDef 공통값을 사용한다.
- **inheritLayerBehindDefaultsForMissingRotations=true**이면 ThingDef 방향별 목록이 비어 있어도 지정되지 않은 방향은 LastLayer의 레이어 방향별/공통 Behind를 상속한다. 상속할 레이어 값이 없으면 ThingDef 공통값으로 돌아간다.
- ThingDef Extension이 없으면 LastLayer의 Manager 방향 설정 및 모드 방향 기본값을 공통 Behind보다 우선한다. 사용자 설정 방향 엔트리는 같은 방향의 모드 기본값을 덮어쓴다.
- Visibility: ThingDef 방향별 엔트리 → LastLayer의 레이어 방향별 기본값 → 미설정 시 표시.

### 검증 경계
- CI Run #57, #60, #61: 순수 로직 회귀 테스트 성공, RimWorld 1.7 Release 빌드 성공, DLL 검증/자동 커밋/아티팩트 업로드 성공. 방향별 로직까지 포함한 최신 테스트는 총 43개 assertion.
- 순수 테스트는 우선순위 및 숫자 범위를 검사한다. Harmony 패치의 실제 동작과 네 방향 렌더링은 게임 내 검증이 필요하다.
- **renderOrder**는 절대 Pawn render layer 값 0..100으로 처리한다. 커스텀 순서 그룹에 참여시키려는 모든 의류의 숫자 기준을 같은 체계로 맞춘다. 지정하지 않은 의류는 바닐라의 layer/DrawData 계산을 유지한다.


## Rendering defaults UI descriptions (2027-01-01)
- [x] Global checkbox explains both enabled and disabled behavior, ThingDef extension exception, and exact suppression condition.
- [x] Each semantic area checkbox has a meaningful tooltip; the text clarifies these values describe what a layer's apparel can cover, not whether that apparel is hidden.
- [x] Common and directional Behind controls explain the on/off effect and three-state directional cycle.
- [x] Corrected occlusion explanations to refer to final render depth instead of stale drawOrder wording.


## 2027-01-01 Def 기반 가림 영역 기본값 개선

- [x] ThingDef `ApparelRenderCoverageExtension.areas`에서 XML 요소 생략(null)과 명시적 빈 목록을 구분한다.
- [x] ThingDef 확장이 존재하지만 `areas`를 생략하면 모든 `apparel.layers`의 가림 영역 기본값을 합집합으로 상속한다.
- [x] 전역 전체 영역 옵션은 ThingDef 확장 자체가 없는 의류에만 적용한다.
- [x] 레이어 기본값 소스를 Settings 사용자 오버라이드 → ApparelLayerDef DefModExtension → 미설정으로 통일한다.
- [x] 바닐라 Middle/Shell/Belt/Overhead/EyeCover의 영역 및 Behind 기본값을 `Patches/ApparelLayerRenderDefaults.xml`로 이동한다.
- [x] ModSettings에는 사용자 오버라이드만 저장하며, C# 설정 seed 및 UI DefName 기본값 표를 제거한다.
- [x] 영역 소스 선택과 레이어 기본값 우선순위에 대한 의존성 없는 회귀 테스트를 추가한다.
- [ ] RimWorld 1.7에서 PatchOperation 적용, XML null/empty 변환, 멀티 레이어 합집합 및 세이브 마이그레이션을 실제 게임에서 검증한다.


## 외부 Def 참조 누락에 대한 정렬 방어 (2027-01-01)

- [x] 외부 모드가 업데이트·삭제되어 저장된 ApparelLayerDef 교차 참조가 null이 될 수 있다고 가정한다.
- [x] 바닐라 `SortWornApparelIntoDrawOrder` 비교자가 마지막 레이어를 역참조하기 전에 위험한 경우에만 Prefix에서 안전 정렬한다.
- [x] 마지막 유효 ApparelLayerDef를 사용하고, 유효한 레이어가 하나도 없으면 Belt 기본 drawOrder를 사용한다.
- [x] null Apparel 항목은 런타임 착용 목록에서 제거하되, 공유 ThingDef의 layers 목록은 변경하지 않는다.
- [x] Behind/가림 영역 조회도 마지막 유효 레이어 참조 규칙을 공유한다.
- [x] null/빈 목록/마지막 null/전체 null 회귀 테스트를 추가한다.
- [ ] 세이브 로드 및 다중 모드 조합을 실제 RimWorld 1.7에서 확인한다.
