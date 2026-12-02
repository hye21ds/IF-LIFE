# IF LIFE 폴더 안내

`IF-LIFE.code-workspace`를 VS Code로 열면 유니티 임시 폴더와 .meta 파일이 숨겨집니다. 파일은 삭제되지 않습니다.

## 어디를 수정하나요?

| 폴더 | 내용 |
|---|---|
| Assets/Scripts/Cards | 사건·선택지 데이터 형식, 사건 진행, 아이템 사용과 카드 화면 |
| Assets/Scripts/Characters | 캐릭터·플레이어 정보, 외형 표시, 능력치와 참가자 정보 화면 |
| Assets/Scripts/Board | 보드 이동, 단계 전환, 주사위와 말 위치 |
| Assets/Scripts/Core | 게임 시작·업데이트, 공통 세션과 선택 기록 |
| Assets/Scripts/UI | 공통 프레임·버튼·글자, 메인·로비·설정 화면 |
| Assets/Scripts/Social | 공동 활동, 채팅과 감정표현 |
| Assets/Scripts/Endings | 엔딩 판정, 회고 화면, 지난 인생 기록 |
| Assets/Scripts/Network | LAN 접속과 통신 |
| Assets/Scripts/Development | 개발 중 화면 캡처·검수 |
| Assets/Resources/Cards | 사건·엔딩 JSON과 아이템 카드 이미지 |
| Assets/Resources/Board | 도시 보드 이미지 |
| Assets/Scenes | 유니티에서 실행할 IFLife 장면 |
| Assets/Editor | 유니티 편집기용 검사와 빌드 도구 |

## 자주 수정하는 파일

- 카드 문구와 수치: `Assets/Resources/Cards/events.json`
- 카드·가방 화면: `Assets/Scripts/Cards/IFLifeCards.cs`
- 카드와 아이템 규칙: `Assets/Scripts/Cards/LifeGame.Cards.cs`
- 캐릭터 정보: `Assets/Scripts/Characters/PlayerData.cs`
- 캐릭터 외형과 능력치 표시: `Assets/Scripts/Characters/IFLifeCharacters.cs`
- 메인·로비: `Assets/Scripts/UI/IFLifeMenus.cs`
- 보드 이미지: `Assets/Resources/Board/city-board.png`

기존 IFLifeApp과 LifeGame을 기능별 파일로 나누었습니다. `partial`로 표시된 파일들은 같은 클래스의 일부이므로 공통 상태를 함께 사용합니다. 카드 수치·게임 규칙과 저장 형식은 그대로입니다.

유니티에서 파일을 옮길 때는 .meta 파일도 함께 보존해야 장면 연결이 유지됩니다. 앞으로는 유니티의 Project 창에서 이동하는 것을 권장합니다.
