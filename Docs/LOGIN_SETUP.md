# 온라인 로그인

`Assets/Scripts/Login`은 로그인 화면과 Supabase 인증 API 연결을 담당합니다. 로그인 성공 후 기존 메인 화면으로 이동합니다. 계정은 이메일 아이디를 사용합니다.

## 파일

- `IFLifeLogin.cs`: 로그인, 회원가입, 이메일 인증, 비밀번호 재설정, 로그아웃 화면과 상태 전환
- `OnlineAuthClient.cs`: HTTPS 인증 요청, 세션 갱신, 오류 표시
- `AuthConfig.cs`: 서버 설정과 응답 형식
- `Assets/Resources/Login/login-reference.png`: 사용자가 제공한 로그인 참고 이미지
- `Assets/Resources/Login/auth-config.json`: 공개 클라이언트 연결 설정
- `Assets/Editor/LoginSetup.cs`: 실행 메뉴, 검사, Windows 빌드

## 서버 연결 (프로젝트 소유자가 한 번 설정)

1. https://supabase.com/dashboard 에서 본인 계정으로 프로젝트를 만듭니다.
2. 프로젝트의 Project URL과 Publishable key(또는 anon key)를 확인합니다.
3. `auth-config.json`에 `projectUrl`, `publishableKey`를 입력합니다. 관리자 secret/service_role 키는 넣지 않습니다. 공개 키는 비밀번호가 아니며 클라이언트에 포함됩니다.
4. Authentication에서 이메일 가입과 Confirm email을 활성화하고 최소 비밀번호 길이를 8자 이상으로 설정합니다.
5. 기본 메일은 링크 방식입니다. 메일의 인증/재설정 버튼에서 링크 주소를 복사해 게임의 인증 입력칸에 붙여넣습니다. 링크를 먼저 클릭하면 일회용 인증이 소모될 수 있습니다. 가입 인증은 메일에서 인증을 마친 후 게임에서 로그인해도 됩니다. SMTP 연결 후 메일 템플릿에 `{{ .Token }}`을 넣으면 인증번호도 사용할 수 있습니다.
6. 실제 사용자에게 메일을 발송하려면 본인의 SMTP 서비스를 연결합니다. Supabase 기본 메일 발송은 수신자와 발송량이 제한돼 일반 사용자 서비스에 충분하지 않습니다.
7. Unity 메뉴 `IF LIFE → 로그인 화면 실행`으로 실행합니다. 회원가입 → 메일 인증번호 → 메인 진입, 로그아웃 → 로그인, 비밀번호 찾기 → 메일 인증번호 → 새 비밀번호 → 재로그인을 확인합니다.
8. 다른 PC에서 같은 서버 설정으로 게임을 실행하면 같은 계정으로 로그인할 수 있습니다.

연결 정보가 비어 있으면 화면에 준비 중이라고 표시하고 로그인 성공으로 처리하지 않습니다. 서버 미설정 상태의 빌드에서는 게임 진입이 제한됩니다.

## 저장 및 기능 범위

아이디 저장은 이메일만 이 PC의 PlayerPrefs에 보관합니다. 비밀번호와 로그인 토큰은 디스크/PlayerPrefs/Git에 저장하지 않으며, 게임 재실행 시 로그인해야 합니다. 로그인 중 세션은 메모리에 보관하고 만료 전에 갱신합니다. 비밀번호 찾기 성공 여부는 계정 존재를 공개하지 않습니다.

온라인 계정 인증과 게임 저장 동기화는 별개입니다. 기존 인생 기록은 현재 PC에 저장되며 다른 PC로 자동 동기화되지 않습니다. LAN 게임의 방 접속도 기존 방식입니다.

## 검사

Unity 메뉴 `IF LIFE → 로그인 검사`로 입력, 설정, 응답 파싱, 로그아웃 및 기존 게임 회귀 검사를 실행합니다. 이 검사는 실제 서버 가입/메일 수신을 대신하지 않습니다. 실제 계정 검증에는 위 서버 설정과 본인의 테스트 이메일이 필요합니다.

API 근거: https://supabase.github.io/auth/ 및 https://supabase.com/docs/guides/auth/passwords
메일 제한: https://supabase.com/docs/guides/auth/rate-limits

## 연결된 서버

IF-LIFE 프로젝트(서울 리전)의 공개 설정을 연결했습니다. Supabase 기본 이메일 서비스에는 수신자와 발송량 제한이 있어 일반 사용자 가입/복구 메일은 본인 SMTP 연결이 필요합니다.
