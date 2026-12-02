using System;
namespace IFLife
{
    // IDs match the submitted design. General events select by dice within the current stage.
    public static class Catalog
    {
        static Choice C(string t,int m=0,int k=0,int h=0,int happy=0,int r=0){return new Choice(t,m,k,h,happy,r);}
        public static readonly Card[] Major={
            new Card("B01","첫 여름방학",C("자격증 공부",-10,15),C("아르바이트",20,0,0,-5),C("여행",-20,0,0,15)),
            new Card("B02","졸업 후 진로",C("취업"),C("창업"),C("대학원 진학")),
            new Card("B03","첫 업무",C("어려운 업무 도전",0,10,-5),C("적응부터 시작",0,0,5,5)),
            new Card("B04","교육 기회",C("직무 교육",-10,10),C("휴식 확보",0,0,10)),
            new Card("B05","승진 제안",C("책임 있는 직책",15,0,-10),C("현재 업무 유지",0,0,0,5,10)),
            new Card("B06","첫 손님",C("홍보 확대",-10,0,0,0,10),C("기존 손님 응대",5,0,0,5)),
            new Card("B07","공간 운영",C("매장 확장",-15,10),C("작은 규모 유지",10,0,0,0,5)),
            new Card("B08","새 거래",C("거래 확대",15,0,-10),C("단골 중심 운영",5,0,0,0,10)),
            new Card("B09","연구 주제",C("심화 연구",0,15,-5),C("현장 연계 주제",0,10,0,0,5)),
            new Card("B10","진로 경험",C("학회 발표",-10,10),C("기업 실습",10,0,0,0,5)),
            new Card("B11","졸업 과제",C("연구 과제",0,10,-5),C("실무 연계 결과물",15,0,0,0,5)),
            new Card("B12","인생 회고",C("기억에 남는 기회"),C("함께한 사람"))};
        public static readonly Card[] General={
            new Card("G01","동아리 모집",C("활동 참여",0,0,-5,0,10),C("개인 공부",0,5)),
            new Card("G02","팀플 준비",C("발표 담당",0,5,0,0,5),C("자료 조사",0,10)),
            new Card("G03","과제 마감",C("지원 신청"),C("직접 마무리",0,5)),
            new Card("G04","자격을 써볼 기회 — 방학의 공부 기록",C("실무 과제",10,5),C("일반 체험",0,0,0,5)),
            new Card("G05","사장님의 제안 — 방학의 근무 기록",C("운영 배우기",0,10),C("추가 근무",10,0,-5)),
            new Card("G06","경험 나누기 — 방학의 여행 기록",C("발표 준비",0,10),C("교류",0,0,0,0,10)),
            new Card("G07","과로 신호",C("추가 업무",10,0,-10),C("일찍 쉬기",0,0,10)),
            new Card("G08","동료와의 약속",C("만나기",-5,0,0,0,10),C("다음에 약속",0,0,0,5)),
            new Card("G09","첫 수입",C("저축",10),C("취미",0,0,0,10)),
            new Card("G10","독립 준비",C("시설 좋은 집",-10,0,0,10),C("지출 줄이기",5)),
            new Card("G11","예상 못한 지출",C("지원 제도 확인"),C("계획 조정",0,5)),
            new Card("G12","생일",C("함께 보내기",-5,0,0,0,10),C("축하 연락",0,0,0,0,5)),
            new Card("G13","건강검진",C("정밀 검진",-10,0,15),C("생활 관리",0,0,5)),
            new Card("G14","새 취미",C("수업 등록",-5,0,0,10),C("동네 활동",0,0,0,0,5)),
            new Card("G15","노후 계획",C("저축 점검",10),C("여유 시간",0,0,5,5))};
        public static Card For(int stage,int round,Player p,int dice)
        {
            if(round==1)return stage==1?Major[0]:stage==2?Major[1]:stage==6?Major[11]:Major[2+p.route*3+stage-3];
            if(stage==2)return General[3+Math.Max(0,p.vacation)];
            int start=stage==1?0:stage==3?6:stage==4?9:stage==5?11:13;
            int count=stage==1||stage==3?3:2;return General[start+(dice-1)%count];
        }
        public static Card Community(int stage)
        {return new Card("C0"+((stage+1)/2),stage==1?"동아리 환영 모임":stage==3?"동네 산책":"작은 문화 모임",stage==3?C("참여",0,0,3):C("참여",-5,0,0,5),stage==3?C("쉬기",0,0,0,3):C("쉬기",0,0,3));}
    }
}
