using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

public static class Forge
{
    const string Root = "Assets/Resources/";
    static string ModelDir(string name) => Root + (name == "Warden" ? "Robots/" : "Weapons/");
    const int Dark=0, Iron=1, Paint=2, Edge=3, Gold=4, Hot=5, Glow=6, Ivory=7;
    static readonly List<Material> palette = new List<Material>();
    static readonly List<Vector3> vertices = new List<Vector3>();
    static readonly SortedDictionary<int,List<int>> faces = new SortedDictionary<int,List<int>>();
    static void Finish(Transform parent,string name,float x=0,float y=0,float z=0)
    {
        var node = new GameObject(name);
        node.transform.SetParent(parent,false);
        node.transform.localPosition = new Vector3(x,y,z);
        var mesh = new Mesh { name=name, subMeshCount=faces.Count };
        mesh.SetVertices(vertices);
        var mats = new List<Material>();
        foreach(var f in faces)
        {
            mesh.SetTriangles(f.Value,mats.Count);
            mats.Add(palette[f.Key]);
        }
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        string path=ModelDir(parent.name)+"Meshes/"+name+".asset";
        var saved=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if(saved)
        {
            EditorUtility.CopySerialized(mesh,saved);
            EditorUtility.SetDirty(saved);
            Object.DestroyImmediate(mesh);
            mesh=saved;
        }
        else AssetDatabase.CreateAsset(mesh,path);
        node.AddComponent<MeshFilter>().sharedMesh=mesh;
        node.AddComponent<MeshRenderer>().sharedMaterials=mats.ToArray();
        vertices.Clear();
        faces.Clear();
    }

    static void Face(int color,params Vector3[] points)
    {
        if (!faces.TryGetValue(color,out var indices))
            faces[color]=indices=new List<int>();
        int start=vertices.Count;
        vertices.AddRange(points);
        for(int i=2;i<points.Length;i++) indices.AddRange(new[]{start,start+i-1,start+i});
    }

    // Extrude a chamfered section or a polygon along local Z.
    static void Part(int c,float x,float y,float z,float w,float h,float d,
        float cut=.2f,float pitch=0,float yaw=0,float roll=0,int sides=0,float taper=1)
    {
        var o=new Vector3(x,y,z);
        var q=Quaternion.Euler(pitch,yaw,roll);
        float a=w/2,b=h/2,t=Mathf.Min(a,b)*cut;
        var ring=new List<Vector2>();
        if(sides==0)
            ring.AddRange(new[]{new Vector2(a,b-t),new Vector2(a-t,b),new Vector2(-a+t,b),
                new Vector2(-a,b-t),new Vector2(-a,-b+t),new Vector2(-a+t,-b),
                new Vector2(a-t,-b),new Vector2(a,-b+t)});
        else for(int i=0;i<sides;i++)
        {
            float angle=(i+.5f)*2*Mathf.PI/sides;
            ring.Add(new Vector2(a*Mathf.Cos(angle),b*Mathf.Sin(angle)));
        }
        int n=ring.Count;
        var back=new Vector3[n]; var front=new Vector3[n];
        for(int i=0;i<n;i++)
        {
            var v=ring[i];
            back[i]=o+q*new Vector3(v.x,v.y,-d/2);
            front[i]=o+q*new Vector3(v.x*taper,v.y*taper,d/2);
        }
        for(int i=0;i<n;i++)
        {
            int j=(i+1)%n;
            Face(c,back[i],back[j],front[j],front[i]);
        }
        Face(c,front);
        System.Array.Reverse(back);
        Face(c,back);
    }
    static void Tube(int c,float z,float diameter,float length,float y=0,float x=0)
        => Part(c,x,y,z,diameter,diameter,length,sides:10);
    static void Save(GameObject obj)
    {
        PrefabUtility.SaveAsPrefabAsset(obj,ModelDir(obj.name)+obj.name+".prefab");
        Object.DestroyImmediate(obj);
    }
    static void Gun(bool plasma)
    {
        var root=new GameObject(plasma?"Arc":"Rivet");
        // Continuous spine, recessed luminous channel and a single shell.
        Part(Dark,0,-.013f,.058f,.122f,.134f,.61f,.48f,taper:.78f);
        Part(Dark,0,-.106f,-.044f,.068f,.19f,.084f,pitch:-19);
        Part(Iron,0,-.006f,-.195f,.135f,.16f,.151f,.45f,taper:.8f);
        if(!plasma)
        {
            Part(Iron,0,-.112f,.135f,.073f,.171f,.099f,pitch:14);
            Part(Paint,0,.026f,.142f,.154f,.137f,.514f,.62f,taper:.69f);
            Part(Dark,0,.081f,.125f,.047f,.039f,.5f,.5f,pitch:2.4f,taper:.68f);
            Part(Hot,0,.085f,-.127f,.032f,.009f,.009f);
            Part(Hot,0,.101f,.041f,.011f,.006f,.173f,pitch:2.4f);
            Part(Dark,0,.019f,.478f,.077f,.079f,.19f,sides:8);
            Part(Iron,0,.019f,.559f,.095f,.097f,.079f,sides:8);
            Part(Dark,0,.019f,.599f,.056f,.056f,.008f,sides:8);
        }
        else
        {
            Part(Iron,0,0,.016f,.216f,.203f,.276f,.73f);
            Part(Glow,0,.059f,.312f,.096f,.097f,.381f,sides:8);
            foreach(int s in new[]{-1,1})
                Part(Ivory,.086f*s,.015f,.212f,.101f,.19f,.635f,.55f,taper:.56f);
            Part(Glow,0,.102f,.035f,.033f,.01f,.178f);
        }
        Finish(root.transform,root.name+"Body");
        var muzzle=new GameObject("Muzzle").transform;
        muzzle.SetParent(root.transform,false);
        muzzle.localPosition=new Vector3(0,plasma ? .035f:.019f,plasma ? .54f:.61f);
        Save(root);
    }

    // Compact side-by-side with a single luminous sight.
    static void Buck()
    {
        const int Violet=10;
        var root=new GameObject("Buck");
        Part(Dark,0,-.106f,-.068f,.083f,.198f,.102f,.4f,pitch:-19);
        Part(Dark,0,-.038f,.04f,.204f,.119f,.408f,.55f,taper:.88f);
        Part(Iron,0,.005f,-.145f,.211f,.165f,.083f,.52f);
        Part(Violet,0,.027f,.068f,.246f,.151f,.362f,.58f,taper:.92f);
        Part(Dark,0,.098f,.04f,.056f,.025f,.304f,.48f);
        Part(Glow,0,.111f,.012f,.02f,.008f,.19f,.32f);
        foreach(int sign in new[]{-1,1})
        {
            float x=sign*.057f;
            Part(Iron,x,.033f,.326f,.12f,.12f,.188f,sides:8);
            Part(Dark,x,.033f,.42f,.085f,.085f,.005f,sides:8);
        }
        Finish(root.transform,"BuckBody");
        var muzzle=new GameObject("Muzzle").transform;
        muzzle.SetParent(root.transform,false);
        muzzle.localPosition=new Vector3(0,.033f,.43f);
        Save(root);
    }

    static void Robot()
    {
        var root=new GameObject("Warden");
        foreach(int s in new[]{-1,1})
        {
            // Angled thigh, recessed knee and a single tapered shin.
            Part(Dark,0,-.224f,.033f,.166f,.178f,.45f,.68f,pitch:-99,taper:1.26f);
            Part(Iron,0,-.426f,.054f,.139f,.15f,.145f,sides:8,yaw:90);
            Part(Paint,0,-.607f,.025f,.126f,.153f,.351f,.6f,pitch:-79,taper:1.36f);
            Part(Dark,0,-.81f,.052f,.18f,.15f,.321f,.48f,taper:.79f);
            Finish(root.transform,s<0?"LeftLeg":"RightLeg",s*.137f,.883f,0);
        }
        Part(Dark,0,.954f,0,.406f,.275f,.28f,.7f,pitch:-90,taper:.84f);
        Part(Iron,0,1.11f,-.022f,.317f,.201f,.265f,.6f,pitch:-86,taper:1.23f);
        Part(Paint,0,1.36f,.019f,.39f,.303f,.365f,.57f,pitch:-84,taper:1.37f);
        Part(Dark,0,1.413f,.18f,.035f,.14f,.02f,pitch:9);
        Part(Hot,0,1.418f,.193f,.012f,.086f,.006f,pitch:9);
        Part(Dark,0,1.534f,.015f,.166f,.164f,.156f,sides:8,pitch:-90);
        // Faceless sensor hood with a single narrow vertical aperture.
        Part(Paint,0,1.682f,.024f,.294f,.301f,.198f,.64f,pitch:-84,taper:.96f);
        Part(Paint,0,1.804f,.034f,.283f,.29f,.056f,.64f,pitch:-90,taper:.66f);
        Part(Dark,0,1.67f,.137f,.268f,.231f,.151f,.64f,pitch:-20,taper:.8f);
        Part(Hot,0,1.69f,.212f,.019f,.125f,.011f,pitch:-20);
        foreach(int s in new[]{-1,1})
            Part(Iron,s*.301f,1.307f,.007f,.158f,.181f,.384f,.62f,pitch:-95,roll:-s*5,taper:1.21f);
        Part(Dark,-.323f,.981f,.122f,.134f,.161f,.359f,.53f,pitch:-124,taper:1.23f);
        Part(Iron,-.319f,.817f,.233f,.112f,.123f,.127f,.52f);
        // The right forearm is the weapon.
        Part(Dark,.301f,1.119f,.197f,.152f,.171f,.502f,.58f,taper:.8f);
        Part(Paint,.301f,1.156f,.18f,.169f,.156f,.373f,.62f,taper:.7f);
        Part(Hot,.301f,1.12f,.449f,.067f,.059f,.008f,sides:8);
        Finish(root.transform,"Carapace");
        var muzzle=new GameObject("Muzzle").transform;
        muzzle.SetParent(root.transform.Find("Carapace"),false);
        muzzle.localPosition=new Vector3(.301f,1.12f,.46f);
        Save(root);
    }

    public static void RenderModels() { Build(); Preview(); }
    public static void Build() => BuildModels(false);
    public static void BuildBuck() => BuildModels(true);
    static void BuildModels(bool buckOnly)
    {
        foreach(var folder in new[]{"Materials","Robots/Meshes","Weapons/Meshes"})
            System.IO.Directory.CreateDirectory(Root+folder);
        AssetDatabase.Refresh();
        palette.Clear();
        string[] names={"Carbon","Gunmetal","Vermilion","Alloy","Brass","Amber","Ion","Ceramic","Marine","Jade","Violet"};
        string[] colors={"181F2B","465364","EA4726","8897A5","F4A634","FFDB58","35FAFF","ECE2C9","2784F8","1BC392","9A56F5"};
        for(int i=0;i<names.Length;i++)
        {
            var saved=AssetDatabase.LoadAssetAtPath<Material>(Root+"Materials/"+names[i]+".mat");
            if(saved) { palette.Add(saved); continue; }
            ColorUtility.TryParseHtmlString("#"+colors[i],out var color);
            var mat=new Material(Shader.Find("Universal Render Pipeline/Lit")){color=color,name=names[i]};
            mat.SetFloat("_Metallic",(i==Iron || i==Edge || i==Gold) ? .46f : .12f);
            mat.SetFloat("_Smoothness",.36f);
            if(i==Hot||i==Glow)
            {
                mat.globalIlluminationFlags=MaterialGlobalIlluminationFlags.BakedEmissive;
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor",color.linear*2.2f);
            }
            palette.Add(mat);
            AssetDatabase.CreateAsset(mat,Root+"Materials/"+names[i]+".mat");
        }
        Buck();
        if(buckOnly) { AssetDatabase.SaveAssets(); return; }
        Gun(false);
        Gun(true);
        Robot();
        AssetDatabase.SaveAssets();
        // Preview opens an empty scene. Run separately in a disposable project.
    }

    public static void Preview()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
        RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight=new Color(.64f,.69f,.8f);
        var sun=new GameObject().AddComponent<Light>();
        sun.type=LightType.Directional;
        sun.intensity=1.38f;
        sun.transform.rotation=Quaternion.Euler(38,145,0);
        var cam=new GameObject().AddComponent<Camera>();
        cam.clearFlags=CameraClearFlags.SolidColor;
        cam.backgroundColor=new Color(.091f,.123f,.174f);
        cam.transform.position=new Vector3(0,1,6);
        cam.transform.rotation=Quaternion.Euler(0,180,0);
        cam.orthographic=true;
        cam.orthographicSize=1.13f;
        var rt=new RenderTexture(1440,810,24);
        cam.targetTexture=rt;
        var tex=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);
        void Place(string name,Vector3 position,Vector3 rotation,float size)
        {
            var obj=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(ModelDir(name)+name+".prefab"));
            obj.transform.SetPositionAndRotation(position,Quaternion.Euler(rotation));
            obj.transform.localScale=Vector3.one*size;
        }
        Place("Warden",new Vector3(1.09f,.055f,0),new Vector3(0,-31,0),1);
        Place("Rivet",new Vector3(-.576f,1.59f,0),new Vector3(3,-63,-23),2.27f);
        Place("Arc",new Vector3(-.597f,.57f,0),new Vector3(3,-54,-35),2.33f);
        cam.Render();
        RenderTexture.active=rt;
        tex.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);
        tex.Apply();
        System.IO.File.WriteAllBytes("Models.png",tex.EncodeToPNG());
    }
}
