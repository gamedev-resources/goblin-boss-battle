using UnityEngine;

// World-space particles stay behind even if the bird is picked up again.
public class ChickenConfetti : MonoBehaviour
{
    Mesh feather,heart;
    Material ivory,pink;
    struct Particle
    {
        public Vector3 origin,velocity;
        public float age,life,angle,spin;
        public bool heart;
    }
    readonly Particle[] pool=new Particle[40];
    int cursor;
    internal static Mesh Shape(Vector3[] rim)
    {
        var vertices=new Vector3[rim.Length+1];
        rim.CopyTo(vertices,1);
        var triangles=new int[rim.Length*3];
        for(int i=0;i<rim.Length;i++)
        {
            triangles[i*3+1]=i+1;
            triangles[i*3+2]=(i+1)%rim.Length+1;
        }
        return new Mesh{vertices=vertices,triangles=triangles};
    }
    internal static Mesh Feather()=>Shape(new Vector3[]{
        new(-.08f,-.58f),new(-.05f,-.32f),new(-.22f,-.22f),new(-.13f,-.19f),
        new(-.26f,-.11f),new(-.28f,.02f),new(-.12f,.06f),new(-.26f,.1f),
        new(-.2f,.27f),new(-.08f,.42f),new(.1f,.54f),new(.19f,.49f),
        new(.24f,.34f),new(.21f,.18f),new(.09f,.1f),new(.23f,.13f),
        new(.2f,-.04f),new(.09f,-.12f),new(.18f,-.1f),new(.11f,-.24f),
        new(-.01f,-.32f),new(-.04f,-.58f)});
    void Awake()
    {
        feather=Feather();
        heart=Shape(new Vector3[]{new(0,.24f),new(.22f,.44f),new(.45f,.36f),new(.52f,.1f),
            new(.4f,-.15f),new(0,-.52f),new(-.4f,-.15f),new(-.52f,.1f),new(-.45f,.36f),new(-.22f,.44f)});
        ivory=new Material(Shader.Find("Universal Render Pipeline/Unlit")){color=Color.white};
        ivory.SetFloat("_Cull",0);
        pink=new Material(ivory){color=new Color(1,.08f,.24f)};
    }
    public void Burst()
    {
        for(int i=0;i<10;i++)Emit(false);
        Emit(true);
    }
    public void Scatter()
    {
        var drift=Random.insideUnitCircle*.85f;
        for(int i=0;i<28;i++)
        {
            var spread=Random.insideUnitCircle*3.5f+drift;
            pool[cursor]=new Particle{
                origin=transform.position+Random.insideUnitSphere*.09f,
                velocity=new(spread.x,Random.Range(.45f,3.7f),spread.y),
                life=Random.Range(.72f,1.48f),angle=Random.value*10,
                spin=Random.Range(5f,15f)*(Random.value<.5f?-1:1)};
            cursor=(cursor+1)%pool.Length;
        }
    }
    public void Emit(bool love)
    {
        float a=cursor*2.4f;
        pool[cursor]=new Particle{
            origin=transform.position+Vector3.up*(love?.26f:.04f),
            velocity=love?Vector3.up*.66f:new Vector3(Mathf.Cos(a),.75f+.45f*Mathf.Sin(a*3),Mathf.Sin(a)),
            life=love?.72f:1.1f+.25f*Mathf.Cos(a),angle=a,spin=10,heart=love};

        cursor=(cursor+1)%pool.Length;
    }
    void LateUpdate()
    {
        var cam=Camera.main;
        if(!cam)return;
        for(int i=0;i<pool.Length;i++)
        {
            ref var p=ref pool[i];
            if(p.age>=p.life)continue;
            float t=p.age+=Time.deltaTime,u=t/p.life;
            var pos=p.origin+p.velocity*(p.heart?t:(1-Mathf.Exp(-4*t))*.25f);
            float angle=p.angle+t*p.spin;
            if(!p.heart)
                pos+=Vector3.down*(.74f*t*t)+cam.transform.right*(.09f*Mathf.Sin(angle));
            float size=(p.heart?.165f:.135f)*Mathf.Clamp01((1-u)*4);
            var rot=cam.transform.rotation*Quaternion.Euler(0,p.heart?0:55*Mathf.Sin(angle),p.heart?0:angle*36);
            Graphics.DrawMesh(p.heart?heart:feather,Matrix4x4.TRS(pos,rot,Vector3.one*size),
                p.heart?pink:ivory,0,null,0,null,false,false);
        }
    }
    void OnDestroy()
    {
        Destroy(feather);Destroy(heart);Destroy(ivory);Destroy(pink);
    }
}

