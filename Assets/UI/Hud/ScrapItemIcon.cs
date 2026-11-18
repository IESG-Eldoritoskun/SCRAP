using UnityEngine;
using UnityEngine.UI;

// Technical pictograms matching the existing HUD; no texture or render camera needed.
[RequireComponent(typeof(CanvasRenderer))]
public sealed class ScrapItemIcon : MaskableGraphic
{
    public ScrapUpgradeItem item;
    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();if(!item)return;
        var r=rectTransform.rect;float s=Mathf.Min(r.width,r.height)/100;
        Vector2 P(float x,float y)=>r.center+new Vector2(x,y)*s;
        void L(float x,float y,float a,float b,float w=3)=>ScrapHudGraphic.Line(vh,P(x,y),P(a,b),color,w*s);
        void Box(float x,float y,float w,float h)=>ScrapHudGraphic.Stroke(vh,new Rect(P(x,y),new Vector2(w,h)*s),color,2.5f*s);
        void Fill(params Vector2[] points)=>ScrapHudGraphic.Polygon(vh,points,color);
        void Ring(float radius){for(int i=0;i<24;i++){float a=i*Mathf.PI/12,b=(i+1)*Mathf.PI/12;L(Mathf.Cos(a)*radius,Mathf.Sin(a)*radius,Mathf.Cos(b)*radius,Mathf.Sin(b)*radius,2);}}
        switch(item.kind)
        {
            case ScrapItemKind.Strength:
                Box(-32,-13,27,26);Box(6,-20,29,40);L(-5,0,6,0,8);L(-23,-24,-23,-13);L(-23,13,-23,24);L(15,-29,15,-20);L(15,20,15,29);break;
            case ScrapItemKind.Speed:
                Fill(P(8,40),P(-25,-4),P(-5,-4),P(-12,-40),P(28,9),P(7,9));L(-40,20,-20,20,2);L(-43,10,-29,10,2);L(25,-18,40,-18,2);break;
            case ScrapItemKind.Capacity:
                Box(-25,-34,50,65);Box(-12,31,24,8);for(int i=0;i<3;i++)Box(-15,-23+i*17,30,10);break;
            case ScrapItemKind.Efficiency:
                Box(-26,-26,52,52);Box(-14,-14,28,28);for(int i=-16;i<=16;i+=16){L(i,26,i,38);L(i,-26,i,-38);L(26,i,38,i);L(-26,i,-38,i);}L(-7,0,-1,-7);L(-1,-7,10,8);break;
            case ScrapItemKind.AbilityCore:
                Ring(34);Ring(17);Fill(P(0,26),P(20,0),P(0,-26),P(-20,0));L(-42,0,-34,0);L(34,0,42,0);L(0,34,0,42);L(0,-34,0,-42);break;
            case ScrapItemKind.Ability:
                if(item.ability==ScrapAbility.Flashlight){Box(-35,-11,37,22);L(2,-11,17,-23);L(2,11,17,23);L(17,-23,17,23,4);L(24,-15,40,-25,2);L(24,0,44,0,2);L(24,15,40,25,2);}
                else {Box(-25,-28,18,50);L(-7,-28,30,-28,5);L(-7,-12,25,-16,5);L(10,0,10,35);L(10,35,-2,22);L(10,35,22,22);L(-36,-36,35,-36,2);}break;
        }
    }
}
