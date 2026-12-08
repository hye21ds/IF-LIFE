# 주사위 굴리기 UI

## 적용 구성

- 화면 코드: `Assets/Scripts/UI/Dice/IFLifeDicePresentation.cs`.
- 배경 PNG: `Assets/Resources/Dice/UI/dice-popup-skin.png`.
- 실제 주사위 로직: `Assets/Scripts/Board/IFLifeDice.cs`, `PhysicalDiceTable.cs`.
- 원본 참고 이미지: 사용자 제공 `codex-clipboard-fb4de47c-6ffb-4973-ac07-c8d6545e1007.png`.

금색 테두리·월계관·제목 리본·야간 캠퍼스·단상은 장식 배경이다. 두 개의 큰 주사위, 상태 문구, 진행 바, 결과 합계는 이미지에 합치지 않고 실제 게임 상태로 표시한다. 바깥 게임 화면은 현재 보드를 어둡게 표시하므로 원본 예시 플레이어 이름이 남지 않는다.

주사위는 기존 독립 물리 월드에서 회전·충돌·정지한다. 충돌 바닥과 벽은 유지하면서 렌더러만 숨기고, 카메라의 배경을 투명하게 바꿨다. 실제 윗면을 읽어 합계를 계산하는 규칙은 유지한다. 화면의 금색 점 궤적과 그림자는 시각 효과다.

진행 바는 굴림 중 94% 아래까지 차오르는 연출이며 남은 시간의 예측값은 아니다. 물리 주사위가 멈춰 결과가 확정됐을 때만 100%로 표시한다. 결과 상태에서는 윗면 두 숫자와 합계가 표시된다.

가져오기 설정: Default / NPOT None / Max Size 2048 / RGBA 알파 유지 / Alpha Is Transparency / Mip Maps 끄기 / Bilinear / 무압축. 실제 PNG 크기는 1672 × 941이다.

## 배경 제작 기록

방식: 내장 이미지 생성 도구의 이미지 편집 기능. CLI/API 방식은 사용하지 않았다. 제공된 시안을 배경 스킨으로 분리했고, 생성된 원본의 알파 채널을 유지해 프로젝트로 복사했다.

최종 저장 위치: `C:/Users/유혜나/UnityProjects/IF-LIFE/Assets/Resources/Dice/UI/dice-popup-skin.png`.

사용한 최종 편집 프롬프트:

> EDIT TARGET: attached IF LIFE dice popup screenshot. Produce one production-ready transparent PNG UI background skin for this exact popup, wide 16:9 canvas. Preserve the central rounded rectangular dark navy popup with fine polished gold border, the raised top gold dice-and-laurel emblem, gold ribbon and its exact Korean label '주사위 굴리기', the dim campus garden and streetlights inside, and the glowing gold circular pedestal. Keep the original overall positions and proportions: panel occupies x20%-80%, y16%-89% of the full canvas, emblem reaches y8%. Make everything OUTSIDE this popup and its raised emblem genuinely transparent, completely removing the underlying game screenshot including all player names and menus. Inside the popup REMOVE the two big floating white dice, remove their swirling golden orbital trails, remove the large status sentence '두 개의 주사위를 굴리는 중…', remove the lower progress bar INCLUDING its track and its fill, and remove the entire bottom explanatory sentence and its tiny dice icon. Those removed areas should be seamlessly painted as the matching dark navy campus background. Keep the thin gold horizontal divider with diamond beneath the now-empty status title area. Keep a generous empty dark central area above the platform, ready for actual moving 3D dice to be composited in Unity. Leave an empty dark footer band for a live progress bar and live text drawn in code. No extra text except the fixed ribbon label, no large dice inside the panel, no baked progress indicator. Match the supplied high quality illustrated gold/navy UI style closely. Do not turn this into a flat wireframe. Preserve alpha around the ornate popup, not within its opaque interior.

## 확인 항목

- 기존 물리 주사위 회전·정지·윗면·합계 회귀 검사.
- 진행 바가 결과 확정 전에 100%가 되지 않는지 검사.
- 실제 실행에서 굴림·결과 화면 캡처 검수.
- 두 실제 PC에서 동시에 플레이하는 검증은 별도다.

## 단상 제거
내장 이미지 편집 도구로 단상과 발광 원을 제거했습니다. 최종 편집 지시: Remove ONLY the large raised circular gold podium/platform and all its concentric luminous rings and central spotlight. Replace it with flat dark navy courtyard floor. Preserve canvas, gold frame, ribbon, Korean title, emblem, trees, lamps, university background, divider, and transparency. No large dice, new text, bars, pedestal, stage or rings.
적용 파일: Assets/Resources/Dice/UI/dice-popup-skin.png. 실제 물리 충돌 바닥과 두 주사위 굴림은 유지됩니다.

결과 문구는 개별 눈의 덧셈식 대신 합계만 ‘4칸으로 이동’처럼 표시합니다. 실제 이동은 기존처럼 단계 끝에서 멈춥니다.
