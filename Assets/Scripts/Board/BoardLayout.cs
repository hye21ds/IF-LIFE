using UnityEngine;
namespace IFLife {
// Clockwise centres follow the exact supplied 1448 x 1086 illustration.
public static class BoardLayout {
 public const int Count=32;public const float SourceWidth=1448,SourceHeight=1086;
 public static readonly string[] Names={"START · 대학생활","강의 수강","동아리 활동","과제 수행","자격증 준비","면접 준비","진로 탐색","인턴십 체험","이벤트","취업 준비","공모전 참가","이벤트","역량 개발","성과 관리","실무 적응","입사 온보딩","입사 준비","퇴근 후 취미","건강검진","보험 가입","장보기","생활비 관리","공과금 납부","자취 시작","가족과 시간","주택 마련","이벤트","건강검진","취미 생활","여행·여가","손주와 시간","노후 설계"};
 public static readonly Vector2[] Centres={new Vector2(693/1448f,765/1086f),new Vector2(802/1448f,704/1086f),new Vector2(877/1448f,660/1086f),new Vector2(951/1448f,611/1086f),new Vector2(1024/1448f,563/1086f),new Vector2(1091/1448f,519/1086f),new Vector2(1157/1448f,477/1086f),new Vector2(1220/1448f,433/1086f),new Vector2(1286/1448f,386/1086f),new Vector2(1211/1448f,350/1086f),new Vector2(1142/1448f,316/1086f),new Vector2(1071/1448f,282/1086f),new Vector2(1000/1448f,251/1086f),new Vector2(927/1448f,221/1086f),new Vector2(852/1448f,192/1086f),new Vector2(778/1448f,170/1086f),new Vector2(703/1448f,145/1086f),new Vector2(610/1448f,162/1086f),new Vector2(548/1448f,188/1086f),new Vector2(488/1448f,214/1086f),new Vector2(426/1448f,240/1086f),new Vector2(363/1448f,267/1086f),new Vector2(298/1448f,295/1086f),new Vector2(235/1448f,322/1086f),new Vector2(167/1448f,416/1086f),new Vector2(230/1448f,460/1086f),new Vector2(296/1448f,505/1086f),new Vector2(365/1448f,549/1086f),new Vector2(430/1448f,593/1086f),new Vector2(496/1448f,636/1086f),new Vector2(562/1448f,680/1086f),new Vector2(625/1448f,724/1086f)};
 public static bool IsWarning(int position){return position==8||position==11||position==26;}
 public static int Index(int position){return Mathf.Clamp(position,0,Count-1);}
 public static string CardId(int position){return "G"+(100+Index(position));}
}
}
