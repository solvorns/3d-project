using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public class ArenaMatch : MonoBehaviour
{
    public enum State { Menu, Playing, Paused, Results }
    public enum Difficulty { Easy, Medium, Hard }
    public Difficulty difficulty = Difficulty.Medium;
    public const int MaxBots=10;
    [Range(1,MaxBots)] public int botCount=5;
    const string LanguageKey="Arena.Language";
    public bool Russian { get; private set; }
    public string Local(string en,string ru) => Russian ? ru : en;

    public void SetLanguage(bool russian)
    {
        if(russian==Russian) return;
        if(nickname==Local("Player","Игрок")) nickname=russian ? "Игрок" : "Player";
        Russian=russian;
        PlayerPrefs.SetString(LanguageKey,russian ? "ru" : "en");
        PlayerPrefs.Save();
    }

    static readonly string[] BotNames={"Bolt","Rust","Coil","Ash","Volt","Flux","Echo","Sparks","Cinder","Jet"};
    static readonly int[] StartOrder={0,4,2,6,1,7,3,5,8,9,10};
    readonly List<Vector3> positions=new List<Vector3>();
    public State state { get; private set; }
    public bool Running => state == State.Playing;
    public Transform[] spawnPoints;
    Transform[] originalStarts;
    GameObject courtyard;
    Foundry foundry;
    ArenaNight night;
    public bool Industrial => foundry && foundry.gameObject.activeSelf;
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
    public ArenaControls controls { get; private set; }
    ArenaHud hud;

    public void ApplyControls(ArenaControls layout)
    {
        layout.Save();
        controls=layout;
    }

    void Start()
    {
        Russian=PlayerPrefs.GetString(LanguageKey,Application.systemLanguage==SystemLanguage.Russian?"ru":"en")=="ru";
        if(Russian && nickname=="Player") nickname="Игрок";
        Tracer = new Material(Resources.Load<Material>("Armory/Amber"));
        view = Camera.main.transform;
        Camera.main.nearClipPlane = .025f;
        cues = gameObject.AddComponent<ArenaAudio>();
        controls=ArenaControls.Load();
        hud = gameObject.AddComponent<ArenaHud>();
        hud.match = this;
        originalStarts = spawnPoints;
        courtyard = GameObject.Find("Courtyard");
        night=gameObject.AddComponent<ArenaNight>();
        night.Setup(courtyard);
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
        SelectMap(Industrial);
    }

    public void SelectMap(bool industrial)
    {
        if(state!=State.Menu) return;
        courtyard.SetActive(!industrial);
        if(industrial && !foundry)
        {
            foundry = Instantiate(Resources.Load<Foundry>("Foundry"));
            night.Dress(foundry.gameObject,true);
        }
        if(foundry) foundry.gameObject.SetActive(industrial);
        spawnPoints = industrial ? foundry.starts : originalStarts;
        positions.Clear();
        foreach(var point in spawnPoints) positions.Add(point.position);
        // Extra floor positions for full matches, away from pickups and ramps.
        if(industrial) positions.Add(new Vector3(-10,0,15));
        else
        {
            positions.Add(new Vector3(0,0,13));
            positions.Add(new Vector3(0,0,-10));
            positions.Add(new Vector3(21,0,-12));
        }
        if(industrial) view.SetPositionAndRotation(new Vector3(-32,19,-40),Quaternion.Euler(16,38,0));
        else view.SetPositionAndRotation(new Vector3(0,10,-27),Quaternion.Euler(12,0,0));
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
        nickname = string.IsNullOrWhiteSpace(nickname) ? Local("Player","Игрок") : nickname.Trim();
        botCount=Mathf.Clamp(botCount,1,MaxBots);
        for(int i=0;i<=botCount;i++)
        {
            var obj = new GameObject(i==0 ? nickname : BotNames[i-1]);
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
            f.Spawn(positions[StartOrder[i]]);
            night.LightFighter(f);
        }
        if(Industrial)
        {
            foreach(int sign in new[]{-1,1}) Place(Supply.Kind.Shells,new Vector3(sign*10,4,sign*10));
            foreach(var p in foundry.health) Place(Supply.Kind.Health,p.position);
            foreach(var p in foundry.bullets) Place(Supply.Kind.Bullets,p.position);
            foreach(var p in foundry.plasma) Place(Supply.Kind.Plasma,p.position);
        }
        else CourtyardSupplies();
        view.SetPositionAndRotation(Player.Eye,Player.transform.rotation);
        Physics.SyncTransforms();
    }

    void CourtyardSupplies()
    {
        Place(Supply.Kind.Health, new Vector3(0,0,25));
        foreach(int sign in new[]{-1,1})
        {
            Place(Supply.Kind.Shells,new Vector3(sign*10,4,0));
            Place(Supply.Kind.Health,new Vector3(sign*26,0,-6));
            Place(Supply.Kind.Bullets,new Vector3(sign*21,4,2));
        }
        Place(Supply.Kind.Plasma,new Vector3(0,4,0));
        Place(Supply.Kind.Plasma,new Vector3(0,0,-16));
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
        feed = source==victim ? victim.name+Local("   /   SELF","   /   САМОУРОН") : source.name+"   >   "+victim.name;
        feedUntil = Time.time+3;
        if(victim==Player) killer = source==victim ? Local("SELF DAMAGE","САМОУРОН") : Local("ELIMINATED BY  ","ВАС УБИЛ  ")+source.name;
        if(Physics.Raycast(victim.transform.position+Vector3.up*.2f,Vector3.down,out var ground,20))
            Place(Supply.Kind.Drop,ground.point);
    }

    void Revive(Fighter f)
    {
        int first = Random.Range(0,positions.Count);
        Vector3? free=null;
        for(int i=0;i<positions.Count;i++)
        {
            Vector3 p = positions[(first+i)%positions.Count];
            if(fighters.Exists(other=>other.Alive && (p-other.transform.position).sqrMagnitude<25)) continue;
            free=p;
            // Avoid collecting the last life's drop on the first frame of a new life.
            if(!items.Exists(item=>item.Available && (p-item.transform.position).sqrMagnitude<=2.25f)) break;
        }
        if(!free.HasValue) return;
        f.Spawn(free.Value);
        if(f==Player) view.SetPositionAndRotation(f.Eye,f.transform.rotation);
    }

    public void Pause(bool pause)
    {
        if(Running || state==State.Paused) Change(pause ? State.Paused : State.Playing);
    }

    void Update()
    {
        if(hud.HandleControls()) return;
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
            if(hasInput && controls.Pressed(Bind.Reload)) Player.Reload();
            if(hasInput && controls.Held(Bind.Fire)) Player.Fire(view.forward);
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
