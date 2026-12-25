using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public class ArenaMatch : MonoBehaviour
{
    public enum State { Menu, Playing, Paused, Results }
    public enum Difficulty { Easy, Medium, Hard }
    public Difficulty difficulty = Difficulty.Medium;
    public State state { get; private set; }
    public bool Running => state == State.Playing;
    public Transform[] spawnPoints;
    [Range(1,15)] public int minutes = 10;
    [Range(.25f,5)] public float sensitivity = 2;
    public float remaining { get; private set; }
    public static Material Tracer { get; private set; }
    public readonly List<Fighter> fighters = new List<Fighter>();
    public readonly List<Supply> items = new List<Supply>();
    public Fighter Player => fighters[0];
    public string nickname = "Player";
    public string notice, feed, killer;
    public float noticeUntil, feedUntil;
    Transform view;
    GameObject round;
    public ArenaAudio cues { get; private set; }

    void Start()
    {
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(.61f,.66f,.76f);
        Tracer = new Material(Resources.Load<Material>("Armory/Amber"));
        view = Camera.main.transform;
        Camera.main.nearClipPlane = .025f;
        cues = gameObject.AddComponent<ArenaAudio>();
        var hud = gameObject.AddComponent<ArenaHud>();
        hud.match = this;
        Menu();
    }

    void Change(State next)
    {
        state = next;
        Time.timeScale = Running ? 1 : 0;
        Cursor.lockState = Running ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !Running;
        AudioListener.pause = !Running;
    }

    public void Menu()
    {
        Change(State.Menu);
        Clear();
        view.SetPositionAndRotation(new Vector3(0,10,-27),Quaternion.Euler(18,0,0));
    }

    void Clear()
    {
        if (fighters.Count>0)
        {
            Player.weapon.gameObject.SetActive(false);
            Destroy(Player.weapon.gameObject);
        }
        if (round) { round.SetActive(false); Destroy(round); }
        fighters.Clear();
        items.Clear();
    }

    public void Begin()
    {
        Clear();
        round = new GameObject("Round");
        Change(State.Playing);
        remaining = minutes*60;
        feedUntil = noticeUntil = 0;
        nickname = string.IsNullOrWhiteSpace(nickname) ? "Player" : nickname.Trim();
        string[] names = {nickname,"Bolt","Rust","Coil","Ash","Volt"};
        int[] starts = {0,4,2,6,1,7};
        for(int i=0;i<names.Length;i++)
        {
            var obj = new GameObject(names[i]);
            obj.transform.SetParent(round.transform);
            obj.SetActive(false);
            var f = obj.AddComponent<Fighter>();
            f.match = this;
            f.sound=obj.AddComponent<AudioSource>();
            f.sound.spatialBlend=i==0 ? 0 : 1;
            f.sound.minDistance=6;
            fighters.Add(f);
            if(i==0)
            {
                var mount = new GameObject("Weapon").transform;
                mount.SetParent(view,false);
                mount.localScale = Vector3.one*.36f;
                f.weapon = mount.gameObject.AddComponent<WeaponView>();
                var body = obj.AddComponent<CharacterController>();
                body.height=1.8f;
                body.center=Vector3.up*.9f;
                body.radius=.4f;
                body.stepOffset=.32f;
            }
            else
            {
                var box = obj.AddComponent<CapsuleCollider>();
                box.radius=.45f;
                box.height=1.84f;
                box.center=Vector3.up*.92f;
                f.agent = obj.AddComponent<NavMeshAgent>();
                f.agent.speed=6;
                f.agent.acceleration=24;
                f.robot=obj.AddComponent<RobotView>();
                f.robot.Setup(f.agent,i-1);
                f.brain=obj.AddComponent<BotBrain>();
            }
            f.Spawn(spawnPoints[starts[i]].position);
        }
        Place(Supply.Kind.Health, new Vector3(0,0,25));
        foreach(int sign in new[]{-1,1})
        {
            Place(Supply.Kind.Health,new Vector3(sign*26,0,-6));
            Place(Supply.Kind.Bullets,new Vector3(sign*21,4,2));
        }
        Place(Supply.Kind.Plasma,new Vector3(0,4,0));
        Place(Supply.Kind.Plasma,new Vector3(0,0,-16));
        view.SetPositionAndRotation(Player.Eye,Player.transform.rotation);
        Physics.SyncTransforms();
    }

    void Place(Supply.Kind type,Vector3 position)
    {
        var item = new GameObject(type.ToString()).AddComponent<Supply>();
        item.transform.SetParent(round.transform);
        item.Setup(type,position);
        items.Add(item);
    }

    public void Track(GameObject obj) => obj.transform.SetParent(round.transform,true);

    public void Killed(Fighter victim,Fighter source)
    {
        if(source!=victim) source.kills++;
        feed = source==victim ? victim.name+"   /   SELF" : source.name+"   >   "+victim.name;
        feedUntil = Time.time+3;
        if(victim==Player) killer = source==victim ? "SELF DAMAGE" : "ELIMINATED BY  "+source.name;
        if(Physics.Raycast(victim.transform.position+Vector3.up*.2f,Vector3.down,out var ground,20))
            Place(Supply.Kind.Drop,ground.point);
    }

    void Revive(Fighter f)
    {
        int first = Random.Range(0,spawnPoints.Length);
        Transform free=null;
        for(int i=0;i<spawnPoints.Length;i++)
        {
            var spawn = spawnPoints[(first+i)%spawnPoints.Length];
            Vector3 p = spawn.position;
            if(fighters.Exists(other=>other.Alive && (p-other.transform.position).sqrMagnitude<25)) continue;
            free=spawn;
            // Avoid collecting the last life's drop on the first frame of a new life.
            if(!items.Exists(item=>item.Available && (p-item.transform.position).sqrMagnitude<=2.25f)) break;
        }
        if(!free) return;
        f.Spawn(free.position);
        if(f==Player) view.SetPositionAndRotation(f.Eye,f.transform.rotation);
    }

    public void Pause(bool pause)
    {
        if(Running || state==State.Paused) Change(pause ? State.Paused : State.Playing);
    }

    void Update()
    {
        if(Input.GetKeyDown(KeyCode.Escape)) { Pause(Running); return; }
        if(!Running) return;
        remaining = Mathf.Max(0,remaining-Time.deltaTime);
        if(remaining<=0) { Change(State.Results); return; }
        foreach(var f in fighters)
            if(!f.Alive && Time.time>=f.respawnAt) Revive(f);
        bool hasInput=Cursor.lockState==CursorLockMode.Locked;
        if(Player.Alive) Player.Move(view,hasInput);
        if(Player.Alive)
        {
            if(hasInput) Player.weapon.ReadInput();
            Player.SyncWeapon();
            if(hasInput && Input.GetKeyDown(KeyCode.R)) Player.Reload();
            if(hasInput && Input.GetMouseButton(0)) Player.Fire(view.forward);
        }
        for(int i=1;i<fighters.Count;i++)
            if(fighters[i].Alive) fighters[i].brain.Think();
        for(int i=items.Count-1;i>=0;i--)
            if(items[i].Tick(fighters)) { Destroy(items[i].gameObject); items.RemoveAt(i); }
    }

    void OnDestroy()
    {
        Time.timeScale=1;
        Cursor.lockState=CursorLockMode.None;
        Cursor.visible=true;
        AudioListener.pause=false;
        Destroy(Tracer);
    }
}
