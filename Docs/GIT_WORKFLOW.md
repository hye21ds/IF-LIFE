# 유니티 · VS Code · GitHub 연결

현재 세 곳은 같은 프로젝트를 사용합니다.

- Unity와 VS Code 프로젝트 폴더: `C:\Users\유혜나\UnityProjects\IF-LIFE`
- GitHub 저장소: https://github.com/hye21ds/IF-LIFE
- 기본 브랜치: `main`
- Git 원격 이름: `origin`

## 수정한 내용을 업로드할 때

1. Unity와 VS Code에서 수정한 파일을 먼저 저장합니다.
2. VS Code의 `Terminal → New Terminal`을 누릅니다. 이 작업공간의 새 터미널은 프로젝트 폴더에서 시작합니다.
3. 현재 위치를 확인합니다.

```powershell
git rev-parse --show-toplevel
git status
git remote -v
```

4. 변경 내용을 확인하고 커밋한 뒤 업로드합니다.

```powershell
git add .
git commit -m "수정한 내용을 짧게 적기"
git push
```

`git commit`은 PC에 변경 기록을 남기는 작업이고 `git push`까지 해야 GitHub에 올라갑니다.
Unity에서 재생 중에 바꾼 Inspector 값은 재생을 종료하면 되돌아갈 수 있으므로 저장할 편집은 재생 모드 밖에서 확인하세요.

## 팀원이 수정한 내용을 받을 때

작업을 시작하기 전에 내 변경 내용을 커밋한 다음 받습니다.

```powershell
git pull --ff-only
```

충돌이나 업로드 거부 메시지가 나오면 강제 업로드하지 말고 메시지를 확인합니다.

## 파일 주의사항

- `Assets`, `Packages`, `ProjectSettings`와 Unity의 `.meta` 파일은 함께 올립니다.
- `Library`, `Temp`, `Logs`, `UserSettings`, `Builds`는 `.gitignore`가 제외합니다.
- `.meta`는 VS Code 탐색기에서만 숨겨져 있습니다. 실제로는 보존되고 Git에도 포함됩니다.
- 일반적인 코딩은 `.cs` 파일에서 하고 Git 명령은 하단 터미널에 입력하세요.
- 날짜가 붙은 다른 저장소는 이 프로젝트의 업로드 대상이 아닙니다.
