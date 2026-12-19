using UnityEngine;
using UnityEditor;
using UnityEngine.AI;
using static UnityEngine.PrimitiveType;
public static partial class Room
{
    static void Scatter(Kind kind,float size,float mass,float quick,float charged,float damage,float push,params Vector2[] points)
    {
        var o=Node(kind==Kind.Kit?"Sword and Shield":kind.ToString());
        o.layer=6;
        var v=Node("Visual",o.transform).transform;
        var item=o.AddComponent<Prop>();
        item.kind=kind;item.quick=quick;item.charged=charged;item.damage=damage;item.push=push;
        item.radius=o.AddComponent<SphereCollider>().radius=size/2;
        var rb=o.AddComponent<Rigidbody>();
        rb.mass=mass;rb.collisionDetectionMode=CollisionDetectionMode.ContinuousSpeculative;
        rb.interpolation=RigidbodyInterpolation.Interpolate;
        switch(kind)
        {
            case Kind.Chicken:
                var agent=o.AddComponent<NavMeshAgent>();
                agent.enabled=false;agent.radius=.315f;agent.height=size;agent.baseOffset=size/2;agent.speed=2.4f;agent.angularSpeed=520;
                break;
            case Kind.Barrel:
                Shape(v,"Oak",Cylinder,Vector3.zero,new(size,.4f,size),"965125");
                foreach(float y in new[]{-.26f,.26f}) Shape(v,"Band",Cylinder,new(0,y,0),new(size+.02f,.035f,size+.02f),"39333B");
                break;
            case Kind.Crate:
                item.crateDrop=AssetDatabase.LoadAssetAtPath<GameObject>(Root+"Prefabs/Bomb.prefab").GetComponent<Prop>();
                AddArt(v,"crate",Vector3.zero,size);
                break;
            case Kind.Bomb:
                Shape(v,"Powder",Cube,Vector3.zero,Vector3.one*size,"171622");
                Shape(v,"Fuse",Cube,new(0,.27f,0),new(.08f,.2f,.08f),"FF5622");
                break;
            case Kind.Kit:
                Shape(v,"Blade",Cube,new(0,.24f,0),new(.1f,.84f,.065f),"DBF0FF").transform.localRotation=Quaternion.Euler(0,0,-28);
                Shape(v,"Guard",Cube,new(-.1f,.02f,0),new(.36f,.07f,.1f),"DA9837");
                item.shield=Node("Shield",o.transform).transform;
                Shape(item.shield,"Plate",Cube,Vector3.zero,new(.48f,.56f,.1f),"677F99");
                Shape(item.shield,"Boss",Sphere,new(0,0,.05f),Vector3.one*.2f,"FFCB59");
                break;
        }
        var prefab=PrefabUtility.SaveAsPrefabAsset(o,Root+"Prefabs/"+o.name+".prefab");
        Object.DestroyImmediate(o);
        if(kind==Kind.Chicken)BattleRigImport.ImportChicken();
        foreach(var point in points)
        {
            var instance=(GameObject)PrefabUtility.InstantiatePrefab(prefab);
            instance.transform.position=new(point.x,size/2+.02f,point.y);
        }
    }
    public static void Props()
    {
        Scatter(Kind.Kit,.6f,2,0,0,19,2,new Vector2(-1,-8.25f));
        Scatter(Kind.Chicken,.66f,.6f,7,16,4,1,new(2,-6),new(-6,1),new(4,6));
        Scatter(Kind.Barrel,.76f,7,5,11,30,10,new(1.8f,-8),new(-6,-4.6f),new(6,2),new(-8,7),new(8,-4),new(-3,8));
        Scatter(Kind.Bomb,.42f,1,5,13,42,11);
        Scatter(Kind.Crate,.62f,3,6,14,20,5,new(-2.6f,-7.8f),new(4.5f,-4),new(-4,3),new(-8,6),new(8,7),new(8,6.3f),new(-8,-2));
        Save();
    }
}
