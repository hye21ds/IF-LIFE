using System;
using System.Linq;
namespace IFLife {
public partial class LifeGame {
    public bool RetryMatch(){
        if(s.phase!="ending")return false;var previous=s.players.ToArray();s=new Session();
        foreach(var p in previous){Add(p.name,p.avatar,p.goal);var fresh=s.players.Last();fresh.connected=p.connected;fresh.ready=true;}
        return true;
    }
    public bool SelectNavigationRoute(int option){
        if(s.phase!="navigation-route"||option<0||option>2)return false;
        Current.route=new[]{"취업","창업","진학"}[option];Current.careerId="";s.phase=s.positionProgress&&s.stage<2?"roll":"career";s.remaining=20;s.serial++;if(s.positionProgress&&s.positionLanding)ContinuePositionLanding();return true;
    }
}
}
