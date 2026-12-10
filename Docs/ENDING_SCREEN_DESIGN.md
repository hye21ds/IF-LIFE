# 마지막 엔딩 화면

선택한 사람의 직업 엔딩을 상단에 크게 표시합니다. 아래 참가자 카드를 어디든 누르거나 좌우 방향키를 쓰면 2~4명의 결과를 번갈아 볼 수 있습니다. LAN 참가자는 자신의 결과부터 봅니다.

- 엔딩에 반영된 선택과 대표 기억은 왼쪽에 표시합니다. 일반 엔딩에는 실제로 플레이한 장면이 나타납니다.
- 오른쪽에는 성장도 100 최초 도달 순위와 처음 선택한 인생 목표를 따로 표시합니다. 두 결과와 직업 엔딩은 각각 판정합니다.
- 회고에서 고른 ‘사람’과 ‘기회’에 따라 상단 일러스트가 달라집니다. 종료 화면의 대화창은 오른쪽 아래에서 열리고, 같은 PC에서는 보낼 사람을 정할 수 있습니다. LAN 재도전은 방장이 시작합니다.
- 전체 기록은 행별로 필요한 높이를 계산해 스크롤로 표시합니다. 대표 엔딩 36종은 직업과 실제 선택 기록을 사용해 결정합니다.

## 배경 이미지

내장 ImageGen으로 다음 두 이미지를 만들었습니다. 문구·초상·테두리는 Unity에서 표시합니다.

- [함께한 사람](../Assets/Resources/Endings/ending-city-connections.png)
- [기억에 남은 기회](../Assets/Resources/Endings/ending-city-opportunity.png)

### 생성 프롬프트

**함께한 사람**

> Use case: illustration-story. Wide 16:9 game ending background for IF LIFE, a painterly isometric Korean university-city board game. At late blue hour small groups of old friends gather by a warm illuminated riverside plaza, tiny people seen from a distance, golden street lamps, brick campus architecture, calm reflections, amber windows. On the left reserve deep indigo dusk and clean, very low-detail shadows for live text. Put the memorable plaza mostly center-right and keep gentle depth. Premium cozy stylized 3D illustration with hand-painted textures, navy and muted gold. Full bleed. No lettering, numbers, logos, frame, icons or UI.

**기억에 남은 기회**

> Use case: illustration-story. Wide 16:9 game ending background for IF LIFE, a cozy painterly isometric Korean university-city board game. A riverside road and graceful bridge leading toward a university district and city skyline in a soft gold dawn. Distant buildings, a few warm glowing windows, subtle indigo shadows, atmospheric amber horizon. The distinctive bridge and skyline sit center-right; left side is deep navy, subdued and spacious for live text. Premium stylized 3D game key art with hand-painted texture, matched navy and muted gold. Full bleed. No lettering, numbers, logos, frame, cards or UI.
