using UnityEngine;
using System.Linq;

public class ArenaHud : MonoBehaviour
{
    public ArenaMatch match;
    static readonly Color Ink=new Color(.025f,.045f,.075f,.92f);
    static readonly Color Slate=new Color(.13f,.19f,.24f,.97f);
    static readonly Color Mint=new Color(.28f,1,.75f);
    static readonly Color Ice=new Color(.35f,.86f,1);
    static readonly Color Gold=new Color(1,.73f,.25f);
    static readonly Color Red=new Color(1,.29f,.27f);
    static readonly Color Soft=new Color(.73f,.81f,.86f);
    GUIStyle text, input;
    float w,h,cx,cy;

    void Box(float x,float y,float width,float height,Color color)
    {
        GUI.color=color;
        GUI.DrawTexture(new Rect(x,y,width,height),Texture2D.whiteTexture);
        GUI.color=Color.white;
    }
    void Label(float x,float y,float width,float height,string value,int size,Color color,
        TextAnchor anchor=TextAnchor.MiddleCenter)
    {
        text.fontSize=size;
        text.alignment=anchor;
        text.normal.textColor=color;
        GUI.Label(new Rect(x,y,width,height),value,text);
    }
    bool Button(float x,float y,float width,string title,bool primary=false)
    {
        var rect=new Rect(x,y,width,44);
        var hover=rect.Contains(Event.current.mousePosition);
        Box(x,y,width,44,hover ? Color.white : primary ? Mint : Slate);
        Label(x,y,width,44,title,17,primary || hover ? Ink : Color.white);
        return GUI.Button(rect,GUIContent.none,GUIStyle.none);
    }

    void OnGUI()
    {
        if(!match || Screen.width==0 || Screen.height==0) return;
        if(text==null)
        {
            text=new GUIStyle(GUI.skin.label){fontStyle=FontStyle.Bold,richText=false,wordWrap=false,clipping=TextClipping.Clip};
            input=new GUIStyle(GUI.skin.textField){fontSize=19,alignment=TextAnchor.MiddleCenter,richText=false};
        }
        float scale=Mathf.Min(Screen.width/1280f,Screen.height/720f);
        w=Screen.width/scale; h=Screen.height/scale; cx=w/2; cy=h/2;
        var old=GUI.matrix;
        GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
        if(match.Running)
        {
            if(match.Player.Alive && !Input.GetKey(KeyCode.Tab) && Event.current.type==EventType.Repaint)
                EnemyBars(Camera.main);
            Combat(match.Player);
            if(Input.GetKey(KeyCode.Tab)) Scores(false);
        }
        else
        {
            Box(0,0,w,h,new Color(.015f,.03f,.06f,.62f));
            if(match.state==ArenaMatch.State.Results) Scores(true);
            else Panel(match.state==ArenaMatch.State.Menu);
        }
        GUI.matrix=old;
    }

    public static bool Visible(Camera camera,Fighter bot,out Vector3 point)
    {
        point=Vector3.zero;
        if(!bot.Alive || !bot.agent) return false;
        var anchor=bot.Eye+Vector3.up*.51f;
        point=camera.WorldToViewportPoint(anchor);
        if(point.z<=0 || point.x<=0 || point.x>=1 || point.y<=0 || point.y>=1) return false;
        var eye=camera.transform.position;
        return Physics.Linecast(eye,bot.Eye,out var hit) && hit.collider.gameObject==bot.gameObject
            && !Physics.Linecast(eye,anchor,out _);
    }

    void EnemyBars(Camera camera)
    {
        foreach(var bot in match.fighters)
        {
            if(!Visible(camera,bot,out var point)) continue;
            float width=Mathf.Clamp(1100/point.z,42,92);
            float x=Mathf.Round(point.x*w-width*.5f);
            float y=Mathf.Round((1-point.y)*h);
            Box(x-2,y-2,width+4,10,Ink);
            Box(x,y,width,6,Slate);
            Box(x,y,width*bot.hp/100f,6,bot.hp<=30 ? Red : Gold);
        }
    }

    void Panel(bool menu)
    {
        float extra=menu ? 88 : 0;
        float x=cx-210,y=cy-233-extra/2;
        Box(x-30,y-20,480,506+extra,Ink);
        Box(x-30,y-20,480,5,Mint);
        Label(x,y,420,65,menu?"ARENA  /  FPS":"PAUSED",40,Color.white);
        if(menu)
        {
            Label(x,y+72,420,26,"CALLSIGN",14,Soft);
            match.nickname=GUI.TextField(new Rect(x,y+102,420,40),match.nickname,16,input);
            Label(x,y+154,420,26,"MATCH TIME",14,Soft);
            for(int i=1;i<=3;i++)
                if(Button(x+(i-1)*144,y+185,132,i*5+" MIN",match.minutes==i*5)) match.minutes=i*5;
            Label(x,y+245,420,26,"BOT DIFFICULTY",14,Soft);
            for(int i=0;i<3;i++)
            {
                var level=(ArenaMatch.Difficulty)i;
                if(Button(x+i*144,y+273,132,level.ToString().ToUpperInvariant(),match.difficulty==level))
                    match.difficulty=level;
            }
            y+=extra;
        }
        else
        {
            Label(x,y+77,420,36,"WASD   Move      SPACE   Jump      TAB   Scores",16,Soft);
            Label(x,y+112,420,36,"LMB   Fire     R   Reload     1 / 2   or   Wheel   Switch",15,Soft);
            if(Button(x,y+185,420,"MAIN MENU")) { match.Menu(); return; }
        }
        Label(x,y+245,420,26,"MOUSE SENSITIVITY    "+match.sensitivity.ToString("0.0"),14,Soft);
        match.sensitivity=GUI.HorizontalSlider(new Rect(x,y+282,420,22),match.sensitivity,.25f,5);
        Label(x,y+302,420,26,"VOLUME    "+Mathf.RoundToInt(AudioListener.volume*100)+"%",14,Soft);
        AudioListener.volume=GUI.HorizontalSlider(new Rect(x,y+337,420,22),AudioListener.volume,0,1);
        if(Button(x,y+375,420,menu?"PLAY":"RESUME",true))
        {
            GUI.FocusControl(null);
            if(menu) match.Begin(); else match.Pause(false);
        }
        Label(x,y+432,420,28,"FREE FOR ALL     /     6 FIGHTERS     /     "+match.difficulty.ToString().ToUpperInvariant(),14,Soft);
    }

    void Combat(Fighter p)
    {
        int seconds=Mathf.CeilToInt(match.remaining);
        Box(cx-74,18,148,60,Ink);
        Label(cx-74,18,148,60,$"{seconds/60:00}:{seconds%60:00}",34,seconds<=30?Red:Color.white);
        Box(24,22,222,42,Ink);
        Label(24,22,222,42,$"K  {p.kills}     D  {p.deaths}     /     TAB",17,Soft);
        if(match.feedUntil>Time.time)
            Label(w-540,20,510,40,match.feed,17,Color.white,TextAnchor.MiddleRight);
        if(!p.Alive)
        {
            Box(cx-240,cy-67,480,134,Ink);
            Label(cx-230,cy-57,460,44,match.killer,21,Red);
            Label(cx-230,cy-10,460,62,"RESPAWN IN  "+Mathf.Max(1,Mathf.CeilToInt(p.respawnAt-Time.time)),29,Color.white);
            return;
        }
        float since=Time.time-p.hurtAt;
        if(since<.35f)
        {
            var edge=new Color(1,.12f,.09f,.8f*(1-since/.35f));
            Box(0,0,w,8,edge); Box(0,h-8,w,8,edge);
            Box(0,0,8,h,edge); Box(w-8,0,8,h,edge);
        }

        float y=h-123;
        Color hp=p.hp<=30?Red:p.hp<=55?Gold:Mint;
        Box(24,y,354,98,Ink);
        Box(24,y,5,98,hp);
        Box(48,y+28,28,8,hp); Box(58,y+18,8,28,hp);
        Label(86,y+1,113,60,p.hp.ToString(),45,Color.white,TextAnchor.MiddleLeft);
        Label(182,y+5,175,50,p.hp<=30?"LOW HEALTH":"HP  /  100",17,hp,TextAnchor.MiddleRight);
        Box(48,y+65,310,16,Slate);
        float trail=Mathf.Lerp(p.previousHp,p.hp,Mathf.InverseLerp(.2f,.7f,since));
        if(trail>p.hp) Box(48,y+65,3.1f*trail,16,Color.white);
        if(p.hp>0) Box(48,y+65,3.1f*p.hp,16,hp);
        for(int i=1;i<10;i++) Box(48+31*i-1,y+65,2,16,Ink);

        bool arc=p.usePlasma;
        int count=p.Loaded;
        Color accent=arc?Ice:Gold;
        Box(w-296,y,272,98,Ink);
        Box(w-29,y,5,98,accent);
        Label(w-277,y+8,120,48,arc?"02   ARC":"01   RIVET",20,accent,TextAnchor.MiddleLeft);
        Label(w-175,y,61,60,count.ToString(),40,count<=(arc?1:6)?Red:Color.white,TextAnchor.MiddleRight);
        Label(w-111,y+9,68,48,"/ "+p.Reserve,21,Soft,TextAnchor.MiddleRight);
        Label(w-276,y+56,229,32,arc?"1     RIVET":"2     ARC",16,Soft,TextAnchor.MiddleLeft);
        Label(w-172,y+56,126,32,$"{p.OtherLoaded} / {p.OtherReserve}",19,Soft,TextAnchor.MiddleRight);
        if(p.Reloading)
        {
            Box(w-296,y-44,272,42,Ink);
            Label(w-294,y-43,268,34,$"RELOADING    {p.ReloadLeft:0.0} s",16,accent);
            Box(w-296,y-7,272,5,Slate);
            Box(w-296,y-7,272*p.ReloadProgress,5,accent);
        }
        else if(count<=(arc?1:6) && p.Reserve>0)
        {
            Box(w-296,y-39,272,37,Ink);
            Label(w-296,y-39,272,37,"[ R ]   RELOAD",17,Gold);
        }

        var cross=Time.time-p.hitAt<.15f ? Gold : Color.white;
        for(int i=-1;i<=1;i+=2)
        {
            Box(cx+i*9-4,cy-2,9,4,Ink); Box(cx-2,cy+i*9-4,4,9,Ink);
            Box(cx+i*9-3,cy-1,7,2,cross); Box(cx-1,cy+i*9-3,2,7,cross);
        }
        if(p.Empty) Hint(p,false);
        else if(p.hp<=30) Hint(p,true);
        if(match.noticeUntil>Time.time)
            Label(cx-180,cy+48,360,36,match.notice,21,Mint);
    }

    void Hint(Fighter p,bool health)
    {
        Supply best=null;
        float range=float.MaxValue;
        foreach(var item in match.items)
        {
            if(!item.Available || (item.kind==Supply.Kind.Health)!=health) continue;
            float d=Vector3.Distance(p.transform.position,item.transform.position);
            if(d<range) { best=item; range=d; }
        }
        string message=health?"MEDKIT":"OUT OF AMMO";
        if(best)
        {
            var dir=p.transform.InverseTransformPoint(best.transform.position);
            string way=dir.z < -Mathf.Abs(dir.x) ? "BEHIND" : Mathf.Abs(dir.x)<dir.z*.4f ? "AHEAD" : dir.x<0?"LEFT":"RIGHT";
            message+="    /    "+way+"   "+Mathf.CeilToInt(range)+" M";
        }
        else message+="    /    WAIT FOR RESUPPLY";
        Box(cx-190,h-85,380,42,Ink);
        Label(cx-190,h-85,380,42,message,17,health?Mint:Gold);
    }

    void Scores(bool end)
    {
        var rows=match.fighters.OrderByDescending(f=>f.kills).ThenBy(f=>f.deaths).ToArray();
        float x=cx-292,y=cy-226;
        Box(x-26,y-25,636,502,Ink);
        Box(x-26,y-25,636,5,Mint);
        string title=rows[0].kills==rows[1].kills?"DRAW":"WINNER   /   "+rows[0].name;
        Label(x,y,584,54,end?title:"SCOREBOARD",30,Color.white);
        Label(x+20,y+65,280,30,"FIGHTER",15,Soft,TextAnchor.MiddleLeft);
        Label(x+330,y+65,110,30,"KILLS",15,Soft);
        Label(x+450,y+65,110,30,"DEATHS",15,Soft);
        for(int i=0;i<rows.Length;i++)
        {
            var f=rows[i];
            float top=y+101+48*i;
            bool mine=f==match.Player;
            Box(x,top,584,44,mine?Mint:Slate);
            var color=mine?Ink:Color.white;
            Label(x+20,top,300,44,(i+1)+"     "+f.name,19,color,TextAnchor.MiddleLeft);
            Label(x+330,top,110,44,f.kills.ToString(),20,color);
            Label(x+450,top,110,44,f.deaths.ToString(),20,color);
        }
        if(end)
        {
            if(Button(x,y+408,281,"PLAY AGAIN",true)) match.Begin();
            else if(Button(x+303,y+408,281,"MAIN MENU")) match.Menu();
        }
        else Label(x,y+408,584,44,"MATCH IN PROGRESS",15,Soft);
    }
}
