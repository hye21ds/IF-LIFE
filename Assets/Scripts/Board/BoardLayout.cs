using UnityEngine;
namespace IFLife {
// Clockwise centres follow the exact supplied 1447 x 1087 illustration.
public static class BoardLayout {
 public const int Count=32;public const float SourceWidth=1447,SourceHeight=1087;
 public static readonly string[] Names={"START · 대학생활","강의 수강","동아리 활동","과제 수행","자격증 준비","면접 준비","진로 탐색","인턴십 채용","이벤트","취업 준비","공모전 참가","이벤트","역량 개발","성과 관리","실무 적응","입사 온보딩","입사 준비","퇴근 후 취미","건강 관리","보험 가입","자취 시작","생활비 관리","월급 납부","장보기","가족과 시간","주택 마련","이벤트","건강검진","취미 생활","여행·여가","부모와 시간","노후 설계"};
 public static readonly Vector2[] Centres={new Vector2(703/1447f,773/1087f),new Vector2(812/1447f,712/1087f),new Vector2(887/1447f,668/1087f),new Vector2(961/1447f,619/1087f),new Vector2(1034/1447f,571/1087f),new Vector2(1101/1447f,527/1087f),new Vector2(1167/1447f,485/1087f),new Vector2(1230/1447f,441/1087f),new Vector2(1296/1447f,394/1087f),new Vector2(1221/1447f,358/1087f),new Vector2(1152/1447f,324/1087f),new Vector2(1081/1447f,290/1087f),new Vector2(1010/1447f,259/1087f),new Vector2(937/1447f,229/1087f),new Vector2(862/1447f,200/1087f),new Vector2(788/1447f,178/1087f),new Vector2(713/1447f,153/1087f),new Vector2(620/1447f,170/1087f),new Vector2(558/1447f,196/1087f),new Vector2(498/1447f,222/1087f),new Vector2(436/1447f,248/1087f),new Vector2(373/1447f,275/1087f),new Vector2(308/1447f,303/1087f),new Vector2(245/1447f,330/1087f),new Vector2(177/1447f,424/1087f),new Vector2(240/1447f,468/1087f),new Vector2(306/1447f,513/1087f),new Vector2(375/1447f,557/1087f),new Vector2(440/1447f,601/1087f),new Vector2(506/1447f,644/1087f),new Vector2(572/1447f,688/1087f),new Vector2(635/1447f,732/1087f)};
 public static bool IsWarning(int position){return position==8||position==11||position==26;}
 public static int StageAt(int position){int tile=Wrap(position);for(int stage=LifeGame.Starts.Length-1;stage>=0;stage--)if(tile>=LifeGame.Starts[stage])return stage;return 0;}
 public static int Wrap(int position){return ((position%Count)+Count)%Count;}
 public static int Index(int position){return Mathf.Clamp(position,0,Count-1);}
 public static string CardId(int position){return "G"+(100+Index(position));}
}
}
