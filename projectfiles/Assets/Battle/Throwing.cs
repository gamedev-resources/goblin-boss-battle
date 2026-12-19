using UnityEngine;
using UnityEngine.InputSystem;

public partial class Goblin
{
    public Material arcMaterial;
    public float chargeTime=.85f, swordRange=1.85f, swingCooldown=.43f, shieldReduction=.8f;
    public float Charge {get;private set;}
    public bool Aiming {get;private set;}
    public bool Blocking {get;private set;}
    bool pressed;
    float swing;
    const float SwordHalfAngle=63f,BladeHeight=.48f;
    CapsuleCollider opponentBody;
    LineRenderer line;
    public static LineRenderer Line(Transform owner,Material mat,float width)
    {
        var line=new GameObject("Indicator").AddComponent<LineRenderer>();
        line.transform.SetParent(owner,false);
        line.sharedMaterial=mat;
        line.widthMultiplier=width;
        line.positionCount=0;
        line.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        return line;
    }
    void Start()
    {
        line=Line(transform,arcMaterial,.055f);
        opponentBody=opponent.GetComponent<CapsuleCollider>();
        GetComponent<Fighter>().Hit+=(damage,force,kind)=>{
            if(roll>0 || !Active) return;
            float scale=Blocking?1-shieldReduction:1;
            impulse+=force*scale;
            GetComponent<Fighter>().Hurt(damage*scale);
        };
    }
    Vector3 Aim()
    {
        if(Mouse.current==null) return transform.forward;
        Ray ray=Camera.main.ScreenPointToRay(Mouse.current.position.ReadValue());
        if(Physics.Raycast(ray,out var hit,100,1<<0) && hit.transform==opponent)
            return Vector3.ProjectOnPlane(opponent.position-transform.position,Vector3.up).normalized;
        var floor=new Plane(Vector3.up,transform.position);
        if(!floor.Raycast(ray,out float t)) return transform.forward;
        var direction=ray.GetPoint(t)-transform.position;
        return direction.sqrMagnitude<.01f?transform.forward:direction.normalized;
    }
    partial void Use(ref Vector3 facing)
    {
        bool down=Press(attack);
        var mouse=Mouse.current;
        bool tap=mouse!=null && (attack==Button.Left?mouse.leftButton:attack==Button.Right?mouse.rightButton:mouse.middleButton).wasPressedThisFrame;
        bool kit=Held && Held.kind==Kind.Kit;
        Blocking=kit && Press(block);
        swing-=Time.deltaTime;
        line.positionCount=0;
        if(kit)
        {
            Held.shield.localPosition=Vector3.zero;
            if(Blocking||down||tap) facing=Aim();
            if((tap || (down && !pressed)) && swing<=0 && !Blocking) Slash(facing);
        }
        if(Held && !kit && (down||tap||Aiming))
        {
            facing=Aim();
            Aiming=true;
            Charge=Mathf.Clamp01(Charge+Time.deltaTime/chargeTime);
            var velocity=Velocity(facing);
            if(down) Preview(velocity);
            else
            {
                if(SpendAction()) Release(velocity);
                Charge=0;
                Aiming=false;
            }
        }
        if(!Held||kit){Charge=0;Aiming=false;}
        pressed=down;
    }
    public Vector3 Velocity(Vector3 dir)
    {
        float speed=Mathf.Lerp(Held.quick,Held.charged,Charge);
        if(Held.kind==Kind.Chicken) speed*=.78f;
        return dir*speed+Vector3.up*Mathf.Lerp(2.1f,4.1f,Charge);
    }
    public void Preview(Vector3 velocity)
    {
        var point=Origin(velocity);
        line.positionCount=1;
        line.SetPosition(0,point);
        for(int i=1;i<=95;i++)
        {
            velocity+=Held.FlightGravity*Time.fixedDeltaTime;
            var step=velocity*Time.fixedDeltaTime;
            bool hit=Physics.SphereCast(point,Held.radius,step.normalized,out var contact,step.magnitude,~0,QueryTriggerInteraction.Ignore);
            point+=hit?step.normalized*contact.distance:step;
            line.positionCount=i+1;
            line.SetPosition(i,point);
            if(hit) break;
        }
    }
    public void Slash(Vector3 direction)
    {
        if(!SpendAction()) return;
        swing=swingCooldown;
        GetComponent<BattleMotion>()?.Act(219,swingCooldown,.19f,.84f);
        transform.forward=direction;
        // Find the point in the swing sector nearest the capsule axis.
        var origin=transform.position+Vector3.up*BladeHeight;
        var delta=Vector3.ProjectOnPlane(opponentBody.bounds.center-origin,Vector3.up);
        float angle=Mathf.Clamp(Vector3.SignedAngle(direction,delta,Vector3.up),-SwordHalfAngle,SwordHalfAngle);
        var ray=Quaternion.AngleAxis(angle,Vector3.up)*direction;
        var contact=origin+ray*Mathf.Clamp(Vector3.Dot(delta,ray),0,swordRange);
        if((opponentBody.ClosestPoint(contact)-contact).sqrMagnitude>.000001f) return;
        if(Physics.Linecast(origin,contact,out var hit,1<<0,QueryTriggerInteraction.Ignore) && hit.collider!=opponentBody) return;
        opponent.GetComponent<Fighter>().Strike(Held.damage,delta.normalized*Held.push,Kind.Kit);
    }
}


