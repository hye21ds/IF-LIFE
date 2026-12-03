# 선택 결과 화면

- 화면 코드: `Assets/Scripts/UI/Results/IFLifeResultScreen.cs`
- 제공된 화면과 아이콘 원본: `Assets/Resources/Results/result-reference.png`
- 연결 지점: `Assets/Scripts/UI/Events/IFLifeEventPresentation.cs`의 result 분기

플레이어 이름, 선택한 행동, 능력치 변화는 현재 플레이어의 마지막 선택 이력에서 읽습니다. 할인 사용 결과를 포함한 실제 효과 문구를 사용하며, 다섯 능력치 숫자와 막대는 현재 값에서 계산합니다. 원본 이미지 속 예시 이름과 숫자는 가리고 실제 데이터로 그립니다.

확인 버튼은 기존 다음 차례 진행에 연결됩니다. 가방이 가득 찬 보상은 보상 교체 화면을 우선 표시합니다.
