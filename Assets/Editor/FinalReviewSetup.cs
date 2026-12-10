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
  Debug.Log("IF LIFE FINAL REVIEW CHECKS PASSED: theme controls the featured memory, real history only, short/empty histories, deterministic snapshot, supplied icons");
 }
 public static void Build(){Tests();TurningWheelSetup.Build();}
}
