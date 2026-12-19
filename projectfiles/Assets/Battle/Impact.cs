using UnityEngine;
using UnityEngine.AI;

public partial class Prop
{
    public float fuse=2.3f, blastRadius=3.4f, breakSpeed=6, fleeDistance=2.6f;
    public Prop crateDrop;
    float countdown,recover,wander;
    bool airborne,spent;
    Goblin player;
    Transform wick;
    Light firelight;
    void Start()
    {
        player=FindAnyObjectByType<Goblin>();
        wick=transform.Find("Visual/Fuse");
        if(wick) firelight=wick.GetComponentInChildren<Light>(true);
        body.freezeRotation=true;
    }
    partial void Launch(Vector3 velocity)
    {
        airborne=velocity.sqrMagnitude>0;
        recover=.55f;
    }
    void Update()
    {
        if(player.finished) return;
        if(countdown>0)
        {
            countdown-=Time.deltaTime;
            if(wick)
            {
                if(!wick.gameObject.activeSelf) wick.gameObject.SetActive(true);
                float pulse=Mathf.Sin(Time.time*31f)+.5f*Mathf.Sin(Time.time*49f);
                float heat=1f-Mathf.Clamp01(countdown/fuse);
                wick.rotation=Quaternion.Euler(6f*pulse,0,9f*Mathf.Sin(Time.time*21f));
                wick.localScale=new(1,1+.15f*pulse+.35f*heat,1);
                if(firelight) firelight.intensity=.65f+.15f*pulse+.6f*heat;
            }
            if(countdown<=0) Explode();
        }
        if(!agent||Held||spent) return;
        if(!agent.enabled)
        {
            if((recover-=Time.deltaTime)>0||body.linearVelocity.sqrMagnitude>2) return;
            if(!NavMesh.SamplePosition(transform.position,out var spot,2,-1)) return;
            body.isKinematic=true;
            transform.position=spot.position+Vector3.up*agent.baseOffset;
            agent.enabled=true;
            airborne=false;
            wander=0;
        }
        if(!agent.isOnNavMesh || (wander-=Time.deltaTime)>0) return;
        Vector3 a=transform.position-player.transform.position,b=transform.position-player.opponent.position;
        Vector3 away=a.sqrMagnitude<b.sqrMagnitude?a:b;
        bool flee=away.magnitude<fleeDistance;
        agent.speed=flee?2.65f:1.1f;
        wander=flee?.28f:1.8f;
        Vector3 delta=Random.insideUnitSphere*(flee?1:3)+(flee?away.normalized*3:Vector3.zero);
        delta.y=0;
        if(NavMesh.SamplePosition(transform.position+delta,out var target,2,-1)) agent.SetDestination(target.position);
    }
    public Vector3 FlightGravity=>kind==Kind.Chicken?Physics.gravity*.72f:Physics.gravity;

    // Sweep before simulation so a fast hit on a moving agent cannot be missed.
    void FixedUpdate()
    {
        if(!airborne||Held||spent) return;
        var gravity=FlightGravity;
        if(kind==Kind.Chicken) body.AddForce(gravity-Physics.gravity,ForceMode.Acceleration);
        var velocity=body.linearVelocity+gravity*Time.fixedDeltaTime;
        if(Physics.SphereCast(body.position,radius,velocity.normalized,out var hit,
            velocity.magnitude*Time.fixedDeltaTime,~0,QueryTriggerInteraction.Ignore))
            Impact(hit.collider,velocity.magnitude,velocity);
    }
    void OnCollisionEnter(Collision c)
    {
        Impact(c.collider,c.relativeVelocity.magnitude,-c.GetContact(0).normal);
    }
    void Impact(Collider target,float speed,Vector3 direction)
    {
        if(!airborne||spent||Held||target.gameObject==player.gameObject) return;
        airborne=false;
        bool direct=target.TryGetComponent(out Fighter victim);
        if(direct && kind==Kind.Chicken && victim.TryGetComponent<Knight>(out _))
            GetComponent<ChickenConfetti>().Scatter();
        if(direct && kind!=Kind.Bomb)
            victim.Strike(damage,Vector3.ProjectOnPlane(direction,Vector3.up).normalized*push,kind);
        if((kind==Kind.Barrel && direct)||(kind==Kind.Crate && (direct||speed>=breakSpeed))) Break();
    }
    public void Break()
    {
        if(spent||Held||kind==Kind.Chicken||kind==Kind.Kit) return;
        if(kind==Kind.Bomb)
        {
            ShortenLitFuse();
            return;
        }
        spent=true;
        shape.enabled=false;
        if(kind==Kind.Crate && crateDrop)
        {
            var drop=Instantiate(crateDrop,body.position,Quaternion.identity);
            drop.name=crateDrop.name;
            drop.body.linearVelocity=Vector3.up*2.6f;
        }
        Burst(transform.position,GetComponentInChildren<Renderer>().sharedMaterial,9);
        Destroy(gameObject);
    }
    void ShortenLitFuse()
    {
        // Only pickup starts the fuse. Hits and blasts can hurry an already lit bomb.
        if(countdown>.3f) countdown=.3f;
    }
    void Explode()
    {
        var p=transform.position;
        if(Held) player.Release(Vector3.zero);
        spent=true;
        foreach(var c in Physics.OverlapSphere(p,blastRadius))
        {
            Vector3 dir=Vector3.ProjectOnPlane(c.transform.position-p,Vector3.up).normalized;
            if(c.TryGetComponent(out Fighter target)) target.Strike(damage,dir*push,kind);
            if(!c.TryGetComponent(out Prop other)||other==this) continue;
            if(other.kind==Kind.Bomb) other.ShortenLitFuse();
            if(other.agent) other.agent.enabled=false;
            other.body.isKinematic=false;
            other.body.AddExplosionForce(push,p,blastRadius,.6f,ForceMode.VelocityChange);
            other.airborne=true;
            other.recover=.7f;
        }
        Burst(p,wick.GetComponentInChildren<Renderer>().sharedMaterial,28);
        Camera.main.GetComponent<BattleCamera>().Bump(.16f);
        Destroy(gameObject);
    }
    static void Burst(Vector3 center,Material material,int count)
    {
        for(int i=0;i<count;i++)
        {
            var bit=GameObject.CreatePrimitive(PrimitiveType.Cube);
            bit.GetComponent<Collider>().enabled=false;
            bit.GetComponent<Renderer>().sharedMaterial=material;
            bit.transform.position=center;
            bit.transform.localScale=Vector3.one*Random.Range(.055f,.17f);
            var rb=bit.AddComponent<Rigidbody>();
            rb.linearVelocity=Random.insideUnitSphere*5+Vector3.up*3;
            rb.angularVelocity=Random.insideUnitSphere*12;
            Destroy(bit,.45f);
        }
    }
}

