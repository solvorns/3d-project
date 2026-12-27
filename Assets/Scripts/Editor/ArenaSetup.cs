using System;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

public static class ArenaSetup
{
    const string ScenePath = "Assets/Scenes/Arena.unity";
    static Transform geometry;

    static Material Paint(string name, string hex)
    {
        ColorUtility.TryParseHtmlString("#" + hex, out var color);
        var mat = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = color };
        AssetDatabase.CreateAsset(mat, "Assets/Resources/Materials/" + name + ".mat");
        return mat;
    }

    static void Block(string name, Material mat, float x, float y, float z,
        float width, float height, float depth, float slope = 0)
    {
        var obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
        obj.name = name;
        obj.transform.SetParent(geometry);
        obj.transform.position = new Vector3(x,y,z);
        obj.transform.localScale = new Vector3(width,height,depth);
        obj.transform.rotation = Quaternion.Euler(slope,0,0);
        obj.GetComponent<Renderer>().sharedMaterial = mat;
    }

    public static void Create()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath);
        if (UnityEngine.Object.FindObjectOfType<ArenaMatch>() != null)
            throw new InvalidOperationException("Arena already exists");
        if (!AssetDatabase.IsValidFolder("Assets/Resources/Materials"))
            AssetDatabase.CreateFolder("Assets/Resources","Materials");
        var floor = Paint("Stone","707C86");
        var wall = Paint("Steel","394857");
        var deck = Paint("Copper","C67540");
        var trim = Paint("Stripe","F6BA54");
        geometry = new GameObject("Courtyard").transform;
        Block("Floor",floor,0,-.5f,0,60,1,60);
        Block("Bridge",deck,0,3.7f,0,40,.6f,6);
        foreach (int i in new[]{-1,1})
        {
            Block("Boundary",wall,30*i,4,0,1,8,61);
            Block("Boundary",wall,0,4,30*i,60,8,1);
            Block("Gallery",deck,21*i,3.7f,0,8,.6f,10);
            // Rise 4 m over 12 m. Offset the centre so the upper face meets both floors.
            Block("Ramp",deck,21*i,1.684f,11,6,.6f,Mathf.Sqrt(160),Mathf.Atan(1f/3)*Mathf.Rad2Deg);
            Block("Gallery support",wall,21*i,1.7f,0,4,3.4f,6);
            foreach (int j in new[]{-1,1})
            {
                Block("Corridor",wall,10*i,2.6f,19*j,12,5.2f,2);
                Block("Divider",wall,15*i,2.6f,11*j,2,5.2f,9);
                Block("Pillar",wall,8*i,2.5f,8*j,3,5,3);
                Block("Band",trim,8*i,3.8f,8*j,3.05f,.3f,3.05f);
                Block("Cover",deck,21*i,1,21*j,4,2,2);
                Block("Bridge pier",wall,12*i,1.7f,2*j,2,3.4f,1);
            }
        }
        var surface = geometry.gameObject.AddComponent<NavMeshSurface>();
        surface.collectObjects = CollectObjects.Children;
        surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
        Physics.SyncTransforms();
        surface.BuildNavMesh();
        AssetDatabase.CreateAsset(surface.navMeshData,"Assets/Scenes/Navigation/Courtyard.asset");
        var starts = new Transform[8];
        int k = 0;
        foreach (int i in new[]{-1,1})
        foreach (int j in new[]{-1,1})
        foreach (var pos in new[]{new Vector3(i*10,0,j*25),new Vector3(i*27,0,j*12)})
        {
            var point = new GameObject("Spawn " + k).transform;
            point.position = pos;
            starts[k++] = point;
        }
        var match = new GameObject("Match").AddComponent<ArenaMatch>();
        SaveCourtyard(match,geometry.gameObject,starts);
        Camera.main.transform.SetPositionAndRotation(new Vector3(0,10,-27),Quaternion.Euler(18,0,0));
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene)) throw new Exception("Save failed");
        AssetDatabase.SaveAssets();
    }

    public static void SaveCourtyard(ArenaMatch match, GameObject arena, Transform[] starts)
    {
        Transform Point(string name,float x,float y,float z)
        {
            var point = new GameObject(name).transform;
            point.SetParent(arena.transform,false);
            point.localPosition = new Vector3(x,y,z);
            return point;
        }

        var map = arena.AddComponent<ArenaMap>();
        foreach(var point in starts) point.SetParent(arena.transform,true);
        Array.Resize(ref starts,11);
        starts[8] = Point("Spawn 8",0,0,13);
        starts[9] = Point("Spawn 9",0,0,-10);
        starts[10] = Point("Spawn 10",21,0,-12);
        map.starts = starts;
        map.health = new[]{Point("Health 0",0,0,25),Point("Health 1",-26,0,-6),Point("Health 2",26,0,-6)};
        map.bullets = new[]{Point("Bullets 0",-21,4,2),Point("Bullets 1",21,4,2)};
        map.plasma = new[]{Point("Plasma 0",0,4,0),Point("Plasma 1",0,0,-16)};
        map.shells = new[]{Point("Shells 0",-10,4,0),Point("Shells 1",10,4,0)};
        PrefabUtility.SaveAsPrefabAssetAndConnect(arena,"Assets/Resources/Maps/Courtyard.prefab",InteractionMode.AutomatedAction);
        match.courtyard = arena.GetComponent<ArenaMap>();
    }
}
