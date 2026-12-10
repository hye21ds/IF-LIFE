using System;
using System.Linq;
using IFLife;
using UnityEngine;
public static class FinalReviewSetup {
 public static void Tests(){
  if(Resources.Load<Texture2D>("Endings/final-review-reference")==null)throw new Exception("Missing final review artwork");
  var p=new Player();var job=new History{card="J_JOB08_2",title="실제 직업 선택",choice="확장에 도전",tags=new[]{"expansion"}};var health=new History{card="G203",title="실제 건강 사건",choice="위기 경험",effect="건강 -10",tags=new[]{"crisis"}};var relation=new History{card="J_JOB08_4",title="실제 관계 선택",choice="함께 성장",tags=new[]{"relations"}};
  p.history.Add(job);p.history.Add(health);p.history.Add(relation);p.history.Add(new History{card="GROW_career_1",title="회고",choice="새 계획",tags=new[]{"reflection"}});p.history.Add(new History{card="B12",title="마지막 회고",choice="돌아보기"});
  var highlights=IFLifeApp.FinalReviewHighlights(p);if(!highlights.SequenceEqual(new[]{job,health,relation})||highlights.Length!=3||highlights.Distinct().Count()!=3||!highlights.Contains(health)||highlights.Any(h=>!p.history.Contains(h)))throw new Exception("Fabricated or duplicate highlights");
  var empty=IFLifeApp.FinalReviewHighlights(new Player());if(empty.Length!=0)throw new Exception("Empty history invented selections");
  var shortHistory=new Player();shortHistory.history.Add(new History{card="GROW_learning_1",title="배움",choice="나누기"});if(IFLifeApp.FinalReviewHighlights(shortHistory).Length!=1)throw new Exception("Short history fallback");
  var snapshot=JsonUtility.FromJson<Player>(JsonUtility.ToJson(p));if(!IFLifeApp.FinalReviewHighlights(snapshot).Select(h=>h.card).SequenceEqual(highlights.Select(h=>h.card)))throw new Exception("Highlight snapshot differs");
  p.review="기회";
  if(IFLifeApp.FinalReviewHighlights(p)[0]!=job)throw new Exception("Opportunity choice did not lead the review");
  p.review="사람";
  if(IFLifeApp.FinalReviewHighlights(p)[0]!=relation)throw new Exception("People choice did not lead the review");
  var gathering=new History{card="C01",title="동아리 환영 모임",choice="참여하기",cause="종서와 함께했다",tags=new[]{"community"}};
  p.history.Add(gathering);
  if(IFLifeApp.FinalReviewHighlights(p)[0]!=gathering)throw new Exception("Actual shared gathering missing from the people recap");
  var peopleFallback=new Player{review="사람"};
  var chosenTheme=new History{card="B12",title="마지막 회고",choice="함께한 사람을 돌아본다"};
  peopleFallback.history.Add(chosenTheme);
  if(!IFLifeApp.FinalReviewHighlights(peopleFallback).SequenceEqual(new[]{chosenTheme}))throw new Exception("Review theme fallback invented records");
  CheckSharedEndingReveal();
  CheckEndingArtwork();
  CheckCareerEpilogues();
  CheckSelectedStoryReplay();
  CheckEndingDecisionChain();
  Debug.Log("IF LIFE FINAL REVIEW CHECKS PASSED: real memories, deterministic snapshot, and shared reveal with distinct goal ranks");
 }

 static void CheckEndingDecisionChain(){
  var player=new Player{careerId="JOB01"};
  var first=new History{card="B01",choice="아르바이트를 한다"};
  var career=new History{card="JOB01",choice="소프트웨어 개발자"};
  var project=new History{card=LifeGame.ProjectRouteCard,choice="새 프로젝트에 도전한다"};
  var mentor=new History{card="J_JOB01_4",index=1,choice="후임에게 설계와 운영 기준을 나눠 준다"};
  var personal=new History{card="EPI_STORY",choice="내 속도로 저녁을 보낸다"};
  player.history.AddRange(new[]{first,career,project,mentor,personal});
  var story=new EndingStory("다음 팀을 위한 기준","운영을 이어갈 기준을 남겼습니다.","relationships",mentor);
  var moments=IFLifeApp.EndingDecisionChain(player,story);
  if(!moments.Select(moment=>moment.Decision).SequenceEqual(new[]{first,project,mentor})||
     !moments.Select(moment=>moment.Label).SequenceEqual(new[]{"첫 결정","중간 갈림길","결말에 남은 선택"}))
   throw new Exception("Ending decisions must use actual records in chronological order and end at the displayed evidence.");
  if(!IFLifeApp.UsesSoftwareMentorScene(player,story)||
     IFLifeApp.UsesSoftwareMentorScene(new Player{careerId="JOB02"},story)||
     Resources.Load<Texture2D>(IFLifeApp.SoftwareMentorScenePath)==null)
   throw new Exception("Career-specific artwork must only follow the software mentoring decision.");

  var oldVersion=JsonUtility.FromJson<Player>(JsonUtility.ToJson(player));
  if(IFLifeApp.EndingDecisionChain(oldVersion,story).Any(moment=>moment.Label=="결말에 남은 선택"))
   throw new Exception("Unmatched evidence from another snapshot must not be displayed as a recorded cause.");
  var earlyEnding=new EndingStory("첫 직업","", "career",career);
  if(!IFLifeApp.EndingDecisionChain(player,earlyEnding).Select(moment=>moment.Decision).SequenceEqual(new[]{first,career}))
   throw new Exception("A decision after the evidence cannot appear before it.");
  if(IFLifeApp.EndingDecisionChain(new Player(),default).Length!=0)
   throw new Exception("A missing decision history cannot invent ending events.");
 }

 static void CheckSelectedStoryReplay(){
  var game=new LifeGame(JsonUtility.FromJson<Content>(Resources.Load<TextAsset>("Cards/events").text));
  game.Add("혜나",0,0);
  game.Add("종서",1,1);
  foreach(var player in game.s.players)player.ready=true;
  if(!game.StartPositionGame())throw new Exception("Cannot start the personal story fixture");
  game.s.phase="ending";
  game.s.epiloguePendingMask=3;
  var players=game.s.players;
  var endingsCard=game.content.Get("J_JOB01_4");
  var choices=endingsCard.choices;
  for(int seat=0;seat<players.Count;seat++){
   var player=players[seat];
   player.careerId="JOB01";
   player.finalReview=true;
   player.goalFinishStats=new[]{20,20,20,20,20};
   player.stats=(int[])player.goalFinishStats.Clone();
   player.history.Add(new History{card=endingsCard.id,title=endingsCard.title,choice=choices[seat].text,index=seat,tags=choices[seat].tags});
  }
  var first=game.PreviewPersonalEndingScene(players[0],0);
  var second=game.PreviewPersonalEndingScene(players[1],0);
  if(first.Title==second.Title||first.Line==second.Line||first.Evidence!=players[0].history[0]||second.Evidence!=players[1].history[0])
   throw new Exception("Different career decisions must earn different personal stories and show their own evidence");
  if(!game.SubmitEpilogue(0,0)||!game.SubmitEpilogue(1,0)||!game.CanRetryCurrentMatch||
     players.Any(player=>!player.stats.SequenceEqual(player.goalFinishStats)))
   throw new Exception("Selecting personal scenes must preserve frozen scores and settle rematch readiness");

  var archive=JsonUtility.FromJson<Session>(JsonUtility.ToJson(game.s));
  var reloaded=archive.players[0];
  choices[0].text="새 버전의 직업 선택";
  reloaded.history.Add(new History{card=endingsCard.id,choice=choices[1].text,index=1});
  var archived=game.ChosenPersonalEndingScene(reloaded);
  if(archived.Title!=first.Title||archived.Line!=first.Line||archived.Theme!=first.Theme||archived.Evidence!=reloaded.history[0])
   throw new Exception("An archived scene must keep its chosen caption and evidence after a catalog or history change");

  var legacy=JsonUtility.FromJson<Player>("{\"careerId\":\"JOB01\",\"history\":[{\"card\":\"EPI_STORY\",\"index\":0,\"choice\":\"지난 제목\",\"effect\":\"지난 이야기\"}]}");
  var legacyStory=game.ChosenPersonalEndingScene(legacy);
  if(legacyStory.Title!="지난 제목"||legacyStory.Line!="지난 이야기"||legacyStory.Theme!="career")
   throw new Exception("Older chosen stories must retain their saved text");
 }

 static void CheckCareerEpilogues(){
  var game=new LifeGame(JsonUtility.FromJson<Content>(Resources.Load<TextAsset>("Cards/events").text));
  var titles=new System.Collections.Generic.HashSet<string>();
  foreach(var career in game.careers.careers)foreach(int stage in new[]{3,4}){
   var card=game.content.Get("J_"+career.id+"_"+stage);
   for(int i=0;i<card.choices.Length;i++){
    var option=card.choices[i];
    var decision=new History{card=card.id,title=card.title,choice=option.text,index=i,tags=option.tags};
    var player=new Player{careerId=career.id,systemVersion=2,finalReview=true,finalEndingId="END_"+career.id+"_GENERAL",
     stats=new[]{20,20,20,20,20}};
    player.history.Add(decision);
    var ending=game.GetEnding(player);
    var story=game.DescribeEnding(player,ending);
    string expectedTheme=i==0?"career":i==1?"relationships":"restart";
    if(ending.id!=player.finalEndingId||story.Evidence!=decision||story.Theme!=expectedTheme||
       !titles.Add(story.Title)||string.IsNullOrEmpty(story.Line)||story.Line.Contains(option.text))
     throw new Exception("Incorrect epilogue for "+card.id+" option "+i);
   }
  }
  if(titles.Count!=72)throw new Exception("Expected six distinct choice stories per career");

  var oldPlayer=new Player{careerId="JOB01",systemVersion=2,finalReview=true,finalEndingId="END_JOB01_GENERAL",
   stats=new[]{20,20,20,20,20}};
  var oldRecord=new History{card="J_JOB01_4",index=1,choice="이전 버전에서 골랐던 선택"};
  oldPlayer.history.Add(oldRecord);
  var oldStory=game.DescribeEnding(oldPlayer,game.GetEnding(oldPlayer));
  if(oldStory.Evidence!=oldRecord||oldStory.Title.Contains("다음 팀")||oldStory.Line.Contains(oldRecord.choice))
   throw new Exception("An edited option must not replace an archived player's actual choice");
  oldPlayer.history.Clear();
  if(game.DescribeEnding(oldPlayer,game.GetEnding(oldPlayer)).Evidence!=null)
   throw new Exception("Missing history must not create a fictional evidence entry");

  var authored=game.AllEndings.First(ending=>ending.id=="END_JOB01_2");
  var representativeDecision=new History{card="J_JOB01_4",index=1,tags=new[]{"relations"}};
  oldPlayer.history.Add(representativeDecision);
  var representative=game.DescribeEnding(oldPlayer,authored);
  if(representative.Title!=authored.title||representative.Theme!="relationships"||representative.Evidence!=representativeDecision||
     representative.Line!=authored.description)
   throw new Exception("A historical choice should keep the complete default ending text");

  var ceo=game.AllEndings.First(ending=>ending.id=="END_JOB08_2");
  var founder=new Player{careerId=ceo.careerId,stats=ceo.fixtureStats};
  var schedule=CareerDecision(game,"J_JOB08_3",1);
  var teamDecision=CareerDecision(game,"J_JOB08_4",1);
  founder.history.Add(schedule);
  var scheduled=game.DescribeEnding(founder,ceo);
  founder.history.Add(teamDecision);
  founder.history.Add(CareerDecision(game,"J_JOB08_3",0));
  founder.history.Add(new History{card="C02",tags=new[]{"relations"}});
  founder.history.Add(CareerDecision(game,"J_JOB05_4",1));
  var team=game.DescribeEnding(founder,ceo);
  if(ceo.title!=team.Title||scheduled.Evidence!=schedule||team.Evidence!=teamDecision||team.Line==scheduled.Line||team.Line==ceo.description)
   throw new Exception("The same ending must use the story from the actual matching career choice, even after other related records");

  var comeback=game.AllEndings.First(ending=>ending.id=="END_JOB08_3");
  founder.stats=comeback.fixtureStats;
  founder.history.Clear();
  founder.history.Add(CareerDecision(game,"J_JOB08_3",2));
  founder.history.Add(new History{card="G203",tags=new[]{"crisis"}});
  var genericRetry=new History{card="G204",tags=new[]{"retry"}};
  founder.history.Add(genericRetry);
  var genericRecovery=game.DescribeEnding(founder,comeback);
  var careerRetry=CareerDecision(game,"J_JOB08_4",2);
  founder.history.Add(careerRetry);
  var recovery=game.DescribeEnding(founder,comeback);
  if(genericRecovery.Evidence!=genericRetry||genericRecovery.Line!=comeback.description||recovery.Evidence!=careerRetry||recovery.Line==genericRecovery.Line)
   throw new Exception("A recovery ending must only use a career decision made after the recorded crisis");
  Debug.Log("IF LIFE CAREER EPILOGUES PASSED: 72 choice stories, full base text, archived choices, exact evidence and recovery order.");
 }

 static History CareerDecision(LifeGame game,string cardId,int index){
  var card=game.content.Get(cardId);
  var option=card.choices[index];
  return new History{card=card.id,title=card.title,choice=option.text,index=index,tags=option.tags};
 }

 static void CheckEndingArtwork(){
  string expansion=IFLifeApp.EndingSceneArtwork(new Ending{requiredTag="expansion"});
  string relations=IFLifeApp.EndingSceneArtwork(new Ending{requiredTag="relations"});
  string recovery=IFLifeApp.EndingSceneArtwork(new Ending{requiredTag="retry",requiresRecovery=true});
  if(new[]{expansion,relations,recovery}.Distinct().Count()!=3)throw new Exception("Ending themes must use distinct artwork");
  foreach(string path in new[]{expansion,relations,recovery,"Events/club-gathering-plaza","Events/river-walk-memory","Events/culture-courtyard-memory"}){
   var art=Resources.Load<Texture2D>(path);
   if(art==null||Mathf.Abs((float)art.width/art.height-16f/9)>0.025f)
    throw new Exception("Missing landscape ending art: "+path);
  }
 }

 static void CheckSharedEndingReveal(){
  var game=new LifeGame(JsonUtility.FromJson<Content>(Resources.Load<TextAsset>("Cards/events").text));
  game.Add("민서",0,0);
  game.Add("하늘",1,1);
  game.s.players[0].goal=2;
  foreach(var player in game.s.players)player.ready=true;
  if(!game.StartPositionGame())throw new Exception("Cannot start the shared reveal fixture");
  foreach(var player in game.s.players){
   player.stats=new[]{20,20,20,20,20};
   player.careerId="JOB01";
   player.boardComplete=true;
  }
  game.s.stage=5;
  game.s.phase="review";
  game.s.positionRound=8;
  game.RecordGrowthRace("완주");
  game.s.players[1].stats[0]--;
  if(!game.CompleteReview()||game.s.turn!=1||game.s.players.Any(LifeGame.EndingUnlocked)||
     !game.Grow(1)||game.s.phase!="ending"||
     game.s.players.Any(player=>!LifeGame.EndingUnlocked(player)||string.IsNullOrEmpty(player.finalEndingId)))
   throw new Exception("The last growth choice must reveal both endings together");
  if(!game.s.players.Select(game.RaceRank).SequenceEqual(new[]{1,2})||
     game.s.players[0].growthFinishRound!=game.s.players[1].growthFinishRound||
     game.s.players.Count(game.FinalGoalMet)!=1)
   throw new Exception("Shared growth milestone changed the two distinct goal ranks");
  var snapshot=JsonUtility.FromJson<Session>(JsonUtility.ToJson(game.s));
  if(snapshot.running||snapshot.phase!="ending"||
     !snapshot.players.Select(player=>player.finalEndingId).SequenceEqual(game.s.players.Select(player=>player.finalEndingId)))
   throw new Exception("Both endings must arrive in one finished snapshot");
 }

 public static void Build(){Tests();TurningWheelSetup.Build();}
}
