using UnityEngine;
using UnityEngine.AI;
using UnityEditor;
using static UnityEngine.PrimitiveType;
public static partial class Room
{
    static GameObject Spawn(GameObject o,Vector3 pos)
    {
        var prefab=PrefabUtility.SaveAsPrefabAsset(o,Root+"Prefabs/"+o.name+".prefab");
        Object.DestroyImmediate(o);
        var instance=(GameObject)PrefabUtility.InstantiatePrefab(prefab);
        instance.transform.position=pos;
        return instance;
    }
    static GameObject Actor(bool small)
    {
        var o=Node(small?"Goblin":"Knight");
        float h=small?1.25f:2.2f, r=h*.245f;
        var v=Node("Visual",o.transform).transform;
        Shape(v,"Body",Capsule,new(0,h*.5f,0),Vector3.one*h*.5f,small?"69C934":"436FA0");
        Shape(v,"Facing",Cube,new(0,h*.68f,r),new(r*.55f,h*.12f,r*1.1f),small?"EBFF82":"FFBA46");
        if(small)
        {
            var motor=o.AddComponent<CharacterController>();
            motor.height=h; motor.radius=r; motor.center=Vector3.up*(h*.5f);
            motor.stepOffset=.22f;motor.skinWidth=.025f;motor.minMoveDistance=0;
            var g=o.AddComponent<Goblin>();
            g.hand=Node("Hand",o.transform).transform;
            g.hand.localPosition=new(.28f,.72f,.38f);
            g.offHand=Node("Offhand",o.transform).transform;
            g.offHand.localPosition=new(-.27f,.55f,.3f);
        }
        else
        {
            var c=o.AddComponent<CapsuleCollider>();
            c.radius=r;c.height=h;c.center=Vector3.up*(h*.5f);
            var agent=o.AddComponent<NavMeshAgent>();
            agent.radius=r;agent.height=h;agent.updateRotation=false;
        }
        return Spawn(o,new(0,small?0f:.02f,small?-8.45f:7.2f));
    }
    public static void Actors()
    {
        var g=Actor(true).GetComponent<Goblin>();
        g.opponent=Actor(false).transform;
        g.opponent.rotation=Quaternion.Euler(0,180,0);
        PrefabUtility.RecordPrefabInstancePropertyModifications(g);
        Camera.main.gameObject.AddComponent<BattleCamera>().player=g;
        Save();
    }
}
