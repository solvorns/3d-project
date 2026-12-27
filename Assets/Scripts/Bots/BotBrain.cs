using UnityEngine;
using UnityEngine.AI;

public class BotBrain : MonoBehaviour
{
    readonly struct Tuning
    {
        public readonly float reaction, spread, turnRate, moveInterval, strafe, pause;
        public readonly int burst;

        public Tuning(float reaction, float spread, float turnRate, float moveInterval,
            float strafe, int burst, float pause)
        {
            this.reaction=reaction;
            this.spread=spread;
            this.turnRate=turnRate;
            this.moveInterval=moveInterval;
            this.strafe=strafe;
            this.burst=burst;
            this.pause=pause;
        }

        public static Tuning For(ArenaMatch.Difficulty level)
        {
            switch(level)
            {
                case ArenaMatch.Difficulty.Easy:
                    return new Tuning(1.05f,.122f,180,1.35f,1.25f,4,.85f);
                case ArenaMatch.Difficulty.Medium:
                    return new Tuning(.65f,.092f,330,1f,2.1f,7,.48f);
                default:
                    // Original continuous fire and movement.
                    return new Tuning(.35f,.069f,540,.7f,3,0,0);
            }
        }
    }

    Tuning tuning;
    int shots;
    float resumeFire;
    Fighter self, target;
    float react, nextMove, searchUntil;
    Vector3 lastSeen;
    public void ResetTarget(Fighter fighter)
    {
        self=fighter;
        tuning=Tuning.For(self.match.difficulty);
        shots=0;
        resumeFire=0;
        target=null;
        nextMove=searchUntil=0;
    }

    Fighter VisibleEnemy()
    {
        Fighter best=null;
        float range=60;
        foreach(var other in self.match.fighters)
        {
            if(other==self || !other.Alive) continue;
            var delta=other.Eye-self.Eye;
            if(delta.magnitude>=range) continue;
            if(!Physics.Raycast(self.Eye,delta,out var hit,range) || hit.collider.gameObject!=other.gameObject) continue;
            best=other;
            range=delta.magnitude;
        }
        return best;
    }

    public void Think()
    {
        self.SyncWeapon();
        var agent=self.agent;
        if(!agent.isOnNavMesh) return;
        var enemy=VisibleEnemy();
        if(enemy!=target)
        {
            target=enemy;
            react=Time.time+tuning.reaction;
            shots=0;
            nextMove=0;
        }
        agent.updateRotation=!target;
        if(target)
        {
            lastSeen=target.transform.position;
            searchUntil=Time.time+2.5f;
            var delta=target.Eye-self.Eye;
            var flat=Vector3.ProjectOnPlane(delta,Vector3.up);
            if(flat.sqrMagnitude>.001f)
                transform.rotation=Quaternion.RotateTowards(transform.rotation,Quaternion.LookRotation(flat),tuning.turnRate*Time.deltaTime);
            if(Time.time>=react && Time.time>=resumeFire && !self.Empty && !self.Reloading && Vector3.Dot(transform.forward,flat.normalized)>.9f)
            {
                float distance=delta.magnitude;
                self.gun=self.shells>0 && distance<=4 ? Gun.Buck :
                    self.cells>0 && (self.bullets==0 || distance>4 && distance<11) ? Gun.Arc :
                    self.bullets>0 ? Gun.Rivet : Gun.Buck;
                if(self.gun==Gun.Arc) delta.y-=.7f;
                int bullets=self.bullets, cells=self.cells;
                self.Fire((delta.normalized+Random.insideUnitSphere*tuning.spread).normalized);
                // Count shots fired, not frames spent holding the trigger.
                if(tuning.burst>0 && self.bullets<bullets && ++shots>=tuning.burst)
                {
                    shots=0;
                    resumeFire=Time.time+tuning.pause;
                }
                if(tuning.burst>0 && self.cells<cells)
                    resumeFire=Time.time+.8f+tuning.pause;
            }
        }
        if(Time.time<nextMove) return;
        nextMove=Time.time+tuning.moveInterval;
        Supply supply=null;
        float nearest=float.MaxValue;
        foreach(var item in self.match.items)
        {
            if(!item.Useful(self)) continue;
            bool health=item.kind==Supply.Kind.Health;
            if(health && (self.hp>=40 || self.Empty)) continue;
            if(item.kind==Supply.Kind.Shells && self.shells>2) continue;
            if(item.kind==Supply.Kind.Bullets && self.bullets>10) continue;
            if(item.kind==Supply.Kind.Plasma && self.cells>1) continue;
            if(item.kind==Supply.Kind.Drop && self.bullets>10 && self.cells>1 && self.shells>2) continue;
            float cost=(item.transform.position-transform.position).sqrMagnitude;
            if(health) cost*=.3f;
            if(cost<nearest) { nearest=cost; supply=item; }
        }
        agent.stoppingDistance=.35f;
        if(supply) agent.SetDestination(supply.transform.position);
        else if(target && (lastSeen-transform.position).magnitude<14)
        {
            var side=transform.right*(Random.value<.5f?-tuning.strafe:tuning.strafe);
            if(NavMesh.SamplePosition(transform.position+side,out var point,2,NavMesh.AllAreas))
                agent.SetDestination(point.position);
        }
        else if(Time.time<searchUntil) agent.SetDestination(lastSeen);
        else if(!agent.pathPending && (!agent.hasPath || agent.remainingDistance<1 || agent.velocity.sqrMagnitude<.05f))
        {
            var random=self.match.items[Random.Range(0,self.match.items.Count)];
            agent.SetDestination(random.transform.position);
        }
    }
}
