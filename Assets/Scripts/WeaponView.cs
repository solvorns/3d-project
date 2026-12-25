using UnityEngine;
using UnityEngine.Rendering;

public class WeaponView : MonoBehaviour
{
    public Fighter owner;
    Transform rifle, plasma;
    float kick, step;
    public bool Plasma => plasma.gameObject.activeSelf;
    public Transform Muzzle { get; private set; }

    void Awake()
    {
        rifle = Mount("Rivet");
        plasma = Mount("Arc");
        Select(false);
    }

    Transform Mount(string model)
    {
        var gun = Instantiate(Resources.Load<GameObject>("Armory/" + model), transform).transform;
        foreach (var mesh in gun.GetComponentsInChildren<MeshRenderer>())
            mesh.shadowCastingMode = ShadowCastingMode.Off;
        return gun;
    }

    public void Select(bool usePlasma)
    {
        rifle.gameObject.SetActive(!usePlasma);
        plasma.gameObject.SetActive(usePlasma);
        Muzzle = (usePlasma ? plasma : rifle).Find("Muzzle");
        kick = 0;
    }

    public void ReadInput()
    {
        if (Input.GetKeyDown(KeyCode.Alpha1)) Select(false);
        if (Input.GetKeyDown(KeyCode.Alpha2)) Select(true);
        if (Input.mouseScrollDelta.y != 0) Select(!Plasma);
    }

    public void Recoil() => kick = Plasma ? 1f : .52f;

    void LateUpdate()
    {
        float speed = Mathf.Clamp01(new Vector2(Input.GetAxis("Horizontal"), Input.GetAxis("Vertical")).magnitude);
        step += speed * 10 * Time.deltaTime;
        kick = Mathf.MoveTowards(kick,0,Time.deltaTime * 6);
        float dip=owner ? Mathf.Sin(owner.ReloadProgress*Mathf.PI) : 0;
        transform.localPosition = new Vector3(.087f + .004f * Mathf.Sin(step) * speed,
            -.079f + .002f * Mathf.Sin(2*step) * speed - .036f*dip, .152f - .016f * kick);
        transform.localRotation = Quaternion.Euler(-3 - kick*5 + 13*dip,-8-12*dip,30*dip);
    }
}
