using UnityEngine;
using UnityEngine.AI;

public class ChickenMotion : MonoBehaviour
{
    Prop prop;
    NavMeshAgent agent;
    Transform visual;
    readonly Transform[] bone=new Transform[21];
    readonly Quaternion[] rest=new Quaternion[21];
    Vector3 hip;
    float step,walk,flight,beat,nextFeather;
    Quaternion heading=Quaternion.identity;
    ChickenConfetti plume;

    void Awake()
    {
        prop=GetComponent<Prop>();
        agent=GetComponent<NavMeshAgent>();
        visual=transform.Find("Visual");
        foreach(var t in visual.GetComponentInChildren<SkinnedMeshRenderer>().bones)
        {
            int i=int.Parse(t.name.Substring(5));
            bone[i]=t;
            rest[i]=Quaternion.Inverse(visual.rotation)*t.rotation;
        }
        hip=bone[0].localPosition;
        plume=gameObject.AddComponent<ChickenConfetti>();
    }

    public void TakeOff(Vector3 velocity)
    {
        var flat=Vector3.ProjectOnPlane(velocity,Vector3.up);
        heading=flat.sqrMagnitude>.001f?Quaternion.LookRotation(flat):transform.rotation;
        beat=0;
        nextFeather=.045f;
        plume.Burst();
    }

    // The imported joint axes differ on each side. Pose in model space.
    void Bend(int i,float pitch,float roll=0)
    {
        var axis=Quaternion.Inverse(rest[i]);
        bone[i].localRotation=bone[i].localRotation*Quaternion.AngleAxis(pitch,axis*Vector3.right)
            *Quaternion.AngleAxis(roll,axis*Vector3.forward);
    }
    readonly Quaternion[] bind=new Quaternion[21];
    void Start()
    {
        for(int i=0;i<bone.Length;i++)bind[i]=bone[i].localRotation;
    }
    void LateUpdate()
    {
        float dt=Time.deltaTime;
        bool flying=prop.Airborne;
        float speed=agent.enabled && agent.isOnNavMesh?agent.velocity.magnitude:0;
        walk=Mathf.MoveTowards(walk,Mathf.Clamp01(speed*3),dt*14);
        step+=Mathf.Min(speed/.34f,6)*dt*2*Mathf.PI;
        flight=Mathf.MoveTowards(flight,flying?1:0,dt*10);
        beat+=dt*(flying?14:prop.Held?19:4);
        if(flying && (nextFeather-=dt)<=0){plume.Emit(false);nextFeather=.045f;}
        for(int i=0;i<bone.Length;i++)bone[i].localRotation=bind[i];
        float swing=Mathf.Sin(step)*walk, bob=Mathf.Abs(swing), flap=Mathf.Cos(beat);
        float tuck=prop.Held?1:flight;
        visual.rotation=Quaternion.Slerp(transform.rotation,heading,flight);
        bone[0].localPosition=hip+Vector3.up*(bob*.055f+.012f*Mathf.Sin(Time.time*4));
        Bend(0,-13*flight,5*swing+6*flight*Mathf.Sin(beat*.5f));
        Bend(14,9*bob-18*tuck+4*flap);
        Bend(11,10*flap+12*tuck);
        for(int side=0;side<2;side++)
        {
            int leg=side==0?5:9;
            float sign=side==0?-1:1;
            float lift=Mathf.Max(0,-sign*Mathf.Cos(step))*walk;
            Bend(leg,sign*swing*34+lift*13+42*tuck);
            Bend(leg-1,-lift*32+18*tuck);
            Bend(leg-2,-sign*swing*34+lift*19-25*tuck);
            int wing=side==0?17:20;
            float spread=prop.Held?18+12*flap:flight*(62+12*flap)+bob*6;
            Bend(wing,0,-sign*spread);
            Bend(wing-1,0,-sign*spread*.55f);
        }
    }
}
