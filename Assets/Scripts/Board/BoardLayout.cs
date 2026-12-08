using UnityEngine;
namespace IFLife {
// Clockwise tile centres in the original 1450 x 1088 illustration.
public static class BoardLayout {
 public const int Count=32;
 public static readonly string[] Names={"START","OT·새내기","동아리 가입","과제·학습","이론·실습","이력서·면접","진로 고민","인턴 경험","이벤트","졸업 준비","공모전 도전","이벤트","투자·재테크(공동형)","건강 관리","생활비 관리","주거·생활","첫 월급","학점관리","전공선택","이벤트","자기계발","동아리 활동","팀 프로젝트","인간관계","가족과 자녀","내 집 마련","이벤트","취미와 여가","건강검진","여행·체험","문화·취미","입학·신입생"};
 public static readonly Vector2[] Centres={new Vector2(735/1450f,790/1088f),new Vector2(850/1450f,720/1088f),new Vector2(925/1450f,675/1088f),new Vector2(1000/1450f,618/1088f),new Vector2(1070/1450f,570/1088f),new Vector2(1150/1450f,518/1088f),new Vector2(1217/1450f,480/1088f),new Vector2(1290/1450f,440/1088f),new Vector2(1360/1450f,400/1088f),new Vector2(1265/1450f,365/1088f),new Vector2(1190/1450f,325/1088f),new Vector2(1115/1450f,290/1088f),new Vector2(1040/1450f,250/1088f),new Vector2(970/1450f,220/1088f),new Vector2(900/1450f,193/1088f),new Vector2(825/1450f,165/1088f),new Vector2(742/1450f,145/1088f),new Vector2(660/1450f,175/1088f),new Vector2(585/1450f,200/1088f),new Vector2(520/1450f,225/1088f),new Vector2(455/1450f,258/1088f),new Vector2(390/1450f,285/1088f),new Vector2(325/1450f,310/1088f),new Vector2(260/1450f,340/1088f),new Vector2(190/1450f,435/1088f),new Vector2(260/1450f,480/1088f),new Vector2(325/1450f,525/1088f),new Vector2(390/1450f,570/1088f),new Vector2(460/1450f,620/1088f),new Vector2(520/1450f,670/1088f),new Vector2(580/1450f,710/1088f),new Vector2(650/1450f,750/1088f)};
 public static bool IsWarning(int position){return position==8||position==11||position==19||position==26;}
 public static int Index(int position){return Mathf.Clamp(position,0,Count-1);}
 public static string CardId(int position){return "G"+(100+Index(position));}
}
}
