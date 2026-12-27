using System;
using UnityEngine;

public enum Bind { Forward, Back, Left, Right, Jump, Scores, Fire, Reload, Rivet, Arc, Switch, Buck }

[Serializable]
public sealed class ArenaControls
{
    const string Pref="Arena.Controls.v1";
    static readonly KeyCode[] Candidates=(KeyCode[])Enum.GetValues(typeof(KeyCode));

    // Adjacent slots are the primary and optional alternate key for each action.
    [SerializeField] KeyCode[] keys={
        KeyCode.W,KeyCode.UpArrow, KeyCode.S,KeyCode.DownArrow,
        KeyCode.A,KeyCode.LeftArrow, KeyCode.D,KeyCode.RightArrow,
        KeyCode.Space,KeyCode.None, KeyCode.Tab,KeyCode.None,
        KeyCode.Mouse0,KeyCode.None, KeyCode.R,KeyCode.None,
        KeyCode.Alpha1,KeyCode.None, KeyCode.Alpha2,KeyCode.None,
        KeyCode.Q,KeyCode.None, KeyCode.Alpha3,KeyCode.None
    };
    public bool wheel=true;
    public KeyCode this[int slot] => keys[slot];

    public ArenaControls Copy() => new ArenaControls { keys=(KeyCode[])keys.Clone(), wheel=wheel };

    public static ArenaControls Load()
    {
        return Decode(PlayerPrefs.GetString(Pref,""));
    }

    public static ArenaControls Decode(string json)
    {
        var result=new ArenaControls();
        if(string.IsNullOrEmpty(json)) return result;
        int length=result.keys.Length;
        try { JsonUtility.FromJsonOverwrite(json,result); }
        catch(ArgumentException) { return new ArenaControls(); }
        // Older profiles end with Switch. Keep existing bindings, including a remapped 3.
        if(result.keys?.Length==length-2)
        {
            var key=Array.IndexOf(result.keys,KeyCode.Alpha3)<0 ? KeyCode.Alpha3 :
                Array.Find(Candidates,k=>Allowed(k) && k>=KeyCode.Alpha4 && result.UsedBy(k)<0);
            Array.Resize(ref result.keys,length);
            result.keys[length-2]=key;
        }
        if(result.keys==null || result.keys.Length!=length) return new ArenaControls();
        for(int i=0;i<length;i++)
        {
            var key=result.keys[i];
            if(key==KeyCode.None && i%2==1) continue;
            if(!Allowed(key) || Array.IndexOf(result.keys,key)!=i) return new ArenaControls();
        }
        return result;
    }

    public void Save()
    {
        PlayerPrefs.SetString(Pref,JsonUtility.ToJson(this));
        PlayerPrefs.Save();
    }

    static bool Allowed(KeyCode key) => key>KeyCode.None && key<=KeyCode.Mouse6 &&
        key!=KeyCode.Escape && Enum.IsDefined(typeof(KeyCode),key);

    public static KeyCode ReadPress()
    {
        foreach(var key in Candidates)
            if(key>KeyCode.None && key<=KeyCode.Mouse6 && key!=KeyCode.Escape && Input.GetKeyDown(key))
                return key;
        return KeyCode.None;
    }

    public int UsedBy(KeyCode key) => Array.IndexOf(keys,key);

    public bool Assign(int slot,KeyCode key)
    {
        if(key==KeyCode.None)
        {
            if(slot%2==0) return false;
            keys[slot]=key;
            return true;
        }
        if(!Allowed(key)) return false;
        int other=UsedBy(key);
        if(other>=0)
        {
            if(keys[slot]==KeyCode.None && other%2==0) return false;
            keys[other]=keys[slot];
        }
        keys[slot]=key;
        return true;
    }

    public bool Pressed(Bind action)
    {
        int i=2*(int)action;
        return Input.GetKeyDown(keys[i]) || (keys[i+1]!=KeyCode.None && Input.GetKeyDown(keys[i+1]));
    }

    public bool Held(Bind action)
    {
        int i=2*(int)action;
        return Input.GetKey(keys[i]) || (keys[i+1]!=KeyCode.None && Input.GetKey(keys[i+1]));
    }

    int Axis(Bind positive,Bind negative) => (Held(positive)?1:0)-(Held(negative)?1:0);
    public Vector3 Movement => new Vector3(Axis(Bind.Right,Bind.Left),0,Axis(Bind.Forward,Bind.Back));
}
