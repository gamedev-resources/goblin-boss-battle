using UnityEngine;
using UnityEngine.InputSystem;

public partial class Goblin
{
    public float reach=1.55f;
    public Prop Held {get;private set;}
    public Prop Near {get;private set;}
    public Prop Closest()
    {
        var center=transform.position+Vector3.up*.5f;
        float best=reach*reach;
        Prop found=null;
        foreach(var c in Physics.OverlapSphere(center,reach))
        {
            if(!c.TryGetComponent(out Prop item)||item.Held) continue;
            float d=(item.transform.position-center).sqrMagnitude;
            if(d<best && !Physics.Linecast(center,item.transform.position,1<<0,QueryTriggerInteraction.Ignore))
            {
                best=d;
                found=item;
            }
        }
        return found;
    }
    public void Take()
    {
        if(Held) return;
        Held=Closest();
        if(Held)
        {
            Held.Attach(this);
            GetComponent<BattleMotion>()?.Act(276,.38f,.06f,.34f);
        }
    }
    public void Release(Vector3 velocity)
    {
        if(!Held) return;
        if(velocity.sqrMagnitude>0)GetComponent<BattleMotion>()?.Act(239,.4f,.54f,.78f);
        Held.Release(Origin(velocity),velocity,Quaternion.Euler(0,transform.eulerAngles.y,0));
        Held=null;
    }
    Vector3 Origin(Vector3 velocity)
    {
        var offset=velocity==Vector3.zero?transform.forward:Vector3.ProjectOnPlane(velocity,Vector3.up).normalized;
        var center=transform.position+Vector3.up*1.0375f;
        float length=Held.radius+.425f;
        if(Physics.SphereCast(center,Held.radius,offset,out var hit,length,1<<0))
            length=Mathf.Max(0,hit.distance-.02f);
        return center+offset*length;
    }
    partial void Interact(Keyboard keys,ref Vector3 facing)
    {
        Near=Held?null:Closest();
        if(keys[pickup].wasPressedThisFrame) Take();
        if(keys[drop].wasPressedThisFrame) Release(Vector3.zero);
        Use(ref facing);
    }
    partial void Use(ref Vector3 facing);
}

