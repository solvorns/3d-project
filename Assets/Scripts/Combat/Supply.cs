using System.Collections.Generic;
using UnityEngine;

public class Supply : MonoBehaviour
{
    public enum Kind { Health, Bullets, Plasma, Drop, Shells }
    public Kind kind;
    public bool Available => Time.time>=ready && Time.time<expires;
    float ready, expires;
    Transform icon;
    public void Setup(Kind type, Vector3 position)
    {
        kind=type;
        transform.position=position;
        expires=type==Kind.Drop ? Time.time+20 : float.PositiveInfinity;
        icon=new GameObject("Marker").transform;
        icon.SetParent(transform,false);
        void Block(string material,float x,float y,float w,float h,float depth)
        {
            var obj=GameObject.CreatePrimitive(PrimitiveType.Cube);
            obj.GetComponent<Collider>().enabled=false;
            obj.transform.SetParent(icon,false);
            obj.transform.localPosition=new Vector3(x,y,0);
            obj.transform.localScale=new Vector3(w,h,depth);
            obj.GetComponent<Renderer>().sharedMaterial=Resources.Load<Material>("Materials/"+material);
        }
        if(type==Kind.Health)
        {
            Block("Jade",0,0,.8f,.8f,.45f);
            Block("Ceramic",0,0,.56f,.17f,.49f);
            Block("Ceramic",0,0,.17f,.56f,.5f);
        }
        else if(type==Kind.Shells)
        {
            Block("Carbon",0,-.21f,.66f,.12f,.36f);
            for(int i=-1;i<=1;i++)
            {
                Block("Vermilion",i*.2f,.09f,.16f,.34f,.18f);
                Block("Brass",i*.2f,-.1f,.18f,.12f,.2f);
                Block("Amber",i*.2f,.26f,.13f,.025f,.14f);
            }
        }
        else
        {
            Block("Carbon",0,-.17f,.75f,.39f,.48f);
            for(int i=-1;i<=1;i++)
                Block(type==Kind.Plasma || (type==Kind.Drop && i==0) ? "Ion":"Amber",i*.21f,.1f,.14f,.46f,.28f);
        }
    }

    public bool Useful(Fighter f)
    {
        if(!Available) return false;
        switch(kind)
        {
            case Kind.Health: return f.hp<100;
            case Kind.Bullets: return f.bullets<150;
            case Kind.Plasma: return f.cells<20;
            case Kind.Shells: return f.shells<24;
            default: return f.bullets<150 || f.cells<20 || f.shells<24;
        }
    }

    public bool Tick(List<Fighter> fighters)
    {
        if(Time.time>=expires) return true;
        if(!Available) return false;
        icon.gameObject.SetActive(true);
        icon.localPosition=Vector3.up*(.68f+.085f*Mathf.Sin(Time.time*3));
        icon.localRotation=Quaternion.Euler(0,Time.time*65,0);
        foreach(var f in fighters)
        {
            if(!f.Alive || !Useful(f) || (transform.position-f.transform.position).sqrMagnitude>2.25f) continue;
            int hp=f.hp, ammo=f.bullets, cells=f.cells, shells=f.shells;
            if(kind==Kind.Health) { f.hp=Mathf.Min(100,hp+35); f.healedAt=Time.time; }
            if(kind==Kind.Bullets || kind==Kind.Drop) f.bullets=Mathf.Min(150,ammo+(kind==Kind.Drop?15:30));
            if(kind==Kind.Plasma || kind==Kind.Drop) f.cells=Mathf.Min(20,cells+(kind==Kind.Drop?2:4));
            if(kind==Kind.Shells || kind==Kind.Drop) f.shells=Mathf.Min(24,shells+(kind==Kind.Drop?2:6));
            f.SyncWeapon();
            if(f.weapon)
            {
                f.match.cues.Collect(f);
                f.match.notice = hp!=f.hp ? "+"+(f.hp-hp)+f.match.Local(" HP"," ЗДОРОВЬЯ") :
                    ((ammo!=f.bullets ? "+"+(f.bullets-ammo)+" RIVET   ":"")+
                     (cells!=f.cells ? "+"+(f.cells-cells)+" ARC   ":"")+
                     (shells!=f.shells ? "+"+(f.shells-shells)+" BUCK":"")).Trim();
                f.match.noticeUntil=Time.time+1.6f;
            }
            icon.gameObject.SetActive(false);
            ready=Time.time+15;
            return kind==Kind.Drop;
        }
        return false;
    }
}
