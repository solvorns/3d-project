using UnityEngine;
using UnityEngine.AI;

public class Fighter : MonoBehaviour
{
    public ArenaMatch match;
    public AudioSource sound;
    public BotBrain brain;
    public int hp, kills, deaths, bullets, cells;
    public bool Empty => bullets==0 && cells==0;
    public bool usePlasma;
    // Totals include loaded rounds. Reloading only redistributes the same ammo.
    const int RifleSize=30, ArcSize=4;
    int rifleLoaded, arcLoaded;
    float reloadEnd;
    bool reloadArc;
    public int Loaded => usePlasma ? arcLoaded : rifleLoaded;
    public int Reserve => (usePlasma ? cells : bullets)-Loaded;
    public int OtherLoaded => usePlasma ? rifleLoaded : arcLoaded;
    public int OtherReserve => (usePlasma ? bullets : cells)-OtherLoaded;
    public bool Reloading => reloadEnd>0;
    public float ReloadLeft => Mathf.Max(0,reloadEnd-Time.time);
    float ReloadDuration => usePlasma ? 1.8f : 1.4f;
    public float ReloadProgress => Reloading ? Mathf.Clamp01(1-ReloadLeft/ReloadDuration) : 0;
    public float hurtAt, hitAt, healedAt;
    public int previousHp;
    public float respawnAt;
    public Vector3 Eye => transform.position + Vector3.up * 1.55f;
    public bool Alive => hp > 0;
    float nextShot;
    public NavMeshAgent agent;
    public WeaponView weapon;
    public RobotView robot;
    CharacterController body;
    float verticalSpeed;
    float pitch;

    public void Spawn(Vector3 position)
    {
        transform.position = position;
        transform.rotation = Quaternion.LookRotation(new Vector3(-position.x,0,-position.z));
        gameObject.SetActive(true);
        if (agent)
        {
            agent.Warp(position);
            agent.ResetPath();
            brain.ResetTarget(this);
        }
        else
        {
            body = GetComponent<CharacterController>();
            body.enabled = true;
            pitch = 0;
            verticalSpeed = 0;
        }
        hp = previousHp = 100;
        hurtAt = hitAt = healedAt = -10;
        bullets = 60;
        cells = 8;
        rifleLoaded=RifleSize;
        arcLoaded=ArcSize;
        reloadEnd=0;
        usePlasma=false;
        nextShot=0;
        if(weapon) { weapon.owner=this; weapon.Select(false); weapon.gameObject.SetActive(true); }
    }

    public void Move(Transform view,bool hasInput)
    {
        Vector3 wish=Vector3.zero;
        if(hasInput)
        {
            transform.Rotate(0,Input.GetAxis("Mouse X")*match.sensitivity,0);
            pitch=Mathf.Clamp(pitch-Input.GetAxis("Mouse Y")*match.sensitivity,-85,85);
            wish=transform.TransformDirection(new Vector3(Input.GetAxisRaw("Horizontal"),0,Input.GetAxisRaw("Vertical")));
        }
        Simulate(wish,hasInput && Input.GetKeyDown(KeyCode.Space),Time.deltaTime);
        view.SetPositionAndRotation(Eye,transform.rotation*Quaternion.Euler(pitch,0,0));
    }

    // CharacterController.Move does not apply gravity, even when there is no input.
    public void Simulate(Vector3 wish,bool jumpPressed,float dt)
    {
        if(dt<=0) return;
        bool grounded=body.isGrounded && verticalSpeed<=0;
        if(grounded)
            verticalSpeed=jumpPressed ? Mathf.Sqrt(-2*Physics.gravity.y*1.4f) : -2;
        float step=grounded && !jumpPressed ? .32f : 0;
        if(body.stepOffset!=step) body.stepOffset=step;
        var motion=Vector3.ClampMagnitude(wish,1)*9;
        motion.y=verticalSpeed+Physics.gravity.y*dt*.5f;
        verticalSpeed+=Physics.gravity.y*dt;
        var flags=body.Move(motion*dt);
        if((flags & CollisionFlags.Above)!=0 && motion.y>0) verticalSpeed=-1;
        if((flags & CollisionFlags.Below)!=0 && verticalSpeed<0) verticalSpeed=-2;
    }

    public void Reload()
    {
        if(!Alive || !match.Running || Reloading || Reserve<=0 || Loaded>=(usePlasma?ArcSize:RifleSize)) return;
        reloadArc=usePlasma;
        reloadEnd=Time.time+ReloadDuration;
        if(weapon) match.cues.Reload(this,false);
    }

    public void SyncWeapon()
    {
        if(!Alive || !match.Running) return;
        rifleLoaded=Mathf.Min(rifleLoaded,bullets);
        arcLoaded=Mathf.Min(arcLoaded,cells);
        if(weapon) usePlasma=weapon.Plasma;
        if(cells==0) usePlasma=false;
        else if(bullets==0) usePlasma=true;
        if(Reloading && reloadArc!=usePlasma) reloadEnd=0;
        if(Reloading && Time.time>=reloadEnd)
        {
            if(usePlasma) arcLoaded=Mathf.Min(ArcSize,cells);
            else rifleLoaded=Mathf.Min(RifleSize,bullets);
            reloadEnd=0;
            if(weapon) match.cues.Reload(this,true);
        }
        if(Loaded==0 && !Empty) Reload();
        if(weapon)
        {
            if(weapon.Plasma!=usePlasma) weapon.Select(usePlasma);
            weapon.gameObject.SetActive(Alive);
        }
    }

    public void Fire(Vector3 direction)
    {
        if (!match.Running || !Alive || Time.time < nextShot) return;
        SyncWeapon();
        if(Reloading) return;
        if(Empty)
        {
            if(weapon) match.cues.Empty(this);
            nextShot=Time.time+.35f;
            return;
        }
        bool plasma = usePlasma;
        match.cues.Fire(this,plasma);
        if(plasma) { cells--; arcLoaded--; }
        else { bullets--; rifleLoaded--; }
        nextShot = Time.time + (plasma ? .8f : .1f);
        if (weapon) weapon.Recoil();
        var muzzle = weapon ? weapon.Muzzle.position : robot.Muzzle.position;
        if (plasma)
        {
            var aim = Physics.Raycast(Eye,direction,out var contact,90) ? contact.point : Eye + direction*90;
            if (Physics.Linecast(Eye,muzzle,out _)) muzzle=Eye;
            PlasmaBolt.Launch(this,muzzle,aim-muzzle);
            SyncWeapon();
            return;
        }
        Vector3 end = Eye + direction * 90;
        if (Physics.Raycast(Eye,direction,out var hit,90))
        {
            end = hit.point;
            var target = hit.collider.GetComponentInParent<Fighter>();
            if (target && target != this) target.Damage(this,10);
        }
        SyncWeapon();
        var line = new GameObject("Tracer").AddComponent<LineRenderer>();
        match.Track(line.gameObject);
        line.sharedMaterial = ArenaMatch.Tracer;
        line.startWidth = .032f;
        line.endWidth = .012f;
        line.SetPosition(0,muzzle);
        line.SetPosition(1,end);
        Destroy(line.gameObject,.055f);
    }

    public void Damage(Fighter attacker, int amount)
    {
        if (!match.Running || !Alive || amount<=0) return;
        if(attacker!=this) attacker.hitAt=Time.time;
        if(attacker!=this && attacker.weapon && attacker.Alive) match.cues.Hit(attacker);
        if(Time.time-hurtAt>.35f) previousHp=hp;
        hurtAt=Time.time;
        hp = Mathf.Max(0,hp-amount);
        if (Alive) return;
        deaths++;
        reloadEnd=0;
        respawnAt = Time.time + 3;
        if (body) body.enabled = false;
        gameObject.SetActive(false);
        if(weapon) weapon.gameObject.SetActive(false);
        match.Killed(this,attacker);
    }
}
