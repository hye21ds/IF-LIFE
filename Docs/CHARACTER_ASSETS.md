# 캐릭터 이미지 연결

제공된 IF-LIFE_Characters_59PNG.zip의 59개 PNG를 Assets/Resources/Characters에 원본 구조로 넣었습니다. 편집 없이 원본 PNG를 사용합니다.

avatar 0=F01, 1=M01, 2=F02, 3=M02. Session.stage의 0~5가 파일의 s01~s06입니다. 표시 이름과 선택 외형은 독립적입니다.

보드 전신·그림자·번호·인생 카드 클릭, 메인/로비/하단/인생 카드/엔딩 초상화, 진로 배지(3단계부터), 감정표현 6종, 공동 활동 참가자 표시, 단계 변화 시 8프레임 성장 효과를 연결했습니다. 걷기 이미지가 없는 정지 이미지 세트이므로 이동은 기존 위치 보간을 사용합니다.

성장은 단계 변경 때 한 번 표시하며 경험치나 추가 능력치를 지급하지 않습니다. 첫 접속/대기 로비는 성장 연출 없이 현재 모습으로 표시합니다. 모든 PC는 공유된 avatar와 stage를 이용해 동일한 파일을 읽습니다. 두 실제 PC에서의 동시 검수는 별도 확인이 필요합니다.

코드: Assets/Scripts/Characters/Presentation/CharacterArtwork.cs, IFLifeCharacterPresentation.cs. 가져오기/검사: Assets/Editor/CharacterSetup.cs. Unity의 IF LIFE/캐릭터 이미지 검사 메뉴로 모든 리소스를 확인할 수 있습니다.
