# Lilly Apparel Layer Manager — AI 작업 가이드

[공통 개발 지침](https://github.com/RimWorldLilly/RimWorldModBase/blob/master/README.MD)

## 프로젝트 정보

- 모드 이름: Lilly Apparel Layer Manager
- PackageId: Lilly.ApparelLayerManager
- 저장소: https://github.com/RimWorldLilly/Lilly-Apparel-Layer-Manager
- 기본 브랜치: main
- 지원 게임 버전: RimWorld 1.7 전용
- 빌드: .NET SDK 10
- 라이선스: GPL-3.0-only
- 필수 의존성: Harmony 3.0 (PackageId: brrainz.harmony). csproj의 HarmonyPath, Build.bat의 Workshop 2009463077/1.7/Assemblies/0Harmony.dll 검사, GitHub Actions의 ModBase/dll/0Harmony.dll 참조 및 About.xml 의존성을 함께 유지한다.

## 확정 기능 및 설계

- 로드된 ApparelLayerDef를 소유 모드별로 묶어 탐색한다.
- 전체 모드 또는 특정 모드를 선택하면 해당 레이어 목록을 표시한다.
- 각 레이어의 원본 drawOrder와 편집값을 표시한다.
- 레이어 목록 오른쪽에는 선택 ApparelLayerDef의 가림 영역, 공통 Behind 및 방향별 Behind를 편집하는 렌더링 기본값 열을 둔다.
- 가장 오른쪽 가변 영역은 선택 레이어를 apparel.layers에 포함하는 모든 의류 ThingDef의 아이콘을 바둑판식으로 표시한다.
- 모드/레이어/렌더링 기본값 열은 화면 너비에 맞춰 배분하며, 편집 창은 화면에 맞춰 크게 열린다.
- 목록 항목은 버튼 모양으로 렌더링하지 않는다. 모드/레이어는 일반 선택 행, 의류는 체크박스 없는 아이콘 그리드로 표시한다.
- 즉시 적용 버튼을 누르면 drawOrder와 렌더링 기본값 draft를 한 번에 저장하고 런타임 Def/렌더 규칙에 반영한다.
- 변경 취소는 아직 적용하지 않은 drawOrder 및 렌더링 기본값 draft를 모두 마지막 적용 상태로 되돌린다.
- 순서 초기화는 drawOrder override만 제거하고 최초 캡처 값을 복원하며, 렌더링 기본값은 유지한다.
- 저장된 override는 게임 시작 시 Def 로드가 끝난 뒤 자동 적용한다.
- 로드되지 않은 모드의 레이어 설정 항목은 보존한다. 해당 모드가 다시 로드되면 적용한다.

## 실제 파일 구조

| 경로 | 역할 |
|---|---|
| Source/Mod.cs | ModSettings 연결, 옵션 화면 진입, 시작 시 저장 설정 적용 예약 |
| Source/Settings/ApparelLayerManagerSettings.cs | Scribe 저장 모델 및 중복 항목 정리 |
| Source/Runtime/ApparelLayerOrderController.cs | 원본 drawOrder 캡처, 설정 적용, 폰 및 의류 진열대 갱신 |
| Source/Runtime/ApparelLayerRenderUtility.cs | 공개 커스텀 head-attached 레이어 glob 판별 API |
| Source/Runtime/ApparelRenderCoverageUtility.cs | immutable settings snapshot을 통해 ThingDef/레이어 기본값/전역 전체 영역 및 Behind 값 판정 |
| Source/Runtime/ApparelLayerDefaultSourceResolver.cs | 사용자 레이어 오버라이드와 ApparelLayerDef 확장 기본값의 우선순위 판정 |
| Source/Runtime/ApparelRenderCoverageSourceResolver.cs | ThingDef 영역 명시/생략/전역 fallback 소스 선택 |
| Patches/ApparelLayerRenderDefaults.xml | 바닐라 Core ApparelLayerDef의 초기 영역 및 Behind 기본값 선언 |
| Source/Patches/PawnRenderTreeApparelOcclusionPatch.cs | ParallelPreDraw 전 원본 drawRequests 복원, 전체 요청/LastLayer.drawOrder snapshot 비교 및 완전히 가려진 Apparel 자신의 요청만 제거 |
| Source/Patches/PawnRenderNodeWorkerAltitudeForBehindPatch.cs | Apparel 노드의 최종 AltitudeFor 결과를 해당 Head/Body 중심 뒤로 제한 |
| Source/Patches/DynamicPawnRenderNodeSetupApparelPatch.cs | ProcessApparel iterator MoveNext의 Harmony 머리 레이어 분류 패치 |
| Source/UI/SettingsCheckboxRow.cs | 체크박스 왼쪽 및 라벨 오른쪽의 공통 설정 행 |
| Source/UI/HeadAttachedLayerPatternsWindow.cs | 커스텀 머리 레이어 glob 패턴 편집 및 저장 |
| Source/UI/ApparelLayerManagerWindow.cs | 4열 통합 편집기, 검색, 모드/레이어 선택, 렌더링 기본값 draft 및 의류 아이콘 그리드 |
| Languages/Korean/Keyed/ApparelLayerManager.xml | 한국어 UI 번역 |
| Languages/English/Keyed/ApparelLayerManager.xml | 영어 UI 번역 |
| About/About.xml | 모드 메타데이터와 버전 |
| Build.bat | 로컬 Release 빌드 |
| .github/workflows/build.yml | Windows/.NET SDK 10 CI 빌드와 Assemblies DLL 반영 |

## 런타임 동작 및 주의사항

- ApparelLayerDef.drawOrder의 최초 값은 Def 로드 완료 후 한 번 캡처한다.
- Settings에는 원본과 다른 drawOrder만 override로 저장한다. 원본값으로 되돌린 항목은 override에서 제거한다.
- 저장 데이터는 DefName으로 연결한다. 모드가 비활성화되어 Def가 없더라도 해당 설정을 삭제하지 않는다.
- 즉시 적용 후 Pawn_ApparelTracker의 현재 착용 의류 정렬을 갱신한다. RimWorld 1.7 소스에서 SortWornApparelIntoDrawOrder가 private임을 확인했으므로 메서드 이름으로 Reflection 호출한다.
- Pawn_ApparelTracker 정렬 후 public Notify_ApparelChanged()를 호출해 vanilla 렌더 트리와 폰 그래픽 캐시를 무효화한다. 이 알림은 능력 및 메카니터 의류 변경 통지도 수행한다.
- `[Lilly Apparel Layer Manager][Trace]` 로그는 실제 drawOrder 변경된 레이어 DefName과 변경 수, 정렬/Notify_ApparelChanged 대상 Pawn 수, 의류 진열대 그래픽 갱신 수를 집계한다. 이 값은 Random-Apparel의 렌더 경로 진단 로그와 함께 두 모드의 캐시 갱신 시점과 영향을 대조하는 데 사용한다.
- `PawnRenderTreeApparelOcclusionPatch`는 `ParallelPreDraw` Prefix에서 직전 프레임의 비필터 원본 요청을 복원한다. vanilla 메서드는 복원된 모든 요청의 행렬을 다시 계산한 뒤 실행되므로, 이전에 숨겨졌던 의류의 drawOrder 변경도 Postfix에서 감지할 수 있다.
- 빠른 경로는 전체 draw request node 참조 순서, 전체 Apparel node 참조 순서, 각 Apparel의 현재 LastLayer.drawOrder 및 render-rule revision이 모두 같을 때만 SuppressedApparel 집합을 재사용한다.
- 다른 Harmony 패치가 필터된 요청 목록을 바꾼 흔적이 있으면 저장한 비필터 요청 목록을 복원하고 해당 프레임은 가림을 적용하지 않는다. 자식 요청을 잃은 상태로 영구 캐시하지 않는다.
- 가림 집합 계산에 실패하면 가능한 원본 요청을 복원하고 해당 PawnRenderTree 캐시를 무효화한다. 실패 상태를 다음 프레임까지 끌고 가지 않는다.
- 현재 지도에 배치된 Building_OutfitStand도 RecacheGraphics를 호출해 진열 의류 그래픽 캐시를 재생성한다. 이 메서드 역시 private이므로 Reflection을 사용한다.
- Reflection 대상 메서드가 없으면 한 번만 경고하고 Def의 drawOrder 적용은 유지한다.
- 의류 목록은 ThingDef.IsApparel이 true이고 ThingDef.apparel.layers에 선택한 ApparelLayerDef가 포함된 항목이다. LastLayer만을 기준으로 제한하지 않는다.
- API 조사 근거:
  - https://github.com/RimWorldLilly/RimWorldLib/blob/main/Assembly-CSharp/Verse/ApparelLayerDef.cs
  - https://github.com/RimWorldLilly/RimWorldLib/blob/main/Assembly-CSharp/RimWorld/Pawn_ApparelTracker.cs
  - https://github.com/RimWorldLilly/RimWorldLib/blob/main/Assembly-CSharp/RimWorld/Building_OutfitStand.cs
- Stage 5 Behind 처리: `ApparelRenderCoverageUtility.IsBehind`는 ThingDef Extension이 있으면 해당 Behind 값을 사용하며, 없으면 `ApparelProperties.LastLayer`의 레이어 기본값을 사용한다. 다중 레이어 의류도 Behind fallback은 마지막 레이어 하나다. 전역 전체 가림 옵션은 이 판정에 영향을 주지 않는다.
- `PawnRenderNodeWorkerAltitudeForBehindPatch`는 원본 AltitudeFor 계산 후 ApparelHead/ApparelBody에 대응하는 Head/Body 기준 노드 뒤로 최종 고도를 제한한다. 바닐라 `Layer_Carried_Behind`도 기준으로 사용한다. parent tag, mesh, 방향별 worker, RenderAsPack 오프셋/스케일은 유지한다.
- Stage 6 coverage resolver: ThingDef Extension의 `areas`가 null이면 XML에서 생략된 것이므로 모든 `apparel.layers` Def 기본 영역의 합집합을 사용한다. 비어 있지 않은 목록은 ThingDef 전용 영역이고, 명시적 빈 목록은 무가림이다. ThingDef Extension 자체가 없을 때만 전역 all-areas 옵션을 적용한다. Behind fallback은 계속 LastLayer 기준이다.
- 레이어 기본값 소스 우선순위는 Settings 사용자 오버라이드 → ApparelLayerDef의 `Lilly.ALM.RenderExtension` → 기본값 없음이다. ModSettings에는 사용자 오버라이드만 저장한다.
- 바닐라 Middle/Shell/Belt/Overhead/EyeCover의 초기 영역과 Behind 값은 `Patches/ApparelLayerRenderDefaults.xml`의 Def patch data로 선언한다. C# Settings 기본값 seed 함수나 UI의 DefName switch를 다시 추가하지 않는다.
- Stage 6 occlusion: 같은 렌더 중심에서 비-Behind source의 LastLayer.drawOrder가 target보다 크고 source 영역이 target 영역 전체를 포함할 때 target 그래픽 요청을 제외한다. 빈 영역, 부분 중첩, 동순위는 제외하지 않는다. Behind apparel은 가림 source가 되지 않는다.
- 필터는 `PawnRenderTree.ParallelPreDraw` 후에 `PawnGraphicDrawRequest`에서 Apparel 노드 자신만 제거하고 자식 요청을 보존한다. `CanDrawNow`를 false로 설정하지 않는다. 렌더 규칙은 immutable snapshot으로 제공하며 settings 변경과 drawOrder 갱신 시 graphics cache를 무효화한다. 안정된 요청 목록에서는 할당 없이 노드 참조 순서와 표시 의류의 LastLayer.drawOrder snapshot을 비교하고, 변경 시에만 영역 집합을 다시 계산한다. 이로써 LastLayer 값을 런타임에 직접 바꾸는 외부 모드도 다음 PreDraw에서 변경된 우선순위를 감지할 수 있다.
- 실제 설치 게임과 다른 모드 조합에서의 런타임 동작은 별도 테스트가 필요하다.

## 검증 상태

- 저장소 구조 및 공통 규칙: 확인
- RimWorld 1.7 참조 소스의 필드와 정렬/캐시 갱신 메서드: 확인
- C# 및 UI 구현: 단계 2~6 코드 구현 완료
- GitHub Actions 컴파일: Stage 6 run #32(기능 구현), #33(요청 캐시 최적화), #34(LastLayer.drawOrder snapshot 비교) 모두 성공. 각 run에서 C# Release 빌드, DLL 검증, DLL/버전 메타데이터 커밋 및 아티팩트 업로드 완료.
- 자동 빌드 버전(Stage 6): 1.3.55 (main commit `dc343fda2537405043dc43d6e41ec06002291de1`)
- Harmony Transpiler의 실제 런타임 IL 매칭: 미검증
- 머리 장비의 네 방향 실제 렌더링: 미검증
- 실제 게임 로드 및 UI: 미실행
- 즉시 적용, 세이브 복원, 대량 아이콘 성능: 게임 내 확인 필요

공통 개발 절차, 빌드, UI, 문서, 로깅, 버전 및 CHANGELOG 규칙은 RimWorldModBase README.MD와 해당 SKILL.md를 따른다. 이 파일에 공통 규칙을 복사하지 않는다.


## 렌더링 확장 및 외부 모더 문서 상태

- 공개 XML 타입은 `Source/RenderExtension.cs`의 `Lilly.ALM.RenderExtension` 및 `ApparelRenderArea`다.
- 사용 예제는 루트 `MODDING_GUIDE.ko.md`와 `MODDING_GUIDE.en.md`에 있다. 현재 두 문서는 개발 중 상태를 명시하며 렌더 기능이 완료되기 전에는 배포 의존 API로 간주하지 않는다.
- Mod Options UI, 렌더 노드 연결, 가림 판정 및 Behind 동작은 단계별 계획을 따른다. API 계약을 변경하면 두 모더 가이드와 README를 함께 갱신한다.


### Mod Options UI 상태

- 메인 설정 화면은 레이어 순서 및 관리자 열기, 전역 렌더링 기본 동작, 머리 레이어 판정의 세 구역으로 구성한다.
- 레이어 관리자 창은 모드 / 레이어·drawOrder / 선택 레이어 렌더링 기본값 / 의류 아이콘의 4열 통합 UI다. 별도의 ApparelLayerDef 기본값 편집창은 사용하지 않는다.
- 렌더링 기본값 열은 선택 레이어의 몸통·머리 의미 영역, 공통 Behind, North/East/South/West 방향별 Behind를 편집한다. 레이어별 draft를 유지하며, 상단 적용/변경 취소가 drawOrder와 렌더링 기본값을 함께 처리한다.
- 순서 초기화는 drawOrder override만 제거하고 렌더링 기본값은 보존한다. 규칙 제거는 선택 레이어의 Manager 사용자 override만 제거하고 모드 제공값 또는 내장 기본값으로 되돌린다.
- Extension 없는 의류 전체 영역 처리 옵션은 즉시 저장되고 Stage 6의 영역 resolver에 연결된다.
- 커스텀 머리 레이어 패턴은 `HeadAttachedLayerPatternsWindow`에서 편집한다. 빈 항목과 대소문자 무시 중복은 저장을 거부하며, 기본 패턴 복원을 제공한다.
- Behind 설정은 단계 5에서 최종 AltitudeFor 후처리에 연결되었고 CI run #30에서 통과했다. 단계 6에서는 semantic area occlusion을 ParallelPreDraw 요청 캐시 후처리에 연결했다. 네 방향 표시, custom child node 보존, 머리 렌더링 및 Framework 공존 테스트는 게임에서 미실행이다.


## Harmony 및 머리 렌더 분류

- Harmony ID는 Lilly.ApparelLayerManager이며 Mod 생성 시 PatchAll을 실행한다.
- DynamicPawnRenderNodeSetupApparelPatch는 RimWorld 1.7 DynamicPawnRenderNodeSetup_Apparel.ProcessApparel iterator의 MoveNext를 패치한다.
- HarmonyAfter(Lilly.Framework)로 Framework 패치 뒤에 적용한다. Framework predicate 호출이 있으면 해당 호출을 Manager predicate로 바꾸고, Framework가 없으면 바닐라 Overhead/EyeCover 비교 IL을 직접 교체한다.
- Framework와 Manager가 함께 로드되면 머리 레이어 패턴 설정의 소유자는 Manager다. Framework 단독 사용자는 기존 동작을 유지한다. 중복 Framework 패치 제거는 단계 7에서 수행한다.
- 공개 API: ApparelLayerRenderUtility.IsHeadAttachedLayer(ApparelLayerDef), IsHeadAttachedLayerDefName(string), MatchesPattern(string, string).
- 패턴은 DefName 전체를 대소문자 구분 없이 비교한다. *는 0개 이상, ?는 정확히 한 문자다.
- 대상 메서드 또는 IL 패턴을 찾지 못하면 원본 IL을 보존하고 경고한다. CI 컴파일 성공은 실제 런타임 IL 매칭이나 네 방향 렌더 성공을 보증하지 않는다.


## Pure logic regression tests

- Run with `dotnet run --project Tests/Lilly.ApparelLayerManager.Tests.csproj --configuration Release`.
- The project links the production matcher, area enum, area-set utility, coverage-source resolver, and layer-default resolver source directly; it has no NuGet or RimWorld/Unity DLL dependency.
- Tests cover `*`, `?`, case-insensitive full-string matching, exact and subset containment, partial overlap rejection, empty-set rejection, head/body semantic-area separation, ThingDef coverage-source selection, and layer-default source precedence.
- Passing these tests does not validate Harmony transpilers, PawnRenderTree cache interactions, four-facing draw order, or in-game behavior.


## Directional apparel rendering (2027-01-01)
- 방향별 Behind와 Render Order는 `FacingUsedByLayerFor`에서 같은 유효 방향으로 판정한다. `PawnRenderNodeWorker_FlipWhenCrawling`은 `flipHead`일 때 반대 방향을 사용하고, `PawnRenderNodeWorker_Apparel_Body`는 `oppositeFacingLayerWhenFlipped`가 켜진 경우에만 반대 방향을 사용한다. 이 동작은 RimWorld 1.7 `PawnRenderTree.AdjustParms`의 남향 크롤링 `North + flipHead` 보정에 대응한다.

- ThingDef API: **Lilly.ALM.RenderExtension** supports comma-separated areas, common/directional Behind (`behind`, `northBehind`/`eastBehind`/`southBehind`/`westBehind`), common/directional Render Order (`renderOrder`, `northOrder`/`eastOrder`/`southOrder`/`westOrder`), and common/directional Visibility (`visible`, `northVisible`/`eastVisible`/`southVisible`/`westVisible`). The former `ApparelRenderCoverageExtension`/`ApparelLayerRenderDefaultsExtension` classes and entry-list fields were removed.
- ApparelLayerDef API: **Lilly.ALM.RenderExtension** supports areas, common/directional Behind, common/directional Render Order, and common/directional Visibility defaults.
- Manager Mod Options persists per-facing Behind overrides on the last ApparelLayerDef. The UI cycles each facing among common value, Behind, and normal order.
- Render Order precedence: ThingDef directional → ThingDef common → final ApparelLayerDef directional → layer common → vanilla. The supported absolute render-layer range is 0..100; higher values draw in front.
- ThingDef directional Behind overrides its common Behind for that facing. Unspecified directions keep the ThingDef common value by default. Directions without an explicit ThingDef value then inherit the last ApparelLayerDef's directional/common defaults.
- When ThingDef has no Manager coverage extension, LastLayer Manager user directions take precedence over mod-authored direction defaults. Manager user settings do not attempt to infer unknown third-party DefModExtension schemas.
- Visibility is enforced at **PawnRenderNode.AppendRequests**, not only Worker.CanDrawNow, so custom apparel workers are covered and a hidden apparel's child render nodes are also skipped.
- Custom render order uses the worker's virtual LayerFor implementation (including DrawData direction and flip handling), then invokes registered PawnRenderSubWorker.TransformLayer calls exactly once. Behind is applied afterward as a separate body/head depth cap.
- Occlusion compares final PawnRenderNodeWorker.AltitudeFor depth for the current facing rather than comparing only LastLayer.drawOrder. Cache validation includes facing and resolved apparel depth snapshots.
- The modder guide includes the user's coat/cape/accessory direction table. Four-facing in-game validation is still pending.


## Rendering defaults UI explanations (2027-01-01)

- Global TreatMissingExtensionAsAllAreas UI must explain both states: enabled means apparel without a render extension is treated as covering every area in its own head/body center; disabled means use the union of the per-ApparelLayerDef area defaults for all apparel.layers.
- The global option does not affect apparel that defines a render extension. Occlusion requires the source apparel to be non-Behind, in the same render center, drawn at greater final depth, and to fully contain all target areas; only the target apparel's own draw request is removed.
- Per-layer area checkboxes do not hide the selected apparel. They declare which semantic areas apparel using that layer is treated as covering. ThingDef extension areas override layer defaults for that apparel.
- Every semantic area checkbox has a tooltip that describes what lower-apparel graphic can be suppressed. Avoid enum-name-only tooltips.
- Common Behind tooltip must explain on/off behavior and that Behind apparel is not an occlusion source. Directional Behind row tooltip documents the three-state cycle.
- UI copy must say final render depth rather than drawOrder when describing current occlusion comparisons.


## Unresolved apparel-layer references and safe sorting

- Assume any other mod's Def may be changed, updated, or removed. Saved apparel layer references can therefore resolve to null.
- The Manager intercepts `Pawn_ApparelTracker.SortWornApparelIntoDrawOrder` only when the vanilla LastLayer comparison is unsafe. For valid apparel data it leaves the original vanilla/Harmony pipeline untouched.
- When repair is required, null apparel entries are removed from the runtime worn list; draw order uses the last non-null ApparelLayerDef and falls back to the vanilla Belt layer when none remains.
- Never rewrite a shared third-party `ThingDef.apparel.layers` list just to make sorting safe. Read the resolved references defensively.
- The occlusion and Behind/render-order lookups use the same last-non-null-layer rule. Pure regression tests cover null, empty, and trailing-null lists.
- This defensive path is not proof that unrelated component-construction failures (for example, a null `CompProperties.compClass` created by another mod) originate in the Manager.
