# IF LIFE 공동 개발 안내

## 팀원 처음 참여하기

1. 저장소 소유자가 GitHub의 `Settings → Collaborators → Add people`에서 팀원의 GitHub 아이디를 초대합니다.
2. 팀원은 초대를 수락합니다. 비공개 저장소이므로 초대된 사람만 접근할 수 있습니다.
3. GitHub Desktop에서 `File → Clone repository`로 이 저장소를 내려받습니다.
4. Unity Hub에서 `추가 → 디스크에서 프로젝트 추가`를 누르고 내려받은 폴더를 선택합니다.
5. Unity **6000.6.8f1**으로 열고 `Assets/Scenes/IFLife.unity`를 실행합니다.

이 문서는 이후 초대를 위한 안내입니다. 현재 저장소에 팀원 접근 권한이 자동으로 부여되는 것은 아닙니다.

## 작업 시작부터 합치기까지

1. 작업하기 전 GitHub Desktop에서 `Fetch origin → Pull origin`으로 최신 상태를 받습니다.
2. 변경할 내용을 Issue로 적고 담당자와 수정할 파일을 정합니다.
3. `feature/기능이름`, `fix/오류이름`, `art/리소스이름` 중 하나로 새 브랜치를 만듭니다.
4. 수정 후 유니티에서 오류가 없는지와 해당 기능이 동작하는지 확인합니다.
5. 변경 이유를 짧게 적어 Commit하고 Publish branch 또는 Push origin을 누릅니다.
6. Pull Request를 만들고 다른 팀원에게 검토를 요청합니다. 확인 후 main에 합칩니다.

`main`은 시연 가능한 버전으로 유지합니다. 브랜치 보호 설정은 강제하지 않으므로 팀에서 위 절차를 지켜주세요.

## 파일별 담당 나누기

| 작업 | 주로 수정할 파일 | 확인할 내용 |
|---|---|---|
| 사건 문구·능력치·엔딩 | `Assets/Resources/Cards/events.json` | 30종 사건, 62개 선택, 무료 기본 선택 |
| 화면·배치·UI | `Assets/Scripts/UI/IFLifeUI.cs` | 여러 화면 크기의 글자 잘림, 카드 선택 위치 |
| 보드·단계·아이템·판정 | `Assets/Scripts/Core/LifeGame.cs` | 12개 개인 사건, 3개 모임, 엔딩 |
| 접속·통신 | `Assets/Scripts/Network/NetworkSessionManager.cs` | 같은 상태 전달, 연결 끊김 처리 |
| 실행·입력 처리·저장 | `Assets/Scripts/Core/IFLifeApp.cs` | 턴 권한, 완료 기록 저장 |
| 이미지 | `Assets/Resources/` | 원본 크기와 카드 선택 영역 일치 |

큰 화면 코드인 `IFLifeUI.cs`와 동일한 Scene은 두 사람이 동시에 수정하지 않는 편이 좋습니다. 작업 전에 Issue에서 수정 구역을 나누세요.

## Unity 파일을 다룰 때

- `Assets`, `Packages`, `ProjectSettings`와 `.meta` 파일을 함께 커밋합니다.
- 파일 이동과 이름 변경은 Unity의 Project 창에서 하여 `.meta`의 GUID를 유지합니다.
- `.meta` 파일은 직접 새로 만들거나 임의로 삭제하지 않습니다.
- `Library`, `Temp`, `Logs`, `UserSettings`, `Builds`는 업로드하지 않습니다.
- Scene이나 Prefab에 충돌이 생기면 임의로 한쪽을 덮어쓰지 말고 담당자와 해결합니다.
- 사건 JSON을 직접 고친 뒤 `generate_content.py`를 실행하면 문구가 초기화됩니다. 평소에는 JSON을 직접 편집하세요.
- 이미지와 음원을 외부에서 추가하면 이용 조건과 출처를 PR에 남깁니다.
- 비밀번호, 토큰, 로그인 파일은 커밋하지 않습니다.

## 검증과 빌드

유니티 Console의 오류를 해결하고 변경한 화면이나 기능을 직접 실행해 확인합니다.
자동 규칙 검사는 Unity의 `ProjectSetup.Tests`가 담당합니다. 전체 준비와 Windows 빌드는 `ProjectSetup.Prepare`가 담당하며, 이 작업은 기본 Scene을 다시 생성하므로 Scene을 직접 편집한 경우 먼저 커밋하고 담당자와 확인하세요.

팀 테스트용 배치 빌드에는 `-iflife-build-id 0.4.0-test.abcdef0`처럼 소스 커밋을 포함한 번호를 지정할 수 있습니다. 해당 번호와 LAN 프로토콜, Unity 버전은 실행 파일 옆 `BUILD.txt`와 게임 대기실에 표시됩니다.

실행 파일은 각자 빌드하여 만들 수 있습니다. 저장소에는 재생성 가능한 소스만 보관하고, 배포본이 필요하면 GitHub Releases에 별도로 올립니다.
