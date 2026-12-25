using System.Linq;
using UnityEngine;
using UnityEngine.AI;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;

public static class FoundryBuilder
{
    const string Folder="Assets/Foundry";
    static Transform root;
    static Material steel, floor, dark, rust, gold, cyan, white, blue;
    static readonly int[] Signs={-1,1};

    static Transform Part(Material mat,float x,float y,float z,float w,float h,float d,
        bool solid=true,PrimitiveType shape=PrimitiveType.Cube)
    {
        var obj=GameObject.CreatePrimitive(shape);
        obj.name=mat.name;
        obj.transform.SetParent(root,false);
        obj.transform.localPosition=new Vector3(x,y,z);
        obj.transform.localScale=new Vector3(w,shape==PrimitiveType.Cylinder?h/2:h,d);
        obj.GetComponent<MeshRenderer>().sharedMaterial=mat;
        if(!solid) Object.DestroyImmediate(obj.GetComponent<Collider>());
        return obj.transform;
    }

    static GameObject Module(string name,System.Action build)
    {
        var parent=root;
        root=new GameObject(name).transform;
        build();
        var prefab=PrefabUtility.SaveAsPrefabAsset(root.gameObject,Folder+"/"+name+".prefab");
        Object.DestroyImmediate(root.gameObject);
        root=parent;
        return prefab;
    }

    static void Put(GameObject prefab,float x,float z,float yaw=0,float y=0)
    {
        var t=((GameObject)PrefabUtility.InstantiatePrefab(prefab,root)).transform;
        t.localPosition=new Vector3(x,y,z);
        t.localRotation=Quaternion.Euler(0,yaw,0);
    }

    static void Freight(Material paint,bool open)
    {
        if(!open) Part(paint,0,1.6f,0,8,3.2f,3.6f);
        Part(dark,0,3.15f,0,8.2f,.2f,3.85f,open);
        foreach(int s in Signs)
        {
            if(open) Part(paint,0,1.55f,s*1.72f,8,3.1f,.2f);
            for(int i=-5;i<=5;i++)
                Part(paint,i*.7f,1.55f,s*1.82f,.24f,3,.18f,false);
            Part(dark,0,.14f,s*1.83f,8,.28f,.22f,false);
            Part(white,-2.5f,2.38f,s*1.93f,2,.32f,.05f,false);
            foreach(int j in Signs)
                Part(gold,3.9f*j,1.55f,s*1.8f,.2f,3.1f,.26f,false);
        }
    }

    static Transform[] Points(string label,params Vector3[] coords)
    {
        return coords.Select((p,i)=>{
            var t=new GameObject(label+" "+i).transform;
            t.SetParent(root,false);
            t.position=p;
            return t;
        }).ToArray();
    }

    public static void Build()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
        if(!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets","Foundry");
        Material Mat(string name)=>AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/"+name+".mat")
            ?? Resources.Load<Material>("Armory/"+name);
        steel=Mat("Steel"); floor=Mat("Stone"); dark=Mat("Carbon"); rust=Mat("Copper");
        gold=Mat("Stripe"); cyan=Mat("Ion"); white=Mat("Ceramic"); blue=Mat("Marine");
        var map=new GameObject("Foundry").AddComponent<Foundry>();
        root=map.transform;
        var freight=Module("Freight",()=>Freight(rust,false));
        var tunnel=Module("OpenFreight",()=>Freight(blue,true));
        var crate=Module("Crate",()=>{
            Part(rust,0,.6f,0,2,1.2f,2);
            foreach(int s in Signs)
            {
                Part(dark,.73f*s,.61f,0,.16f,1.25f,2.04f,false);
                Part(gold,0,.68f,s*1.02f,.9f,.18f,.04f,false);
            }
        });
        var tank=Module("Boiler",()=>{
            Part(steel,0,4,0,5,8,5,true,PrimitiveType.Cylinder);
            foreach(float y in new[]{.5f,2.4f,6.6f,7.8f})
                Part(y==6.6f?cyan:dark,0,y,0,5.25f,.34f,5.25f,false,PrimitiveType.Cylinder);
            Part(rust,0,9,0,2,2,2,false,PrimitiveType.Cylinder);
            Part(dark,0,10,0,2.4f,.35f,2.4f,false,PrimitiveType.Cylinder);
        });
        var slope=Module("Incline",()=>{
            var rot=Quaternion.Euler(Mathf.Atan(1f/3)*Mathf.Rad2Deg,0,0);
            Part(steel,0,1.684f,0,6,.6f,Mathf.Sqrt(160)).rotation=rot;
            foreach(int s in Signs)
                Part(gold,s*2.83f,2.01f,0,.26f,.035f,12.6f,false).rotation=rot;
        });
        var pier=Module("Pier",()=>{
            Part(steel,0,1.8f,0,2.4f,3.6f,2.4f);
            Part(dark,0,.4f,0,2.6f,.8f,2.6f,false);
            Part(gold,0,2.7f,0,2.44f,.45f,2.44f,false);
        });

        // South service trench. The roof doubles as the courtyard floor.
        Part(floor,0,-.5f,7,90,1,76);
        Part(floor,0,-.5f,-41,90,1,8);
        Part(floor,0,-.4f,-34,24,.8f,6);
        Part(steel,0,-4.5f,-34,24,1,6);
        foreach(int s in Signs)
        {
            Part(floor,34.5f*s,-.5f,-34,21,1,6);
            Part(steel,0,-2,-34+s*3.1f,48,4,.2f);
            Put(slope,s*18,-34,-90*s,-4);
            Part(cyan,0,-1,-34+s*2.9f,24,.12f,.12f,false);
            Part(gold,s*18,.01f,-30.7f,12,.02f,.35f,false);
            Part(gold,s*18,.01f,-37.3f,12,.02f,.35f,false);
        }
        foreach(int s in Signs)
        {
            Part(steel,45*s,5,0,1,10,91);
            Part(steel,0,5,45*s,90,10,1);
            for(int i=-40;i<=40;i+=10)
            {
                Part(dark,44.4f*s,5,i,.65f,11,1.1f);
                Part(dark,i,5,44.4f*s,1.1f,11,.65f);
                Part(cyan,44*s,7,i,.2f,.42f,2,false);
                Part(gold,i,7,44*s,2,.42f,.2f,false);
                Part(steel,i,6,56*s,9,14+(i+40)%13,8,false);
            }
            // Two long bridges and two side galleries, deck at 4 m.
            Part(rust,0,3.7f,s*10,40,.6f,6);
            Part(rust,s*17,3.7f,0,6,.6f,14);
            foreach(int j in Signs)
            {
                Put(pier,s*17,j*10);
                Put(pier,s*6,j*10);
                Part(gold,0,4.01f,s*10+j*2.8f,28,.02f,.23f,false);
                Part(dark,0,3.56f,s*10+j*3,40,.34f,.15f,false);
            }
            Put(slope,0,s*19,s==1?0:180);
            Put(slope,s*26,s*10,90*s);
            Part(steel,s*9,4.8f,s*12,6,1.6f,1);
            Part(cyan,s*9,5.48f,s*12,6.04f,.16f,1.04f,false);
            Put(crate,s*17,-s*4,0,4);
            Put(freight,s*10,-s*1,90);
            Put(crate,s*7,-s*3);
            Put(crate,s*9,s*18);
            Part(steel,s*10,2.5f,s*22,9,5,1.5f);
            Put(freight,s*11,-s*21);
        }
        // West cargo lanes, east boiler yard.
        Put(tunnel,-30,1,90);
        Put(freight,-38,-8,90);
        Put(freight,-25,-21);
        Put(freight,-34,20);
        Put(tunnel,-24,29);
        Put(crate,-33,-3);
        Put(crate,-28,17);
        Put(crate,-28,17,0,1.2f);
        Put(crate,-26,17);
        foreach(int z in new[]{-22,-5,21,35})
        {
            Put(tank,26,z);
            Put(tank,37,z-3);
            Part(rust,31.5f,7.5f,z-1.5f, .85f,11.4f,.85f,false,PrimitiveType.Cylinder)
                .rotation=Quaternion.Euler(0,15,-90);
        }
        Put(tunnel,32,-14);
        Put(crate,34,2);
        Put(freight,16,30,90);
        Put(tunnel,0,-29);
        Put(crate,-6,-27);
        Put(freight,9,-40);
        Put(tank,-34,-30);
        // North loading hall with three entrances and a rear exit.
        Part(dark,0,8,35,25,.6f,16);
        foreach(int s in Signs)
        {
            Part(steel,s*8,4,28,8,8,1);
            Part(steel,s*8,4,40,8,8,1);
            Part(steel,s*12,4,37,1,8,7);
            Part(gold,s*8,6,27.4f,8,.6f,.2f,false);
            Put(crate,6*s,35);
            Put(crate,6*s,35,0,1.2f);
        }
        Part(cyan,0,7.6f,35,1,.1f,13,false);
        map.starts=Points("Start",new Vector3(-21,0,-17),new Vector3(-39,0,29),
            new Vector3(33,0,26),new Vector3(0,0,39),new Vector3(31,0,-30),
            new Vector3(-39,0,-20),new Vector3(-39,0,6),new Vector3(9,0,34),
            new Vector3(40,0,4),new Vector3(-9,0,-40));
        map.health=Points("Health",new Vector3(0,-4,-34),new Vector3(-37,0,13),
            new Vector3(39,0,-16),new Vector3(0,0,36));
        map.bullets=Points("Bullets",new Vector3(-17,4,0),new Vector3(17,4,0),
            new Vector3(-27,0,-14),new Vector3(32,0,15),new Vector3(0,0,-29));
        map.plasma=Points("Plasma",new Vector3(0,4,10),new Vector3(0,4,-10),
            new Vector3(0,0,0),new Vector3(-24,0,29));
        var surface=map.gameObject.AddComponent<NavMeshSurface>();
        surface.collectObjects=CollectObjects.Children;
        surface.useGeometry=NavMeshCollectGeometry.PhysicsColliders;
        Physics.SyncTransforms();
        surface.BuildNavMesh();
        AssetDatabase.CreateAsset(surface.navMeshData,Folder+"/Routes.asset");
        PrefabUtility.SaveAsPrefabAsset(map.gameObject,"Assets/Resources/Foundry.prefab");
        AssetDatabase.SaveAssets();
        Check(map);
    }

    public static void Check(Foundry map)
    {
        var path=new NavMeshPath();
        foreach(var start in map.starts)
        foreach(var goal in map.health.Concat(map.bullets).Concat(map.plasma))
        {
            if(!NavMesh.CalculatePath(start.position,goal.position,NavMesh.AllAreas,path)
                || path.status!=NavMeshPathStatus.PathComplete)
                throw new System.Exception("Blocked: "+start.name+" to "+goal.name);
        }
        Debug.Log("PASS: Foundry routes");
    }
}
