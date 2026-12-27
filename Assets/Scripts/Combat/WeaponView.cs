using UnityEngine;
using UnityEngine.Rendering;

public enum Gun { Rivet, Arc, Buck }

public class WeaponView : MonoBehaviour
{
    public Fighter owner;
    Transform rifle, plasma, buck;
    float kick, step;
    public Gun Selected { get; private set; }
    public Transform Muzzle { get; private set; }

    void Awake()
    {
        rifle = Mount("Rivet");
        plasma = Mount("Arc");
        buck = Mount("Buck");
        Select(Gun.Rivet);
    }

    Transform Mount(string model)
    {
        var gun = Instantiate(Resources.Load<GameObject>("Weapons/" + model), transform).transform;
        foreach (var mesh in gun.GetComponentsInChildren<MeshRenderer>())
            mesh.shadowCastingMode = ShadowCastingMode.Off;
        return gun;
    }

    public void Select(Gun gun)
    {
        Selected=gun;
        rifle.gameObject.SetActive(gun==Gun.Rivet);
        plasma.gameObject.SetActive(gun==Gun.Arc);
        buck.gameObject.SetActive(gun==Gun.Buck);
        Muzzle=(gun==Gun.Buck ? buck : gun==Gun.Arc ? plasma : rifle).Find("Muzzle");
        kick=0;
    }

    public void ReadInput()
    {
        var controls=owner.match.controls;
        if(controls.Pressed(Bind.Rivet)) Select(Gun.Rivet);
        if(controls.Pressed(Bind.Arc)) Select(Gun.Arc);
        if(controls.Pressed(Bind.Buck)) Select(Gun.Buck);
        float wheel=controls.wheel ? Input.mouseScrollDelta.y : 0;
        if(controls.Pressed(Bind.Switch) || wheel!=0)
        {
            int step=wheel>0 ? 2 : 1;
            for(int i=1;i<=3;i++)
            {
                var next=(Gun)(((int)Selected+i*step)%3);
                if(owner.Total(next)>0) { Select(next); break; }
            }
        }
    }

    public void Recoil() => kick = Selected==Gun.Buck ? 1.55f : Selected==Gun.Arc ? 1f : .52f;

    void LateUpdate()
    {
        float speed = owner && owner.match.Running ? Mathf.Clamp01(owner.match.controls.Movement.magnitude) : 0;
        step += speed * 10 * Time.deltaTime;
        kick = Mathf.MoveTowards(kick,0,Time.deltaTime * 6);
        float dip=owner ? Mathf.Sin(owner.ReloadProgress*Mathf.PI) : 0;
        transform.localPosition = new Vector3(.087f + .004f * Mathf.Sin(step) * speed,
            -.079f + .002f * Mathf.Sin(2*step) * speed - .036f*dip, .152f - .016f * kick);
        transform.localRotation = Quaternion.Euler(-3 - kick*5 + 13*dip,-8-12*dip,30*dip);
    }
}
