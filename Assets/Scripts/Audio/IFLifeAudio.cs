using System;
using System.Collections.Generic;
using UnityEngine;
namespace IFLife {
public partial class IFLifeApp {
    AudioSource musicSource;AudioSource[] soundSources;int nextSound;
    readonly Dictionary<string,AudioClip> audioClips=new Dictionary<string,AudioClip>();
    readonly System.Random audioRandom=new System.Random(314159);
    float musicVolume=.34f,soundVolume=.65f,lastDiceImpact=-10;
    bool audioGrowth;bool audioMuted;string musicKey="",audioPhase="",audioCard="";int audioWalkSerial=-1,audioWalkStep=-1;
    void InitializeAudio(){
        if(musicSource!=null)return;
        musicVolume=Mathf.Clamp01(PlayerPrefs.GetFloat("IFLife.Audio.Music",.34f));soundVolume=Mathf.Clamp01(PlayerPrefs.GetFloat("IFLife.Audio.Effects",.65f));audioMuted=PlayerPrefs.GetInt("IFLife.Audio.Muted",0)!=0;
        var root=new GameObject("IF LIFE Music and Effects");root.transform.SetParent(transform,false);
        if(FindAnyObjectByType<AudioListener>()==null)root.AddComponent<AudioListener>();
        musicSource=root.AddComponent<AudioSource>();musicSource.playOnAwake=false;musicSource.loop=true;musicSource.spatialBlend=0;musicSource.volume=0;musicSource.priority=128;
        soundSources=new AudioSource[8];for(int i=0;i<soundSources.Length;i++){soundSources[i]=root.AddComponent<AudioSource>();soundSources[i].playOnAwake=false;soundSources[i].spatialBlend=0;soundSources[i].priority=64;}
    }
    AudioClip AudioClipFor(string key){if(!audioClips.TryGetValue(key,out var clip)){clip=Resources.Load<AudioClip>("Audio/"+key);audioClips[key]=clip;}return clip;}
    void PlaySound(string key,float gain=1){
        if(qaMode)return;
        InitializeAudio();if(audioMuted||soundVolume<=0)return;var clip=AudioClipFor(key);if(clip==null)return;
        var source=soundSources[nextSound++%soundSources.Length];source.pitch=.97f+(float)audioRandom.NextDouble()*.06f;source.volume=soundVolume*Mathf.Clamp01(gain);source.clip=clip;source.Play();
    }
    void DiceImpactSound(float speed){if(speed<.6f||Time.unscaledTime-lastDiceImpact<.055f)return;lastDiceImpact=Time.unscaledTime;PlaySound("dice-impact",Mathf.Clamp(speed/7,.18f,.85f));}
    void UpdateGameAudio(){
        if(qaMode)return;
        InitializeAudio();bool playing=started&&game.s.phase!="lobby";string wanted=playing?"cozy-board":"cozy-menu";
        if(musicKey!=wanted){musicSource.volume=Mathf.MoveTowards(musicSource.volume,0,Time.unscaledDeltaTime*.55f);if(musicSource.volume<=.001f){musicKey=wanted;musicSource.clip=AudioClipFor(wanted);if(musicSource.clip!=null)musicSource.Play();}}
        else musicSource.volume=Mathf.MoveTowards(musicSource.volume,audioMuted?0:musicVolume,Time.unscaledDeltaTime*.3f);
        string phase=started?game.s.phase:"menu";
        if(phase!=audioPhase){
            if(phase=="rolling")PlaySound("dice-shake",.65f);
            if(audioPhase=="rolling"&&phase!="rolling")PlaySound("dice-result",.55f);
            if(phase=="ending")PlaySound("ending",.7f);
            if(phase=="social-result"&&game.s.communityParticipants.Length>=2)PlaySound("stage-up",.42f);
            audioPhase=phase;
        }
        if(!started){audioCard="";audioWalkSerial=-1;return;}
        if(BoardMoving&&boardWalkStarted>=0&&!DiceVisible){
            int step=Mathf.Clamp(Mathf.FloorToInt((Time.unscaledTime-boardWalkStarted)/BoardStepSeconds),0,game.s.boardMoveTo-game.s.boardMoveFrom);
            if(audioWalkSerial!=game.s.boardMoveSerial){audioWalkSerial=game.s.boardMoveSerial;audioWalkStep=-1;}
            if(step!=audioWalkStep){audioWalkStep=step;PlaySound("pawn-step",.65f);}
        }
        if(CharacterGrowthVisible&&!audioGrowth)PlaySound("stage-up",.6f);audioGrowth=CharacterGrowthVisible;
        if(DiceVisible||BoardMoving||CharacterGrowthVisible)return;
        string card=game.s.serial+":"+phase+":"+game.s.card+":"+game.s.itemPopupCard;
        if(card!=audioCard){
            if(ItemPopupVisible)PlaySound("card-use",.7f);
            else if(NegativeEventVisible)PlaySound("negative",.55f);
            else if(phase=="choice"||phase=="career"||phase=="social")PlaySound("card-draw",.7f);
            else if(phase=="result")PlaySound("card-use",.45f);
            audioCard=card;
        }
    }
    void SaveAudioSettings(){
        PlayerPrefs.SetFloat("IFLife.Audio.Music",musicVolume);PlayerPrefs.SetFloat("IFLife.Audio.Effects",soundVolume);PlayerPrefs.SetInt("IFLife.Audio.Muted",audioMuted?1:0);PlayerPrefs.Save();
        if(audioMuted&&soundSources!=null)foreach(var source in soundSources)source.Stop();
    }
    void AudioSettingsPanel(){
        OneLine(new Rect(520,450,558,30),"소리 · 포근한 일상 음악",20,ink,true);
        OneLine(new Rect(520,493,150,29),"배경음악 "+Mathf.RoundToInt(musicVolume*100)+"%",18,ink,true);
        float music=GUI.HorizontalSlider(new Rect(689,503,386,22),musicVolume,0,1);
        OneLine(new Rect(520,540,150,29),"효과음 "+Mathf.RoundToInt(soundVolume*100)+"%",18,ink,true);
        float effects=GUI.HorizontalSlider(new Rect(689,550,386,22),soundVolume,0,1);
        if(!Mathf.Approximately(music,musicVolume)||!Mathf.Approximately(effects,soundVolume)){musicVolume=music;soundVolume=effects;SaveAudioSettings();}
        if(Button(new Rect(520,590,267,45),audioMuted?"전체 소리 켜기":"전체 소리 끄기")){audioMuted=!audioMuted;SaveAudioSettings();}
        if(Button(new Rect(806,590,269,45),"효과음 미리 듣기"))PlaySound("card-use");
    }
}
// Receives actual rigidbody contacts in the independent dice physics scene.
public sealed class DiceContactSound:MonoBehaviour {
    public Action<float> contact;
    void OnCollisionEnter(Collision collision){contact?.Invoke(collision.relativeVelocity.magnitude);}
}
}
