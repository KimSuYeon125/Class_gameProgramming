# 튜토리얼 연결

실행 씬: `Assets/Scenes/Tutorial.unity`

Play 시 오프닝과 이름 입력 없이 첫 대사부터 시작합니다.

- 방향키: 좌우 이동 및 바닥 범위 안에서 앞뒤 이동. 대화·퍼즐·전환 중에는 이동 잠금.
- Shift + 왼쪽/오른쪽: 전용 8프레임 달리기. 위·아래 또는 대각선 입력은 Shift를 눌러도 걷기.
- 마우스 왼쪽 클릭 또는 Space: 문장 전체 표시, 다시 누르면 다음 대사.
- F: 가까운 책·입구·석비 조사.
- 덧셈: 화면의 숫자 버튼 클릭. 오답은 힌트와 함께 재도전.

진행: 첫 대화 → 책 조사 → 덧셈 → 보랏빛 도서관 → 입구 발견 → 스승 위탁 → 문 진입 → 지하 유적 → 석비 조사 → 오른쪽 끝 → 튜토리얼 완료.

1번 방은 이번 구현에 포함하지 않았습니다. 석비의 미정 인명은 임의 생성하지 않았습니다. 음원은 포함하지 않았습니다.

배경·소품은 Docs의 통일본 및 실제투명 수정본을 복사했습니다. Docs 원본은 변경하지 않았습니다. 현재 주인공은 `Art/Hero/`의 모자를 쓴 대기 자세·초상화·8프레임 걷기를 사용합니다. 원본 시안과 승인된 걷기 프레임을 참조해 내장 image_gen으로 제작한 파생 이미지이며 원본 픽셀과 동일하지 않습니다. 걷기는 이동 거리에 맞춰 재생하며, 프레임의 상체 중심·발바닥·표시 크기를 정렬합니다. 제작 프롬프트는 `Art/Hero/GenerationPrompts.txt`에 있습니다.

현재 배경은 `Art/Extended/`의 확장판 4종을 사용합니다. 기존 이미지의 구도와 그림체를 참고해 양끝 책장이 완결되도록 내장 image_gen으로 확장했으며, 반전 타일은 사용하지 않습니다. 방 폭은 3840(기존 1920 + 좌우 각 960)이며 UI는 고정하고 배경·소품·플레이어만 좌우로 스크롤합니다. 원본 그림을 픽셀 단위로 보존한 확장은 아닙니다.

바닥 이동 범위는 Y -480~-350이며 책상 앞쪽 좁은 통로로 돌아갈 수 있습니다. 도서관의 책상 충돌은 좌우 확장을 가로막지 않습니다. 지하 유적 완료 지점도 확장된 오른쪽 끝으로 이동했습니다. 달리기 시트는 `ApprenticeRun.png`, 앞뒤 걷기는 `ApprenticeDepthWalk.png`입니다.

`Tutorial/Apply Movement and Extended Rooms`는 기존 씬의 이동 관련 리소스와 스크롤 구조를 갱신합니다. 적용 시 책상 우회·이동 경계·앞뒤 애니메이션·Shift 제한·카메라 끝 범위를 검증합니다.

`Tutorial/Build and Open Tutorial` 메뉴는 씬을 다시 생성합니다. 기존 튜토리얼 씬 편집을 덮어쓰므로 수동 수정 후에는 필요할 때만 사용하세요. 처음 프로젝트를 가져올 때 씬이 없으면 한 번 자동 생성합니다. 현재 씬에 저장하지 않은 변경이 있다면 그 씬을 닫지 않습니다.

컴파일 및 씬 저장 확인. 실제 Play 화면과 전체 조작 검증은 사용자 요청에 따라 추후 진행합니다.

## 파생 캐릭터 이미지 제작

도구: 내장 `image_gen` (CLI/API 사용 안 함).

출력: `Art/ApprenticeSheet.png`, `Art/TeacherPortrait.png`.

주인공 최종 프롬프트:

> Use case: background-extraction. Asset: Unity game sprite sheet. Extract the EXACT young apprentice from the provided character concept sheet, do not redesign, same brown hair face blue hooded coat beige trousers brown boots watercolor pencil art. Transparent background, no paper, labels, lettering, border, shadows. Output 1536x1024 sprite sheet in exact regular 3 columns x 2 rows equal cells. Row 1: front standing full body, left-facing profile walk contact left foot forward, left-facing profile walk passing. Row 2: left-facing profile walk opposite contact right foot forward, left-facing profile walk opposite passing, FRONT WAIST-UP portrait (head hair shoulders chest coat visible) for visual novel dialogue. Every full-body pose same size aligned feet at 90% of cell height, entire head and boots within cell, no overlap, transparent space between cells. Faithfully use reference walking poses, naturally alternating legs and arms. Portrait same identity as reference front face. No staff added.

스승 최종 프롬프트:

> Use case: background-extraction. Unity visual novel dialogue asset. Extract only the elderly male teacher from this reference as ONE front-facing waist-up portrait. Preserve EXACT same gentle elderly face, swept short gray hair, blue indigo hooded embroidered wizard coat, cream shirt, warm watercolor pencil illustration, proportions and identity. No redesign. Head to waist visible, both shoulders, hands gently resting in front if visible. Centered generous padding transparent actual alpha background. No staff required, no additional character, no paper, no text, labels, eyes studies, frame, background or shadow. Portrait intended to stand on right side of dialogue screen facing slightly inward to left.

위 프롬프트와 `Art/ApprenticeSheet.png`는 이전 리소스 기록입니다. 현재 씬 생성기는 `HeroSpriteImporter`로 새 리소스를 연결하며, 8프레임 모두 오른쪽을 향하고 왼쪽 이동 때만 전체를 반전합니다. `Tutorial/Apply Updated Apprentice` 메뉴는 기존 씬의 주인공 리소스만 갱신합니다.
