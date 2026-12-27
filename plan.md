# Lilly Apparel Layer Manager 개발 계획

## 계획서 관리
- 상태: [~] C# 구현 및 CI 빌드 성공, 실제 게임 검증 진행 필요
- 갱신일: 2026-12-27
- PackageId: Lilly.ApparelLayerManager
- 기본 브랜치: main
- 대상 게임: RimWorld 1.7
- 빌드: .NET SDK 10

## 1. 목표와 범위
모드별로 흩어진 ApparelLayerDef를 한 화면에서 찾아 drawOrder를 수정하고, 해당 레이어를 사용하는 의류를 아이콘으로 확인한다.

포함:
- 모드별 ApparelLayerDef 탐색
- 원본값 및 편집값 표시
- 즉시 적용, 설정 저장, 시작 시 자동 적용
- 선택 레이어를 사용하는 의류의 아이콘 그리드
- 전체 초기화 및 미적용 변경 취소

제외:
- ThingDef 개별 drawOrder override
- ApparelLayerDef 신규 생성/삭제
- 의류 Def의 레이어 할당 수정
- RimWorld 1.6 이하 지원

## 2. 요구사항
| ID | 요구사항 | 완료 조건 | 상태 |
|---|---|---|---|
| REQ-01 | ApparelLayerDef를 소유 모드별로 나눈다. | Core 및 모드별 선택, 전체 모드 표시 | [~] |
| REQ-02 | 레이어 원본값과 편집값을 표시한다. | 중앙 열에서 정수 값 편집 | [~] |
| REQ-03 | 즉시 적용을 제공한다. | Def, 착용 의류 정렬, 진열대 캐시 갱신 | [~] |
| REQ-04 | 레이어 사용 의류를 표시한다. | 오른쪽에 ThingDef 아이콘 그리드 표시 | [~] |
| REQ-05 | 설정을 저장하고 시작 시 적용한다. | Scribe 저장 후 다음 게임 실행 시 적용 | [~] |
| REQ-06 | 전체 초기화와 변경 취소를 제공한다. | override 삭제 및 미적용 입력 취소 | [~] |

## 3. UI 설계
- Options > Mod Settings에서 전용 관리자 창을 연다.
- 편집 창은 화면 너비와 높이에 맞춰 크게 표시한다.
- 왼쪽 모드 목록과 중앙 레이어 목록은 고정 폭이다.
- 오른쪽 의류 아이콘 그리드는 나머지 너비를 사용한다.
- 각 열은 독립 검색과 스크롤을 가진다.
- 목록 행은 일반 선택 행이며 버튼 모양을 사용하지 않는다.
- 의류는 체크박스 없는 아이콘 그리드로 표시한다.

## 4. 기술 설계
- ModSettings의 IExposable 목록에 DefName과 변경 drawOrder를 저장한다.
- 최초 Def 로드 완료 시 원본 drawOrder를 메모리에 캡처한다.
- 기본값과 다른 항목만 override로 저장한다.
- 없는 Def에 대한 저장값은 제거하지 않는다.
- 즉시 적용은 현재 Pawn_ApparelTracker의 정렬을 다시 호출하고, public Notify_ApparelChanged()로 PawnRenderer 렌더 트리 캐시를 무효화한다.
- Pawn_ApparelTracker.SortWornApparelIntoDrawOrder 및 Building_OutfitStand.RecacheGraphics는 RimWorldLib 소스에서 private으로 확인되어 Reflection으로 호출한다. 폰은 정렬 후 public Notify_ApparelChanged()를 통해 그래픽 캐시를 갱신한다.
- 아이콘 대상은 ThingDef.IsApparel이며 apparel.layers에 선택 레이어가 포함된 Def다.
- 조사 근거:
  - https://github.com/RimWorldLilly/RimWorldLib/blob/main/Assembly-CSharp/Verse/ApparelLayerDef.cs
  - https://github.com/RimWorldLilly/RimWorldLib/blob/main/Assembly-CSharp/RimWorld/Pawn_ApparelTracker.cs
  - https://github.com/RimWorldLilly/RimWorldLib/blob/main/Assembly-CSharp/RimWorld/Building_OutfitStand.cs

## 5. 프로젝트 및 빌드
- PackageId / AssemblyName / RootNamespace: Lilly.ApparelLayerManager
- 프로젝트: Source/LillyApparelLayerManager.csproj
- 출력: Assemblies/Lilly.ApparelLayerManager.dll
- 참조: Assembly-CSharp.dll, UnityStubs.dll
- Harmony 의존성 없음
- Build.bat 및 Windows/.NET SDK 10 GitHub Actions 제공

## 6. 검증 계획
| 테스트 | 내용 | 상태 |
|---|---|---|
| TEST-01 | .NET SDK 10 Release 빌드 | [x] GitHub Actions run #3 성공 |
| TEST-02 | RimWorld 1.7에서 모드 로드 | [?] |
| TEST-03 | 모드/레이어 검색과 열 전환 | [?] |
| TEST-04 | 즉시 적용 후 착용 의류 정렬 | [?] |
| TEST-05 | 의류 진열대 그래픽 갱신 | [?] |
| TEST-06 | 게임 재시작 후 설정 복원 | [?] |
| TEST-07 | 누락된 모드 Def 설정 보존 | [?] |
| TEST-08 | 대량 아이콘 그리드 스크롤/검색 성능 | [?] |

## 7. 위험과 현재 상태
- Reflection private 메서드는 RimWorld 1.7 소스에서 확인했으나 실제 게임 런타임 테스트가 필요하다.
- 제3자 모드가 같은 drawOrder를 실행 중 변경하면 적용 시점에 따라 값이 달라질 수 있다.
- 빌드, 게임 로드, 기능 테스트 결과를 서로 구분한다.
- GitHub Actions run #3에서 Release 컴파일, DLL 검증, Assemblies 커밋이 성공했다. 실제 RimWorld 1.7 게임 로드 및 기능 테스트는 아직 실행하지 않았다.
