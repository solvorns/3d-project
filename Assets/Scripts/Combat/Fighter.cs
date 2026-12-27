using UnityEngine;
using UnityEngine.AI;

public class Fighter : MonoBehaviour
{
    public ArenaMatch match;
    public AudioSource sound;
    public BotBrain brain;
    public int hp, kills, deaths, bullets, cells, shells;
    public bool Empty => bullets==0 && cells==0 && shells==0;
    public Gun gun;
    // Totals include loaded rounds. Reloading only redistributes the same ammo.
    readonly int[] magazines=new int[3];
    float reloadEnd;
    Gun reloadGun;
    public int Total(Gun type) => type==Gun.Buck ? shells : type==Gun.Arc ? cells : bullets;
    public int Magazine(Gun type) => magazines[(int)type];
    int Capacity => gun==Gun.Buck ? 2 : gun==Gun.Arc ? 4 : 30;
    public int Loaded => Magazine(gun);
    public int Reserve => Total(gun)-Loaded;
    public bool Reloading => reloadEnd>0;
    public float ReloadLeft => Mathf.Max(0,reloadEnd-Time.time);
    float ReloadDuration => gun==Gun.Buck ? 1.6f : gun==Gun.Arc ? 1.8f : 1.4f;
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
        shells=12;
        for(int i=0;i<magazines.Length;i++)
        {
            gun=(Gun)i;
            magazines[i]=Capacity;
        }
        reloadEnd=0;
        gun=Gun.Rivet;
        nextShot=0;
        if(weapon) { weapon.owner=this; weapon.Select(Gun.Rivet); weapon.gameObject.SetActive(true); }
    }

    public void Move(Transform view,bool hasInput)
    {
        Vector3 wish=Vector3.zero;
        if(hasInput)
        {
            transform.Rotate(0,Input.GetAxis("Mouse X")*match.sensitivity,0);
            pitch=Mathf.Clamp(pitch-Input.GetAxis("Mouse Y")*match.sensitivity,-85,85);
            wish=transform.TransformDirection(match.controls.Movement);
        }
        Simulate(wish,hasInput && match.controls.Pressed(Bind.Jump),Time.deltaTime);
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
        if(!Alive || !match.Running || Reloading || Reserve<=0 || Loaded>=Capacity) return;
        reloadGun=gun;
        reloadEnd=Time.time+ReloadDuration;
        if(weapon) match.cues.Reload(this,false);
    }

    public void SyncWeapon()
    {
        if(!Alive || !match.Running) return;
        for(int i=0;i<magazines.Length;i++)
            magazines[i]=Mathf.Min(magazines[i],Total((Gun)i));
        if(weapon) gun=weapon.Selected;
        if(Total(gun)==0 && !Empty)
            gun=bullets>0 ? Gun.Rivet : cells>0 ? Gun.Arc : Gun.Buck;
        if(Reloading && reloadGun!=gun) reloadEnd=0;
        if(Reloading && Time.time>=reloadEnd)
        {
            magazines[(int)gun]=Mathf.Min(Capacity,Total(gun));
            reloadEnd=0;
            if(weapon) match.cues.Reload(this,true);
        }
        if(Loaded==0 && !Empty) Reload();
        if(weapon)
        {
            if(weapon.Selected!=gun) weapon.Select(gun);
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
        match.cues.Fire(this,gun);
        magazines[(int)gun]--;
        if(gun==Gun.Buck) shells--;
        else if(gun==Gun.Arc) cells--;
        else bullets--;
        nextShot=Time.time+(gun==Gun.Buck ? .55f : gun==Gun.Arc ? .8f : .1f);
        if (weapon) weapon.Recoil();
        var muzzle = weapon ? weapon.Muzzle.position : robot.Muzzle.position;
        if (gun==Gun.Arc)
        {
            var aim = Physics.Raycast(Eye,direction,out var contact,90) ? contact.point : Eye + direction*90;
            if (Physics.Linecast(Eye,muzzle,out _)) muzzle=Eye;
            PlasmaBolt.Launch(this,muzzle,aim-muzzle);
            SyncWeapon();
            return;
        }
        if(gun==Gun.Buck)
        {
            var aim=Quaternion.LookRotation(direction);
            for(int i=0;i<10;i++)
            {
                Vector2 spread=Random.insideUnitCircle*.09f;
                var pellet=aim*new Vector3(spread.x,spread.y,1).normalized;
                Trace(muzzle,pellet,24,12,i<3);
            }
        }
        else Trace(muzzle,direction,90,10,true);
        SyncWeapon();
    }

    void Trace(Vector3 muzzle,Vector3 direction,float range,int damage,bool visible)
    {
        Vector3 end = Eye + direction * range;
        if (Physics.Raycast(Eye,direction,out var hit,range))
        {
            end = hit.point;
            var target = hit.collider.GetComponentInParent<Fighter>();
            if (target && target != this) target.Damage(this,damage);
        }
        if(!visible) return;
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
