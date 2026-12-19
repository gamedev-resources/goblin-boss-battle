using UnityEngine;
using UnityEngine.AI;

public enum Kind { Chicken, Barrel, Crate, Bomb, Kit }

public partial class Prop : MonoBehaviour
{
    public Kind kind;
    public Transform shield;
    public float radius=.25f,quick=6,charged=14,damage=18,push=5;
    public bool Held {get;private set;}
    public bool Airborne=>airborne;
    Rigidbody body;
    RigidbodyInterpolation freeInterpolation;
    Collider shape;
    BoxCollider pinContact,wheelContact;
    NavMeshAgent agent;
    Transform pin;
    Pose restingPin,restingWheel;
    void Awake()
    {
        body=GetComponent<Rigidbody>();
        shape=GetComponent<Collider>();
        agent=GetComponent<NavMeshAgent>();
        if(kind==Kind.Kit)
        {
            pin=transform.Find("Visual/rolling_pin");
            restingPin=new Pose(pin.localPosition,pin.localRotation);
            restingWheel=new Pose(shield.localPosition,shield.localRotation);
            pinContact=FitContact(pin.GetComponent<MeshFilter>());
            wheelContact=FitContact(shield.GetComponentInChildren<MeshFilter>());
            shape.enabled=false;
        }
    }
    BoxCollider FitContact(MeshFilter mesh)
    {
        var bounds=mesh.sharedMesh.bounds;
        var toProp=transform.worldToLocalMatrix*mesh.transform.localToWorldMatrix;
        var contact=new Bounds(toProp.MultiplyPoint3x4(bounds.center),Vector3.zero);
        for(int i=0;i<8;i++)
        {
            var corner=new Vector3((i&1)==0?bounds.min.x:bounds.max.x,
                (i&2)==0?bounds.min.y:bounds.max.y,(i&4)==0?bounds.min.z:bounds.max.z);
            contact.Encapsulate(toProp.MultiplyPoint3x4(corner));
        }
        var box=gameObject.AddComponent<BoxCollider>();
        box.center=contact.center;
        box.size=contact.size;
        return box;
    }
    void SetContactEnabled(bool enabled)
    {
        if(pinContact)
            pinContact.enabled=wheelContact.enabled=enabled;
        else
            shape.enabled=enabled;
    }
    public void Attach(Goblin g)
    {
        Held=true;
        airborne=false;
        if(kind==Kind.Bomb && countdown<=0) countdown=fuse;
        if(agent) agent.enabled=false;
        // While parented, only the hand should drive the rendered pose.
        freeInterpolation=body.interpolation;
        body.interpolation=RigidbodyInterpolation.None;
        body.isKinematic=true;
        SetContactEnabled(false);
        transform.SetParent(g.hand,false);
        transform.localPosition=Vector3.zero;
        transform.localRotation=Quaternion.identity;
        if(shield)
        {
            shield.SetParent(g.offHand,false);
            shield.SetLocalPositionAndRotation(Vector3.zero,Quaternion.identity);
            // The handle centre is 35 cm behind the pin centre along its long axis.
            pin.SetLocalPositionAndRotation(Vector3.right*.35f,Quaternion.Euler(0,90,0));
        }
    }
    public void Release(Vector3 origin,Vector3 velocity,Quaternion carrierRotation)
    {
        Held=false;
        if(shield)
        {
            shield.SetParent(transform,false);
            shield.SetLocalPositionAndRotation(restingWheel.position,restingWheel.rotation);
            pin.SetLocalPositionAndRotation(restingPin.position,restingPin.rotation);
        }
        transform.SetParent(null);
        var rotation=shield?carrierRotation:transform.rotation;
        transform.SetPositionAndRotation(origin,rotation);
        body.position=origin;
        body.rotation=rotation;
        SetContactEnabled(true);
        body.isKinematic=false;
        body.interpolation=freeInterpolation;
        body.linearVelocity=velocity;
        Launch(velocity);
        if(kind==Kind.Chicken && airborne)GetComponent<ChickenMotion>().TakeOff(velocity);
    }
    partial void Launch(Vector3 velocity);
}
