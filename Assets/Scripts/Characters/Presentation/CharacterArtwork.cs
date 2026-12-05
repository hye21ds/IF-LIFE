using System.Collections.Generic;
using UnityEngine;
namespace IFLife {
// Resources 경로와 외형 번호를 한곳에서 관리하고 화면별로 같은 텍스처를 재사용합니다.
public static class CharacterArtwork {
    public static readonly string[] Ids={"F01","M01","F02","M02"};
    static readonly Dictionary<string,Texture2D> cache=new Dictionary<string,Texture2D>();
    public static Texture2D Load(string path){if(!cache.TryGetValue(path,out var texture)){texture=Resources.Load<Texture2D>("Characters/"+path);cache[path]=texture;}return texture;}
    public static Texture2D Body(int avatar,int stage){string id=Ids[Mathf.Clamp(avatar,0,3)];return Load("Board/"+id+"/"+id.ToLowerInvariant()+"_s"+(Mathf.Clamp(stage,0,5)+1).ToString("00")+"_idle");}
    public static Texture2D Portrait(int avatar,int stage){string id=Ids[Mathf.Clamp(avatar,0,3)];return Load("Portraits/"+id+"/"+id.ToLowerInvariant()+"_s"+(Mathf.Clamp(stage,0,5)+1).ToString("00")+"_portrait");}
    public static Texture2D Career(string route){string name=route=="취업"?"employee":route=="창업"?"founder":route=="진학"||route=="대학원 진학"?"graduate":null;return name==null?null:Load("Careers/career_"+name);}
    public static Texture2D Reaction(string reaction){string name=reaction=="박수"?"clap":reaction=="축하"?"celebrate":reaction=="응원"?"cheer":reaction=="놀람"?"surprised":reaction=="슬픔"?"sad":reaction=="고민"?"think":null;return name==null?null:Load("Reactions/reaction_"+name);}
}
}
