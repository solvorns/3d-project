using UnityEngine;

// Short feedback cues generated once per scene, shared by every fighter.
public class ArenaAudio : MonoBehaviour
{
    AudioClip shot, buck, pulse, impact, pickup, empty, explosion, latch;

    void Awake()
    {
        shot=Tone("Rivet",.11f,165,48,.65f);
        buck=Tone("Buck",.34f,118,32,.78f);
        pulse=Tone("Arc",.33f,820,75,.08f);
        impact=Tone("Hit",.08f,1460,760,.16f);
        pickup=Tone("Supply",.21f,520,1150,0);
        empty=Tone("Dry",.055f,185,115,.24f);
        latch=Tone("Magazine",.13f,460,190,.48f);
        explosion=Tone("Blast",.45f,115,30,.63f);
    }

    AudioClip Tone(string label,float seconds,float start,float end,float noise)
    {
        const int rate=24000;
        float[] data=new float[(int)(rate*seconds)];
        var random=new System.Random(33);
        float phase=0;
        for(int i=0;i<data.Length;i++)
        {
            float t=(float)i/data.Length;
            phase+=2*Mathf.PI*Mathf.Lerp(start,end,Mathf.Sqrt(t))/rate;
            float wave=Mathf.Lerp(Mathf.Sin(phase),2*(float)random.NextDouble()-1,noise);
            data[i]=wave*Mathf.Min(1,i/50f)*(1-t)*(1-t);
        }
        var clip=AudioClip.Create(label,data.Length,1,rate,false);
        clip.SetData(data,0);
        return clip;
    }

    public void Fire(Fighter fighter,Gun gun)
    {
        fighter.sound.PlayOneShot(gun==Gun.Buck ? buck : gun==Gun.Arc ? pulse : shot,fighter.weapon ? .29f : .18f);
    }
    public void Hit(Fighter fighter) => fighter.sound.PlayOneShot(impact,.21f);
    public void Collect(Fighter fighter) => fighter.sound.PlayOneShot(pickup,.28f);
    public void Empty(Fighter fighter) => fighter.sound.PlayOneShot(empty,.27f);
    public void Reload(Fighter fighter,bool ready) => fighter.sound.PlayOneShot(ready?latch:empty,.36f);
    public void Blast(Vector3 position)
    {
        var obj=new GameObject("Blast");
        obj.transform.position=position;
        GetComponent<ArenaMatch>().Track(obj);
        var source=obj.AddComponent<AudioSource>();
        source.spatialBlend=1;
        source.minDistance=5;
        source.PlayOneShot(explosion,.5f);
        Destroy(obj,.5f);
    }

    void OnDestroy()
    {
        foreach(var clip in new[]{shot,buck,pulse,impact,pickup,empty,explosion,latch}) Destroy(clip);
    }
}
