# 엔딩 화면

각 플레이어의 승부용 목표 달성률은 31번 노후 설계의 선택 결과가 반영될 때 확정됩니다. 모두 남은 이야기와 마지막 성장을 마치면 완주 광장에 그 점수와 순위를 발표하고, 각자의 엔딩을 엽니다. 기다리거나 `나의 엔딩 보기`로 바로 들어갑니다. 아래 초상화를 누르거나 좌우 방향키로 서로의 결과를 볼 수 있습니다. LAN 참가자는 자신의 엔딩부터 봅니다.

개인 화면은 직업 결말에 맞는 배경, 은퇴한 캐릭터, 선택이 남긴 결과, 순위와 개인 목표를 표시합니다. 일반 엔딩도 실제 마지막 직업 선택에 맞는 결과를 보여줍니다. `전체 기록`에서 노후 설계 당시의 목표 달성률, 성장도 100을 처음 기록한 라운드, 최종 능력치와 엔딩에 반영된 사건을 볼 수 있습니다. `결과 다시 보기`는 완주 발표를 다시 엽니다. 가장 최근에 함께 참가한 공동 활동이 있으면 바로 아래에 당시 장면을 보여줍니다. 활동 기록과 참가자의 성장 단계를 불러와 당시의 캐릭터를 배치합니다.

## 새 이미지

Codex 내장 ImageGen으로 만든 배경에 Unity가 현재 판의 캐릭터와 이름을 표시합니다. 동아리 환영 모임은 게임에서 쓰는 [기존 모임 광장](../Assets/Resources/Events/club-gathering-plaza.png)을 다시 보여줍니다.

- [커리어 성취의 옥상](../Assets/Resources/Endings/epilogue-rooftop.png)
- [관계가 남은 동네 안뜰](../Assets/Resources/Endings/epilogue-courtyard.png)
- [새 출발의 강변](../Assets/Resources/Endings/epilogue-bridge.png)
- [동네 산책](../Assets/Resources/Events/river-walk-memory.png)
- [작은 문화 모임](../Assets/Resources/Events/culture-courtyard-memory.png)
- [완주 발표 광장](../Assets/Resources/Endings/finish-plaza.png)

## 생성 프롬프트

**완주 발표 광장**

> Use case: stylized-concept. Wide full-bleed 16:9 environment illustration for the short finale of a cozy Korean university-town life board game. An inviting open brick plaza viewed at standing eye level at blue hour, with a small low stone fountain choreographed visually in the midbackground, and buildings and tall lanterns in well-defined soft layers. A familiar brick university clock tower in the distance, subtle warm lanterns and a few tiny soft golden motes in the upper outer edges. A broad quiet low-detail center and shaded lower area where 2–4 live player cards will be displayed over the background. Dark midnight navy architectural shadows, honey lights, dusty twilight plum and copper highlights; painterly premium 3D miniature diorama with beautiful materials and tasteful cinematic restraint. No lettering, numbers, logos, people, objects resembling UI, frames, podium, or graphic overlay.

**커리어 성취의 옥상**

> Use case: stylized-concept. A cinematic wide 16:9 painterly miniature Korean university city at the end of a working life, glow of sunset. A quietly impressive rooftop garden terrace overlooking tidy contemporary office towers and the brick campus clocktower way in the distance, amber window lights, atmospheric plum-blue skyline, elegant high-quality physically rendered scale-model detail. The left 47% is a naturally dark, low-detail navy foreground shadow with space for clear overlay. The right side shows the golden skyline and a wide unobstructed section of level terrace floor near the right-center where a full-body game sprite will be composited. Warm achievement mood, no people or figures, no words, no letters or pictograms, no UI, no frame, no borders. Landscape full bleed.

**관계가 남은 동네 안뜰**

> Use case: illustration-story. Wide 16:9 cinematic illustration for a quiet retirement epilogue of a Korean life-sim board game. A welcoming small neighborhood courtyard and bookstore café at lantern hour, reflected warm light in worn stone, a soft flowering tree, low warm café lights, a glimpse of the brick university clock tower across the neighborhood. Painterly miniature diorama with very high material craft, ink navy, warm brass and dusk plum, tender human warmth suggested by paired empty chairs. Keep the left 45% dark and low detail, and keep an open level area of courtyard pavement centered near x 73% for a later game sprite. No people, no legible text, no letter shapes or signs, no cards, no UI, no frames. Full-bleed landscape.

**새 출발의 강변**

> Use case: illustration-story. Wide 16:9 painterly 3D miniature Korean campus town life-game epilogue about finding a new start. Seen from a quiet embankment at blue dawn: elegant low footbridge into a warm, hopeful peach sunrise after rain, a little university town and riverside trees reflected in water, fresh clear air, gentle hopeful tonal transition rather than oversaturated. Grounded cozy premium storybook art with brass rim lights and ultramarine shade. Left 45% is calm and dark where the hillside shades the path for usable overlaid text; right middle includes a broad and relatively empty paved path for a composited elderly game character. No people, letters, numbers, interface, text, watermark or borders. Full-bleed landscape.

**동네 산책**

> Use case: illustration-story. Ultra-wide feeling 16:9 environment illustration for a memory of two friends walking in a Korean university neighborhood. Ground-level small gently curving riverside walking path late afternoon, low stone rail, spring maple leaves, softly blurred cozy city buildings and water. Render miniature hand-crafted diorama, navy shadows and amber daylight, premium painterly 3D board-game style. Keep the center and lower middle as an open flat stretch of path, uncluttered, ready for 2–4 full-body sprites and short name labels. Background only with no people, no legible signs, no words, no overlaid graphic design, no frame.

**작은 문화 모임**

> Use case: illustration-story. Wide 16:9 background for a remembered small culture gathering in a Korean city life-simulation board game. Intimate neighborhood arts courtyard at early evening, paper lanterns, plum blue shadows, a warmly lit brick bookshop and small unlettered art displays pushed to the very edges, welcoming golden light. Premium painterly miniature diorama with tactile material detail and visual continuity with a warmly illuminated Korean campus neighborhood. Open wide level midground and foreground stone floor needed for 2–4 character sprites to stand together with labels. No people, no writing or lettering, no UI or frame, full bleed.
