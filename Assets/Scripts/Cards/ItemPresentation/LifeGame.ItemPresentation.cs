using UnityEngine;
namespace IFLife {
public partial class LifeGame {
    void ShowItemCard(int item,string mode,string effect){s.itemPopupSerial++;s.itemPopupCard=item;s.itemPopupPlayer=Current.name;s.itemPopupMode=mode;s.itemPopupEffect=effect;s.itemPopupRemaining=4.5f;}
    public void DismissItemCard(){s.itemPopupRemaining=0;}
}
}
