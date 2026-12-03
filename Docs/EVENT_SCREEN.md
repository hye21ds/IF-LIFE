# 사건 화면

`Assets/Scripts/UI/Events/IFLifeEventPresentation.cs`에서 상단 도구, 단계 표시, 사건 선택지, 하단 플레이어 정보를 관리합니다.
`Assets/Resources/Events/event-reference.png`는 제공된 화면의 아이콘 원본입니다. 아이콘은 지정 영역만 잘라 표시하며, 플레이어 이름·카드 내용·능력치·타이머는 실시간 게임 데이터를 사용합니다.

보드 및 이동 표시는 `Assets/Scripts/Board/IFLifeBoard.cs`, 사건 선택 규칙은 `Assets/Scripts/Cards/LifeGame.Cards.cs`에 있습니다. 기존 선택, 아이템, 대화, 보상, 차례 진행 기능을 그대로 연결합니다.
