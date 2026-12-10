# 도시의 대화

코드: Assets/Scripts/Social/Conversation. 시안과 아이콘: Assets/Resources/Conversation/conversation-reference.png.

공용 기록 탭은 선택·알림·채팅·감정표현을 발생 순서로 최대 30개 표시합니다. 채팅/감정표현 탭은 같은 기록을 종류별로 필터링합니다. 캐릭터 초상화와 실제 이름을 사용하며 시안 속 예시 메시지는 그리지 않습니다.

메시지는 최대 60자, 보내기 버튼과 Enter로 전송하며 한국어 조합 위치를 입력칸에 맞춥니다. UI에서 채팅과 감정표현은 각각 2초 간격입니다. 스크롤을 직접 올리면 새 메시지로 자동 이동하지 않고, 직접 메시지를 보내면 최신 위치로 이동합니다.

플레이 중 대화창을 열면 보드 아래에 대화가 표시됩니다. 우측 사건 설명과 선택 버튼을 계속 사용할 수 있고, 제한 시간도 화면에 남습니다. 대화창 내부 클릭·입력은 뒤의 보드에 전달되지 않습니다. 엔딩에서는 우측에서 대화창을 열 수 있습니다.

대화 데이터는 호스트의 Session 스냅샷으로 공유됩니다. 종료 기록 파일에는 대화 목록을 저장하지 않습니다. 실제 두 PC 동시 플레이 검증은 별도로 필요합니다.

## 공동 활동

두 명 이상 참여하면 함께한 사람과 실제로 적용된 능력치 변화가 각자의 기록에 남습니다. 선택 시간 안에 응답하지 않으면 쉬기로 처리합니다. 결과 화면은 참가자와 쉰 사람을 함께 보여주며, 엔딩의 인생 기록에서도 함께한 사람과 결과를 확인할 수 있습니다.

공동 활동 결과 장면의 광장 배경은 Codex 이미지 생성 도구로 제작했으며, 게임에서 그 위에 참여한 캐릭터와 이름을 표시합니다. 에셋은 [club-gathering-plaza.png](../Assets/Resources/Events/club-gathering-plaza.png)입니다.

> Use case: illustration-story. Wide 16:9 background for a small shared-event result scene in IF LIFE, a cozy stylized Korean university-city board game. University club fair at a lantern-lit campus plaza at twilight, warm muted gold paper lanterns on strings, brick buildings and tiny club stalls pushed to the far left and right. Keep the middle and lower middle open, slightly darker, uncluttered neutral stone ground so four game character sprites and Korean name labels can be overlaid clearly. Match an elegant navy-and-gold painterly 3D game illustration with soft lighting; realistic texture within stylization. No people, no letter shapes, no numbers, logos, frames, text or UI. Full bleed.
