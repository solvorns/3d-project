using UnityEngine;
using UnityEngine.AI;

public class RobotView : MonoBehaviour
{
    Transform model, left, right, chest;
    NavMeshAgent agent;
    float stride, amplitude;
    public Transform Muzzle { get; private set; }

    public void Setup(NavMeshAgent owner, int colorIndex)
    {
        agent = owner;
        model = Instantiate(Resources.Load<GameObject>("Robots/Warden"), transform).transform;
        left = model.Find("LeftLeg");
        right = model.Find("RightLeg");
        chest = model.Find("Carapace");
        Muzzle = chest.Find("Muzzle");
        string[] colors = {"Vermilion","Marine","Jade","Violet","Ceramic","Amber","Ion","Brass","Alloy","Gunmetal"};
        var paint = Resources.Load<Material>("Materials/" + colors[colorIndex]);
        foreach (var mesh in model.GetComponentsInChildren<MeshRenderer>())
        {
            var slots = mesh.sharedMaterials;
            for (int i=0; i<slots.Length; i++)
                if (slots[i].name == "Vermilion") slots[i] = paint;
            mesh.sharedMaterials = slots;
        }
    }

    void LateUpdate()
    {
        // The baked NavMesh sits slightly above the floor. Align only the visuals.
        var origin = transform.position + Vector3.up * .5f;
        if (Physics.Raycast(origin, Vector3.down, out var floor, 1f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            model.position = floor.point;

        float speed = agent.velocity.magnitude;
        amplitude = Mathf.MoveTowards(amplitude, Mathf.Clamp01(speed/4), Time.deltaTime*6);
        stride += speed * Time.deltaTime * 2.8f;
        float angle = 27 * amplitude * Mathf.Sin(stride);
        left.localRotation = Quaternion.Euler(angle,0,0);
        right.localRotation = Quaternion.Euler(-angle,0,0);
        chest.localPosition = Vector3.up * (.026f * amplitude * Mathf.Abs(Mathf.Sin(stride)));
    }
}
