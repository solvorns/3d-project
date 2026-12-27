using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Visual layer only. All additions follow their arena's active state.
public sealed class ArenaNight : MonoBehaviour
{
    readonly List<Object> owned=new List<Object>();
    readonly Dictionary<Material,List<CombineInstance>> strips=new Dictionary<Material,List<CombineInstance>>();
    readonly List<Vector3> vertices=new List<Vector3>();
    readonly List<Vector2> offsets=new List<Vector2>();
    readonly List<Color> colors=new List<Color>();
    readonly List<int> indices=new List<int>();
    static readonly int[] Signs={-1,1};
    Material cyan, pink, violet, amber, spill, floor;
    Transform layer;
    Mesh cube;
    Material oldSky;
    readonly Dictionary<Material,Material> paint=new Dictionary<Material,Material>();

    // Keep colored armour plates visible in shadow, without changing pickup materials.
    public void LightFighter(Fighter fighter)
    {
        var model=fighter.robot ? fighter.robot.transform : fighter.weapon.transform;
        foreach(var renderer in model.GetComponentsInChildren<MeshRenderer>(true))
        {
            var slots=renderer.sharedMaterials;
            for(int i=0;i<slots.Length;i++)
            {
                var source=slots[i];
                if(source.name=="Carbon" || source.name=="Amber" || source.name=="Ion") continue;
                if(!paint.TryGetValue(source,out var lit))
                {
                    lit=Own(new Material(source));
                    lit.EnableKeyword("_EMISSION");
                    lit.SetColor("_EmissionColor",source.GetColor("_BaseColor").linear*.32f);
                    paint.Add(source,lit);
                }
                slots[i]=lit;
            }
            renderer.sharedMaterials=slots;
        }
    }

    T Own<T>(T resource) where T:Object
    {
        owned.Add(resource);
        return resource;
    }

    Material Neon(float r,float g,float b)
    {
        var mat=Own(new Material(Resources.Load<Material>("Materials/Ion")));
        mat.SetColor("_EmissionColor",new Color(r,g,b));
        mat.SetColor("_BaseColor",Color.black);
        return mat;
    }

    public void Setup(GameObject courtyard)
    {
        oldSky=RenderSettings.skybox;
        RenderSettings.skybox=Own(new Material(Resources.Load<Shader>("Shaders/CityNight")));
        RenderSettings.ambientMode=AmbientMode.Flat;
        RenderSettings.ambientLight=new Color(.32f,.34f,.54f);
        RenderSettings.reflectionIntensity=.16f;
        var moon=GameObject.Find("Directional Light").GetComponent<Light>();
        moon.color=new Color(.67f,.74f,1);
        moon.intensity=.68f;
        var profile=FindObjectOfType<Volume>().profile;
        if(profile.TryGet(out Bloom bloom))
        {
            bloom.intensity.Override(.62f);
            bloom.threshold.Override(.83f);
            bloom.scatter.Override(.74f);
        }
        if(profile.TryGet(out Vignette vignette)) vignette.intensity.Override(.15f);

        cyan=Neon(.025f,3.8f,6);
        pink=Neon(6,.025f,1.9f);
        violet=Neon(1.15f,.08f,5);
        amber=Neon(6,1.12f,.045f);
        spill=Own(new Material(Resources.Load<Shader>("Shaders/NeonSpill")));
        floor=Own(new Material(Resources.Load<Material>("Materials/Gunmetal")));
        floor.SetColor("_BaseColor",new Color(.31f,.36f,.56f));
        floor.SetFloat("_Smoothness",.68f);
        cube=courtyard.transform.Find("Floor").GetComponent<MeshFilter>().sharedMesh;
        Dress(courtyard,false);
    }

    void Bar(Material mat,float x,float y,float z,float w,float h,float d,float slope=0)
    {
        if(!strips.TryGetValue(mat,out var list)) strips[mat]=list=new List<CombineInstance>();
        list.Add(new CombineInstance { mesh=cube,transform=Matrix4x4.TRS(
            new Vector3(x,y,z),Quaternion.Euler(slope,0,0),new Vector3(w,h,d)) });
    }

    void Pool(Material mat,float x,float z,float radius,float strength,float y=0)
    {
        int start=vertices.Count;
        var color=mat.GetColor("_EmissionColor")*(strength/6);
        foreach(int i in Signs)
        foreach(int j in Signs)
        {
            vertices.Add(new Vector3(x+i*radius,y+.004f,z+j*radius));
            offsets.Add(new Vector2(i,j));
            colors.Add(color);
        }
        foreach(int n in new[]{0,1,2,2,1,3}) indices.Add(start+n);
    }

    void Lamp(Material mat,float x,float y,float z,float power)
    {
        var light=new GameObject("Neon").AddComponent<Light>();
        light.transform.SetParent(layer,false);
        light.transform.localPosition=new Vector3(x,y,z);
        light.type=LightType.Point;
        light.color=(mat.GetColor("_EmissionColor")/6).gamma;
        light.range=9;
        light.intensity=power;
        light.shadows=LightShadows.None;
    }

    void Draw(Mesh mesh,Material mat)
    {
        var obj=new GameObject(mesh.name);
        obj.transform.SetParent(layer,false);
        obj.AddComponent<MeshFilter>().sharedMesh=mesh;
        var renderer=obj.AddComponent<MeshRenderer>();
        renderer.sharedMaterial=mat;
        renderer.shadowCastingMode=ShadowCastingMode.Off;
    }

    public void Dress(GameObject arena,bool industrial)
    {
        layer=new GameObject("Night lighting").transform;
        layer.SetParent(arena.transform,false);
        if(industrial) FoundryLights(arena);
        else CourtyardLights(arena);
        foreach(var pair in strips)
        {
            var bars=Own(new Mesh {name="Light strips"});
            bars.CombineMeshes(pair.Value.ToArray());
            Draw(bars,pair.Key);
        }
        strips.Clear();
        var floor=Own(new Mesh {name="Floor glow"});
        floor.SetVertices(vertices);
        floor.SetUVs(0,offsets);
        floor.SetColors(colors);
        floor.SetTriangles(indices,0);
        Draw(floor,spill);
        vertices.Clear();
        offsets.Clear();
        colors.Clear();
        indices.Clear();
    }

    void CourtyardLights(GameObject arena)
    {
        var deck=Own(new Material(Resources.Load<Material>("Materials/Gunmetal")));
        deck.SetColor("_BaseColor",new Color(.25f,.31f,.56f));
        foreach(var r in arena.GetComponentsInChildren<MeshRenderer>())
        {
            if(r.name=="Band") r.sharedMaterial=cyan;
            if(r.name=="Floor") r.sharedMaterial=floor;
            if(r.name=="Bridge" || r.name=="Gallery" || r.name=="Ramp") r.sharedMaterial=deck;
        }
        foreach(int s in Signs)
        {
            Bar(pink,29.45f*s,6,0,.1f,.2f,59);
            Bar(pink,0,6,29.45f*s,59,.2f,.1f);
            Bar(violet,29.4f*s,.09f,0,.15f,.12f,59);
            Bar(violet,0,.09f,29.4f*s,59,.12f,.15f);
            Bar(cyan,0,3.9f,s*3,34,.16f,.12f);
            Bar(cyan,s*21,3.9f,0,8.1f,.16f,10.1f);
            Lamp(cyan,s*4,2.85f,0,11);
            Pool(cyan,s*4,0,7,.35f);
            foreach(int j in Signs)
            {
                Bar(cyan,s*21+j*2.85f,2.035f,11,.12f,.08f,12.6f,18.435f);
                Bar(cyan,s*8,.1f,j*8,3.08f,.13f,3.08f);
                Bar(cyan,s*10,.1f,j*19,12.08f,.14f,2.08f);
                Bar(cyan,s*15,4.2f,j*11,2.08f,.17f,9.08f);
                Bar(cyan,s*10,4.3f,j*19,12.08f,.17f,2.08f);
                Pool(cyan,s*8,j*8,6,.86f);
                Pool(cyan,s*10,j*21,8,.68f);
                Pool(pink,s*23,j*26,6,.51f);
                Pool(cyan,s*16,j*11,6,.55f);
                Lamp(cyan,s*10,3,j*22,14);
                Lamp(pink,s*26,4,j*22,19);
                Lamp(cyan,s*8,3,j*5.7f,12);
            }
        }
    }

    void FoundryLights(GameObject arena)
    {
        foreach(var r in arena.GetComponentsInChildren<MeshRenderer>())
        {
            var p=r.transform.position;
            if(r.sharedMaterial.name=="Stone") r.sharedMaterial=floor;
            if(r.sharedMaterial.name=="Ion") r.sharedMaterial=cyan;
            if(r.sharedMaterial.name=="Stripe" && !r.GetComponent<Collider>())
            {
                var size=r.transform.localScale;
                if(size.x==8 && p.y==6) r.sharedMaterial=pink;
                else if((size.y<.5f && size.z>1) || p.y>=7 || p.y<.1f) r.sharedMaterial=amber;
            }
            if(r.name=="Ion" && Mathf.Abs(p.y-6.6f)<.01f)
                Pool(cyan,p.x,p.z,9,.83f);
        }
        foreach(int s in Signs)
        {
            Bar(amber,0,3.93f,s*13,40,.14f,.12f);
            Bar(amber,0,3.93f,s*7,28,.14f,.12f);
            Bar(amber,s*20,3.93f,0,.12f,.14f,26);
            Bar(amber,s*14,3.93f,0,.12f,.14f,14);
            Bar(amber,s*19.8f,4.015f,0,.13f,.04f,26);
            Bar(amber,s*14.2f,4.015f,0,.13f,.04f,14);
            Pool(pink,s*8,26,10,.88f);
            Lamp(pink,s*8,4,26,30);
            Lamp(cyan,s*6,-1.7f,-34,7);
            Pool(cyan,s*6,-34,3,.4f,-4);
            foreach(int j in Signs)
            {
                Pool(amber,s*12,j*11,9,.5f);
                Lamp(amber,s*12,2.1f,j*10,8);
                Pool(amber,s*6,j*10,5,.24f,4);
            }
        }
        foreach(int z in new[]{-22,-5,21,35}) Lamp(cyan,30,4,z,32);
        Lamp(cyan,0,5,35,26);
        Lamp(cyan,-30,2,1,5);
        Lamp(cyan,-24,2,29,5);
    }

    void OnDestroy()
    {
        if(RenderSettings.skybox && owned.Contains(RenderSettings.skybox)) RenderSettings.skybox=oldSky;
        foreach(var resource in owned) Destroy(resource);
    }
}
