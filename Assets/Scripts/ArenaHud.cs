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
    readonly GUIContent content=new GUIContent();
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
        content.text=value;
        float needed=text.CalcSize(content).x;
        if(needed>width) text.fontSize=Mathf.Max(10,Mathf.FloorToInt(size*(width-5)/needed));
        GUI.Label(new Rect(x,y,width,height),content,text);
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
            bool scores=match.controls.Held(Bind.Scores);
            if(match.Player.Alive && !scores && Event.current.type==EventType.Repaint)
                EnemyBars(Camera.main);
            Combat(match.Player);
            if(scores) Scores(false);
        }
        else
        {
            Box(0,0,w,h,new Color(.015f,.03f,.06f,.62f));
            if(draft!=null) ControlsPanel();
            else if(match.state==ArenaMatch.State.Results) Scores(true);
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

    string T(string en,string ru) => match.Local(en,ru);

    ArenaControls draft;
    int listening=-1, consumedFrame=-1;
    KeyCode conflict;

    string ActionName(Bind action)
    {
        switch(action)
        {
            case Bind.Forward: return T("Forward","Вперёд");
            case Bind.Back: return T("Back","Назад");
            case Bind.Left: return T("Strafe left","Влево");
            case Bind.Right: return T("Strafe right","Вправо");
            case Bind.Jump: return T("Jump","Прыжок");
            case Bind.Scores: return T("Scores","Таблица счёта");
            case Bind.Fire: return T("Fire","Огонь");
            case Bind.Reload: return T("Reload","Перезарядка");
            case Bind.Buck: return T("Buck shotgun","Дробовик Buck");
            case Bind.Switch: return T("Switch weapon","Смена оружия");
            default: return action.ToString();
        }
    }

    string KeyName(KeyCode key)
    {
        if(key>=KeyCode.Alpha0 && key<=KeyCode.Alpha9) return ((int)key-(int)KeyCode.Alpha0).ToString();
        switch(key)
        {
            case KeyCode.None: return "+";
            case KeyCode.Mouse0: return T("LMB","ЛКМ");
            case KeyCode.Mouse1: return T("RMB","ПКМ");
            case KeyCode.Mouse2: return T("MMB","СКМ");
            case KeyCode.Space: return T("SPACE","ПРОБЕЛ");
            case KeyCode.UpArrow: return T("UP","ВВЕРХ");
            case KeyCode.DownArrow: return T("DOWN","ВНИЗ");
            case KeyCode.LeftArrow: return T("LEFT","ВЛЕВО");
            case KeyCode.RightArrow: return T("RIGHT","ВПРАВО");
            default: return key.ToString().ToUpperInvariant();
        }
    }

    string Key(Bind action) => KeyName(match.controls[2*(int)action]);

    void OpenControls()
    {
        GUI.FocusControl(null);
        draft=match.controls.Copy();
        listening=-1;
        conflict=KeyCode.None;
    }

    // Consume a captured press before the pause shortcut or IMGUI can handle it.
    public bool HandleControls()
    {
        if(draft==null) return false;
        if(Input.GetKeyDown(KeyCode.Escape))
        {
            if(listening<0) draft=null;
            listening=-1;
            conflict=KeyCode.None;
            consumedFrame=Time.frameCount;
        }
        else if(listening>=0)
        {
            var key=ArenaControls.ReadPress();
            if(key==KeyCode.None) return true;
            consumedFrame=Time.frameCount;
            int other=draft.UsedBy(key);
            if(other>=0 && other!=listening && conflict!=key) conflict=key;
            else if(draft.Assign(listening,key))
            {
                listening=-1;
                conflict=KeyCode.None;
            }
        }
        return true;
    }

    void ControlsPanel()
    {
        float x=cx-508,y=cy-265;
        Box(x-26,y-22,1068,574,Ink);
        Box(x-26,y-22,1068,5,Mint);
        Label(x,y,1016,51,T("CONTROLS","УПРАВЛЕНИЕ"),32,Color.white);
        string hint=T("Select a key to change it.  Esc cancels.  Mouse buttons are supported.",
            "Нажмите на клавишу для замены. Можно использовать кнопки мыши. Esc отменяет выбор.");
        if(listening>=0)
        {
            hint=ActionName((Bind)(listening/2))+T("  /  Press a key or mouse button. Esc cancels.",
                "  /  Нажмите клавишу или кнопку мыши. Esc для отмены.");
            if(conflict!=KeyCode.None)
            {
                int other=draft.UsedBy(conflict);
                hint=KeyName(conflict)+"  /  "+ActionName((Bind)(other/2));
                hint+=draft[listening]==KeyCode.None && other%2==0
                    ? T("  —  In use. Choose another key or press Esc.","  —  Клавиша занята. Выберите другую или нажмите Esc.")
                    : T("  —  Press again to swap. Esc cancels.","  —  Нажмите ещё раз для обмена. Esc для отмены.");
            }
        }
        Label(x,y+53,1016,30,hint,17,listening<0?Soft:Gold);
        bool enabled=GUI.enabled;
        GUI.enabled=enabled && listening<0 && consumedFrame!=Time.frameCount;
        for(int column=0;column<2;column++)
        {
            float left=x+column*522;
            Label(left+177,y+94,133,26,T("PRIMARY","ОСНОВНАЯ"),14,Soft);
            Label(left+318,y+94,124,26,T("ALTERNATE","ВТОРАЯ"),14,Soft);
            for(int row=0;row<(column==0?6:7);row++)
            {
                float top=y+126+row*47;
                int action=column*6+row;
                if(action==12)
                {
                    Label(left,top,175,44,T("Wheel switch","Смена колесом"),17,Soft,TextAnchor.MiddleLeft);
                    if(Button(left+177,top,317,draft.wheel?T("ON","ВКЛ"):T("OFF","ВЫКЛ"),draft.wheel))
                        draft.wheel=!draft.wheel;
                    continue;
                }
                // Keep saved key slots stable while grouping the three weapons.
                if(action==(int)Bind.Switch) action=(int)Bind.Buck;
                else if(action==(int)Bind.Buck) action=(int)Bind.Switch;
                Label(left,top,175,44,ActionName((Bind)action),17,Color.white,TextAnchor.MiddleLeft);
                int alt=action*2+1;
                for(int slot=alt-1;slot<=alt;slot++)
                {
                    bool waiting=slot==listening;
                    if(Button(left+(slot==alt?318:177),top,slot==alt?124:133,
                        waiting?"...":KeyName(draft[slot]),waiting)) listening=slot;
                }
                if(draft[alt]!=KeyCode.None && Button(left+450,top,44,"×")) draft.Assign(alt,KeyCode.None);
            }
        }
        Box(x,y+457,1016,2,Slate);
        if(Button(x,y+478,294,T("RESTORE DEFAULTS","ПО УМОЛЧАНИЮ"))) draft=new ArenaControls();
        if(Button(x+522,y+478,232,T("CANCEL","ОТМЕНА"))) draft=null;
        else if(Button(x+766,y+478,250,T("APPLY","ПРИМЕНИТЬ"),true))
        {
            match.ApplyControls(draft);
            draft=null;
        }
        GUI.enabled=enabled;
    }

    string Level(ArenaMatch.Difficulty level)
    {
        switch(level)
        {
            case ArenaMatch.Difficulty.Easy: return T("EASY","ЛЁГКАЯ");
            case ArenaMatch.Difficulty.Medium: return T("MEDIUM","СРЕДНЯЯ");
            default: return T("HARD","ВЫСОКАЯ");
        }
    }

    void Options(float x,float y)
    {
        Label(x,y,420,26,T("MOUSE SENSITIVITY","ЧУВСТВИТЕЛЬНОСТЬ МЫШИ")+"    "+match.sensitivity.ToString("0.0"),14,Soft);
        match.sensitivity=GUI.HorizontalSlider(new Rect(x,y+32,420,22),match.sensitivity,.25f,5);
        Label(x,y+57,420,26,T("VOLUME","ГРОМКОСТЬ")+"    "+Mathf.RoundToInt(AudioListener.volume*100)+"%",14,Soft);
        AudioListener.volume=GUI.HorizontalSlider(new Rect(x,y+89,420,22),AudioListener.volume,0,1);
    }

    void QuitButton(float x,float y)
    {
        if(!Button(x,y,204,T("QUIT GAME","ВЫХОД ИЗ ИГРЫ"))) return;
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying=false;
#else
        Application.Quit();
#endif
    }

    void Panel(bool menu)
    {
        if(menu)
        {
            float left=cx-440,right=cx+20,top=cy-258;
            Box(left-30,top-24,940,564,Ink);
            Box(left-30,top-24,940,5,Mint);
            Label(left,top,420,54,"ARENA  /  FPS",36,Color.white,TextAnchor.MiddleLeft);
            if(Button(right,top+5,204,"РУССКИЙ",match.Russian)) match.SetLanguage(true);
            if(Button(right+216,top+5,204,"ENGLISH",!match.Russian)) match.SetLanguage(false);
            Box(left,top+72,880,2,Slate);

            Label(left,top+92,420,26,T("CALLSIGN","ПОЗЫВНОЙ"),14,Soft);
            match.nickname=GUI.TextField(new Rect(left,top+121,420,44),match.nickname,16,input);
            Label(left,top+184,420,26,T("MAP","КАРТА"),14,Soft);
            if(Button(left,top+213,204,T("COURTYARD","ДВОР"),!match.Industrial)) match.SelectMap(false);
            if(Button(left+216,top+213,204,T("FOUNDRY","ЛИТЕЙНАЯ"),match.Industrial)) match.SelectMap(true);
            Label(left,top+276,420,26,T("MATCH TIME","ВРЕМЯ МАТЧА"),14,Soft);
            for(int i=1;i<=3;i++)
                if(Button(left+(i-1)*144,top+305,132,i*5+T(" MIN"," МИН"),match.minutes==i*5)) match.minutes=i*5;

            Label(right,top+92,420,26,T("BOT COUNT","КОЛИЧЕСТВО БОТОВ"),14,Soft);
            for(int i=1;i<=ArenaMatch.MaxBots;i++)
                if(Button(right+(i-1)*42,top+121,40,i.ToString(),match.botCount==i)) match.botCount=i;
            Label(right,top+184,420,26,T("BOT DIFFICULTY","СЛОЖНОСТЬ БОТОВ"),14,Soft);
            for(int i=0;i<3;i++)
            {
                var level=(ArenaMatch.Difficulty)i;
                if(Button(right+i*144,top+213,132,Level(level),match.difficulty==level))
                    match.difficulty=level;
            }
            Options(right,top+276);
            Box(left,top+403,880,2,Slate);
            Label(left,top+357,420,34,T("FREE FOR ALL    /    FIGHTERS  ","КАЖДЫЙ ЗА СЕБЯ    /    БОЙЦОВ  ")+(match.botCount+1),15,Soft);
            QuitButton(left,top+434);
            if(Button(left+216,top+434,204,T("CONTROLS","УПРАВЛЕНИЕ"))) OpenControls();
            if(Button(right,top+434,420,T("PLAY","ИГРАТЬ"),true))
            {
                GUI.FocusControl(null);
                match.Begin();
            }
            return;
        }
        float x=cx-210,y=cy-216;
        Box(x-30,y-20,480,472,Ink);
        Box(x-30,y-20,480,5,Mint);
        Label(x,y,420,65,T("PAUSED","ПАУЗА"),40,Color.white);
        if(Button(x,y+100,420,T("CONTROLS","УПРАВЛЕНИЕ"))) OpenControls();
        if(Button(x,y+168,204,T("MAIN MENU","ГЛАВНОЕ МЕНЮ"))) { match.Menu(); return; }
        QuitButton(x+216,y+168);
        Options(x,y+235);
        if(Button(x,y+375,420,T("RESUME","ПРОДОЛЖИТЬ"),true)) match.Pause(false);
    }

    void Combat(Fighter p)
    {
        int seconds=Mathf.CeilToInt(match.remaining);
        Box(cx-74,18,148,60,Ink);
        Label(cx-74,18,148,60,$"{seconds/60:00}:{seconds%60:00}",34,seconds<=30?Red:Color.white);
        Box(24,22,222,42,Ink);
        Label(24,22,222,42,T("K","У")+"  "+p.kills+T("     D","     С")+"  "+p.deaths+"     /     "+Key(Bind.Scores),17,Soft);
        if(match.feedUntil>Time.time)
            Label(w-540,20,510,40,match.feed,17,Color.white,TextAnchor.MiddleRight);
        if(!p.Alive)
        {
            Box(cx-240,cy-67,480,134,Ink);
            Label(cx-230,cy-57,460,44,match.killer,21,Red);
            Label(cx-230,cy-10,460,62,T("RESPAWN IN  ","ВОЗРОЖДЕНИЕ ЧЕРЕЗ  ")+Mathf.Max(1,Mathf.CeilToInt(p.respawnAt-Time.time)),29,Color.white);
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
        Label(182,y+5,175,50,p.hp<=30?T("LOW HEALTH","МАЛО ЗДОРОВЬЯ"):T("HP  /  100","ОЗ  /  100"),17,hp,TextAnchor.MiddleRight);
        Box(48,y+65,310,16,Slate);
        float trail=Mathf.Lerp(p.previousHp,p.hp,Mathf.InverseLerp(.2f,.7f,since));
        if(trail>p.hp) Box(48,y+65,3.1f*trail,16,Color.white);
        if(p.hp>0) Box(48,y+65,3.1f*p.hp,16,hp);
        for(int i=1;i<10;i++) Box(48+31*i-1,y+65,2,16,Ink);

        y-=26;
        int count=p.Loaded;
        int low=p.gun==Gun.Rivet ? 6 : 1;
        Color accent=p.gun==Gun.Buck ? Red : p.gun==Gun.Arc ? Ice : Gold;
        string Caption(Gun g) => g==Gun.Buck ? Key(Bind.Buck)+"   BUCK" :
            g==Gun.Arc ? Key(Bind.Arc)+"   ARC" : Key(Bind.Rivet)+"   RIVET";
        Box(w-296,y,272,124,Ink);
        Box(w-29,y,5,124,accent);
        Label(w-277,y+8,110,48,Caption(p.gun),20,accent,TextAnchor.MiddleLeft);
        Label(w-175,y,61,60,count.ToString(),40,count<=low?Red:Color.white,TextAnchor.MiddleRight);
        Label(w-111,y+9,68,48,"/ "+p.Reserve,21,Soft,TextAnchor.MiddleRight);
        float row=y+55;
        for(int i=0;i<3;i++)
        {
            var g=(Gun)i;
            if(g==p.gun) continue;
            Label(w-276,row,103,30,Caption(g),16,Soft,TextAnchor.MiddleLeft);
            Label(w-172,row,126,30,$"{p.Magazine(g)} / {p.Total(g)-p.Magazine(g)}",19,Soft,TextAnchor.MiddleRight);
            row+=29;
        }
        if(p.Reloading)
        {
            Box(w-296,y-44,272,42,Ink);
            Label(w-294,y-43,268,34,T("RELOADING","ПЕРЕЗАРЯДКА")+$"    {p.ReloadLeft:0.0}"+T(" s"," с"),16,accent);
            Box(w-296,y-7,272,5,Slate);
            Box(w-296,y-7,272*p.ReloadProgress,5,accent);
        }
        else if(count<=low && p.Reserve>0)
        {
            Box(w-296,y-39,272,37,Ink);
            Label(w-296,y-39,272,37,"[ "+Key(Bind.Reload)+" ]"+T("   RELOAD","   ПЕРЕЗАРЯДИТЬ"),17,Gold);
        }

        int gap=p.gun==Gun.Buck ? 22 : 9;
        var cross=Time.time-p.hitAt<.15f ? Gold : Color.white;
        for(int i=-1;i<=1;i+=2)
        {
            Box(cx+i*gap-4,cy-2,9,4,Ink); Box(cx-2,cy+i*gap-4,4,9,Ink);
            Box(cx+i*gap-3,cy-1,7,2,cross); Box(cx-1,cy+i*gap-3,2,7,cross);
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
        string message=health?T("MEDKIT","АПТЕЧКА"):T("OUT OF AMMO","НЕТ ПАТРОНОВ");
        if(best)
        {
            var dir=p.transform.InverseTransformPoint(best.transform.position);
            string way=dir.z < -Mathf.Abs(dir.x) ? T("BEHIND","СЗАДИ") : Mathf.Abs(dir.x)<dir.z*.4f ? T("AHEAD","ВПЕРЕДИ") : dir.x<0?T("LEFT","СЛЕВА"):T("RIGHT","СПРАВА");
            message+="    /    "+way+"   "+Mathf.CeilToInt(range)+T(" M"," М");
        }
        else message+=T("    /    WAIT FOR RESUPPLY","    /    ЖДИТЕ ПОПОЛНЕНИЯ");
        Box(cx-190,h-85,380,42,Ink);
        Label(cx-190,h-85,380,42,message,17,health?Mint:Gold);
    }

    void Scores(bool end)
    {
        var rows=match.fighters.OrderByDescending(f=>f.kills).ThenBy(f=>f.deaths).ToArray();
        float step=Mathf.Min(48,440f/rows.Length);
        float footer=120+step*rows.Length;
        float x=cx-292,y=cy-(footer+44)/2;
        Box(x-26,y-25,636,footer+94,Ink);
        Box(x-26,y-25,636,5,Mint);
        string title=rows[0].kills==rows[1].kills?T("DRAW","НИЧЬЯ"):T("WINNER   /   ","ПОБЕДИТЕЛЬ   /   ")+rows[0].name;
        Label(x,y,584,54,end?title:T("SCOREBOARD","ТАБЛИЦА СЧЁТА"),30,Color.white);
        Label(x+20,y+65,280,30,T("FIGHTER","БОЕЦ"),15,Soft,TextAnchor.MiddleLeft);
        Label(x+330,y+65,110,30,T("KILLS","УБИЙСТВА"),15,Soft);
        Label(x+450,y+65,110,30,T("DEATHS","СМЕРТИ"),15,Soft);
        for(int i=0;i<rows.Length;i++)
        {
            var f=rows[i];
            float top=y+101+step*i;
            bool mine=f==match.Player;
            Box(x,top,584,step-4,mine?Mint:Slate);
            var color=mine?Ink:Color.white;
            Label(x+20,top,300,step-4,(i+1)+"     "+f.name,19,color,TextAnchor.MiddleLeft);
            Label(x+330,top,110,step-4,f.kills.ToString(),20,color);
            Label(x+450,top,110,step-4,f.deaths.ToString(),20,color);
        }
        if(end)
        {
            if(Button(x,y+footer,281,T("PLAY AGAIN","ИГРАТЬ ЕЩЁ"),true)) match.Begin();
            else if(Button(x+303,y+footer,281,T("MAIN MENU","ГЛАВНОЕ МЕНЮ"))) match.Menu();
        }
        else Label(x,y+footer,584,44,T("MATCH IN PROGRESS","ИДЁТ МАТЧ"),15,Soft);
    }
}
