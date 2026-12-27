using UnityEngine;

public class PlasmaBolt : MonoBehaviour
{
    Fighter owner;
    Vector3 velocity;

    public static void Launch(Fighter shooter, Vector3 start, Vector3 direction)
    {
        var orb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        orb.name = "Plasma";
        orb.GetComponent<Collider>().enabled = false;
        orb.GetComponent<Renderer>().sharedMaterial = Resources.Load<Material>("Materials/Ion");
        orb.transform.position = start;
        orb.transform.localScale = Vector3.one * .18f;
        var bolt = orb.AddComponent<PlasmaBolt>();
        shooter.match.Track(orb);
        bolt.owner = shooter;
        bolt.velocity = direction.normalized * 24;
        Destroy(orb,5);
    }

    void Update()
    {
        if (!owner.match.Running) return;
        float distance = velocity.magnitude * Time.deltaTime;
        var ray = new Ray(transform.position,velocity);
        if (!Physics.Raycast(ray,out var hit,distance))
        {
            transform.position += velocity * Time.deltaTime;
            return;
        }
        enabled = false;
        Vector3 center = hit.point + hit.normal * .025f;
        transform.position = center;
        owner.match.cues.Blast(center);
        transform.localScale = Vector3.one * .85f;
        foreach (var target in owner.match.fighters)
        {
            if(!target.Alive) continue;
            var collider = target.GetComponent<Collider>();
            float range = Vector3.Distance(center,collider.ClosestPoint(center));
            if (range >= 3) continue;
            var middle = collider.bounds.center;
            if (Physics.Linecast(center,middle,out var block) && block.collider != collider) continue;
            target.Damage(owner,Mathf.RoundToInt(50*(1-range/3)));
        }
        Destroy(gameObject,.09f);
    }
}
