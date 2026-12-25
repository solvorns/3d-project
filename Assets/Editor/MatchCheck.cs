using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class MatchCheck
{
    const string Key="Arena.FullMatch";
    static ArenaMatch m;
    static int phase;
    static float at;
    static double deadline;
    static int tier, lastFrame;
    static float firstShot;
    static readonly int[] shots = new int[3];

    // Same line of sight, distance and stationary target for each difficulty.
    static void CheckDifficulty()
    {
        if(lastFrame==Time.frameCount) return;
        lastFrame=Time.frameCount;
        if(phase==0)
        {
            if(tier==0) Check(m.difficulty==ArenaMatch.Difficulty.Medium,"default Medium");
            m.difficulty=(ArenaMatch.Difficulty)tier;
            m.Begin();
            m.enabled=false;
            foreach(var other in m.fighters.Skip(2)) other.gameObject.SetActive(false);
            var bot=m.fighters[1];
            bot.agent.isStopped=true;
            bot.transform.rotation=Quaternion.LookRotation(m.Player.Eye-bot.Eye);
            Physics.SyncTransforms();
            firstShot=-1;
            at=Time.time;
            phase=-1;
        }
        var enemy=m.fighters[1];
        m.Player.hp=100;
        enemy.brain.Think();
        float elapsed=Time.time-at;
        if(firstShot<0 && enemy.bullets<60) firstShot=elapsed;
        if(elapsed<4) return;
        if(!m.Player.Alive) throw new Exception("Test target died");
        shots[tier]=60-enemy.bullets;
        float expected=new[]{1.05f,.65f,.35f}[tier];
        Debug.Log($"Difficulty {m.difficulty}: first shot {firstShot:F3}s, shots {shots[tier]}");
        Check(firstShot>=expected-.01f && firstShot<expected+.4f,"reaction "+m.difficulty);
        m.Menu();
        phase=0;
        if(++tier==3)
        {
            Check(shots[0]<shots[1] && shots[1]<shots[2],"increasing fire pressure");
            m.difficulty=ArenaMatch.Difficulty.Medium;
        }
    }
    static MatchCheck()
    {
        if(SessionState.GetBool(Key,false))
        {
            deadline=EditorApplication.timeSinceStartup+100;
            EditorApplication.update+=Tick;
        }
    }

    public static void Run()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Arena.unity");
        ArenaSetup.Check();
        SessionState.SetBool(Key,true);
        EditorApplication.EnterPlaymode();
    }
    static void Check(bool success,string label)
    {
        if(!success) throw new Exception(label);
        Debug.Log("PASS: "+label);
    }
    static void Tick()
    {
        try
        {
            if(EditorApplication.timeSinceStartup>deadline) throw new Exception("Timeout at phase "+phase);
            if(!Application.isPlaying || !EditorApplication.isPlaying) return;
            if(!m) m=UnityEngine.Object.FindObjectOfType<ArenaMatch>();
            if(!m || !UnityEngine.Object.FindObjectOfType<ArenaHud>()) return;
            if(tier<3) { CheckDifficulty(); return; }
            if(phase==0)
            {
                m.minutes=1;
                m.Begin();
                // Isolate scripted damage and pickups from bot fire until the live match starts.
                m.enabled=false;
                Check(m.fighters.Count==6 && m.items.Count==7,"six fighters, seven pickups");
                var f=m.Player;
                f.Reload();
                Check(!f.Reloading && f.Loaded==30 && f.Reserve==30 && f.OtherLoaded==4 && f.OtherReserve==4,"full magazines");
                f.Fire(Vector3.up);
                f.Reload();
                Check(f.Reloading && f.Loaded==29 && f.Reserve==30,"manual reload started");
                f.weapon.Select(true);
                f.SyncWeapon();
                Check(!f.Reloading && f.OtherLoaded==29 && f.OtherReserve==30,"switch cancels reload");
                f.weapon.Select(false);
                f.SyncWeapon();
                f.Reload();
                at=Time.time;
                phase=10;
                return;
            }
            if(phase==10 && Time.time-at>.3f)
            {
                var f=m.Player;
                f.Fire(Vector3.up);
                Check(f.Reloading && f.Loaded==29 && f.bullets==59,"fire blocked while reloading");
                m.Pause(true);
                at=Time.time;
                phase=11;
                return;
            }
            if(phase==11)
            {
                Check(m.Player.Reloading && Time.time==at,"reload paused");
                m.Pause(false);
                phase=12;
                return;
            }
            if(phase==12)
            {
                var f=m.Player;
                f.SyncWeapon();
                if(f.Reloading) return;
                Check(f.Loaded==30 && f.Reserve==29 && f.bullets==59,"partial reload preserves ammo");
                f.cells=1;
                f.weapon.Select(true);
                f.SyncWeapon();
                f.cells=3;
                f.Fire(Vector3.up);
                Check(f.Reloading && f.Loaded==0 && f.Reserve==2,"automatic Arc reload");
                phase=13;
                return;
            }
            if(phase==13)
            {
                var current=m.Player;
                current.SyncWeapon();
                if(current.Reloading) return;
                Check(current.Loaded==2 && current.Reserve==0,"load remaining Arc reserve");
                m.Begin();
                var f=m.Player;
                f.bullets=1; f.cells=1;
                f.Fire(Vector3.up);
                Check(f.bullets==0 && f.usePlasma,"auto switch to Arc");
                f.Damage(m.fighters[1],75);
                at=Time.time;
                phase=1;
                return;
            }
            var p=m.Player;
            if(phase==1 && Time.time-at>.21f)
            {
                p.Fire(Vector3.up);
                Check(p.Empty,"both weapons empty");
                phase++;
            }
            else if(phase==2 && Time.time-at>1.1f)
            {
                var other=m.fighters[1];
                var before=other.hp;
                p.Fire((other.Eye-p.Eye).normalized);
                Check(p.Empty && before==other.hp,"no attack when empty");
                foreach(var kind in new[]{Supply.Kind.Health,Supply.Kind.Bullets})
                {
                    var item=m.items.First(s=>s.kind==kind);
                    var pos=item.transform.position;
                    item.transform.position=p.transform.position;
                    item.Tick(m.fighters);
                    item.transform.position=pos;
                    Check(!item.Available,"collected "+kind);
                }
                Check(p.hp==60 && p.bullets==30 && !p.usePlasma,"heal and recover weapon");
                Check(p.Reloading && p.Reserve==30,"pickup starts reload");
                p.Damage(other,100);
                p.Damage(other,100);
                Check(!p.Reloading,"death cancels reload");
                Check(p.deaths==1 && other.kills==1 && m.items.Count==8,"single kill and drop");
                m.Pause(true);
                at=Time.time;
                phase++;
            }
            else if(phase==3)
            {
                Check(!m.Running && Time.timeScale==0 && Time.time==at,"pause");
                m.Pause(false);
                m.enabled=true;
                Time.timeScale=4;
                phase++;
            }
            else if(phase==4 && (p.Alive || Time.time-at>5))
            {
                Debug.Log($"Respawn: alive={p.Alive}, elapsed={Time.time-at}, ammo={p.bullets}/{p.cells}");
                Check(p.Alive && Time.time-at>=2.99f && p.bullets==60 && p.cells==8,"respawn with both weapons");
                phase++;
            }
            else if(phase==5 && m.state==ArenaMatch.State.Results)
            {
                Check(m.fighters.Skip(1).Sum(f=>f.deaths)>0,"bots fought each other");
                int sum=m.fighters.Sum(f=>f.kills);
                p.Damage(m.fighters[1],100);
                Check(m.fighters.Sum(f=>f.kills)==sum && Time.timeScale==0,"results frozen");
                m.minutes=10;
                m.Begin();
                Check(m.remaining==600 && m.fighters.All(f=>f.kills==0 && f.deaths==0 && f.hp==100)
                    && m.items.Count==7 && !UnityEngine.Object.FindObjectOfType<PlasmaBolt>(),"clean replay");
                Check(m.difficulty==ArenaMatch.Difficulty.Medium,"difficulty preserved on replay");
                m.Menu();
                Check(m.fighters.Count==0 && m.state==ArenaMatch.State.Menu,"return to menu");
                Finish(0);
            }
        }
        catch(Exception ex) { Debug.LogException(ex); Finish(1); }
    }

    static void Finish(int code)
    {
        SessionState.SetBool(Key,false);
        EditorApplication.update-=Tick;
        EditorApplication.Exit(code);
    }
}
