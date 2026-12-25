using UnityEngine;
using UnityEditor.SceneManagement;

public static class JumpCheck
{
    static Vector3 Direction(Vector3 origin,float time)
    {
        if(time>.48f) return Vector3.zero;
        if(origin.z<0) return Vector3.forward;
        if(origin.z==2) return Vector3.right*Mathf.Sign(origin.x);
        if(origin.z>3 && origin.z<4) return Vector3.back;
        return Vector3.zero;
    }

    public static void Run()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Arena.unity");
        var f=new GameObject("Probe").AddComponent<Fighter>();
        var body=f.gameObject.AddComponent<CharacterController>();
        body.height=1.8f;
        body.center=Vector3.up*.9f;
        body.radius=.4f;
        body.stepOffset=.32f;
        int failed=0, total=0;
        foreach(int hz in new[]{30,60,144,240,500})
        foreach(Vector3 origin in new[]{Vector3.zero,new Vector3(12,0,0),new Vector3(21,0,6),new Vector3(21,0,8),new Vector3(0,0,-4),new Vector3(0,0,-5),new Vector3(10.3f,0,2),new Vector3(-10.3f,0,2),new Vector3(-21,0,7),new Vector3(0,0,3.2f)})
        {
            body.enabled=false;
            f.Spawn(origin);
            Physics.SyncTransforms();
            float dt=1f/hz;
            for(int i=0;i<5;i++) f.Simulate(Vector3.zero,false,dt);
            float peak=-1;
            bool landed=false;
            for(int i=0;i<hz*2;i++)
            {
                f.Simulate(Direction(origin,i*dt),i==0,dt);
                peak=Mathf.Max(peak,f.transform.position.y);
                if(body.isGrounded && peak>.3f) landed=true;
                if(landed && f.transform.position.y>.16f) throw new System.Exception("Repeated jump");
            }
            total++;
            if(!landed || peak>1.55f || f.transform.position.y>.13f || peak<.35f || !body.isGrounded)
            {
                Debug.LogWarning($"STUCK {hz}Hz {origin} peak {peak} end {f.transform.position}");
                failed++;
            }
            if(hz==60) Debug.Log($"Sample {origin} peak {peak} end {f.transform.position.y}");
        }
        // Force a low ceiling by starting the jump under the sloped ramp.
        body.enabled=false;
        f.Spawn(new Vector3(21,0,8));
        f.Simulate(Vector3.zero,false,.02f);
        bool head=false;
        for(int i=0;i<100;i++)
        {
            f.Simulate(Vector3.zero,i==0,.01f);
            head |= (body.collisionFlags & CollisionFlags.Above)!=0;
        }
        if(!head || !body.isGrounded) throw new System.Exception("Ceiling contact did not end on floor");
        Debug.Log("PASS: landed after ceiling collision");

        var cam=Camera.main;
        var enemy=new GameObject("Target").AddComponent<Fighter>();
        enemy.hp=50;
        enemy.agent=enemy.gameObject.AddComponent<UnityEngine.AI.NavMeshAgent>();
        enemy.agent.enabled=false;
        var box=enemy.gameObject.AddComponent<CapsuleCollider>();
        box.height=1.84f;
        box.radius=.45f;
        box.center=Vector3.up*.92f;
        cam.transform.SetPositionAndRotation(new Vector3(0,1.55f,-6),Quaternion.identity);
        enemy.transform.position=new Vector3(0,0,2);
        Physics.SyncTransforms();
        if(!ArenaHud.Visible(cam,enemy,out _)) throw new System.Exception("Visible target lost");
        enemy.transform.position=new Vector3(0,0,-10);
        Physics.SyncTransforms();
        if(ArenaHud.Visible(cam,enemy,out _)) throw new System.Exception("Behind camera");
        cam.transform.position=new Vector3(8,1.55f,-14);
        enemy.transform.position=new Vector3(8,0,-4);
        Physics.SyncTransforms();
        if(ArenaHud.Visible(cam,enemy,out _)) throw new System.Exception("Visible through pillar");
        Debug.Log("PASS: enemy HP visibility and occlusion");
        Debug.Log($"JUMPS {total-failed}/{total}");
        if(failed>0) throw new System.Exception("Jump check failed");
    }
}
