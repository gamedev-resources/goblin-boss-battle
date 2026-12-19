using UnityEngine;
using UnityEngine.AI;

public class Knight : MonoBehaviour
{
    public enum Mode { Looting, Watching, Pursuing, Guard, Slash, Overhead, Windup, Charge, Recover, Blind, Stun, Fallen, Defeated, Sweep }
    public Mode State {get;private set;}
    public int Phase {get;private set;}=1;
    public float angry=.68f, humiliated=.32f;
    [Header("Pursuit speed (m/s)")]
    public float cockySpeed=2.4f,angrySpeed=3.6f,humiliatedSpeed=5.4f;
    public float PursuitSpeed=>Phase==1?cockySpeed:Phase==2?angrySpeed:humiliatedSpeed;
    [Header("Attacks")]
    public float turn=205,range=2.1f,chargeSpeed=10,chargeRange=11;
    public float slashDelay=.86f,heavyDelay=1.35f,chargeDelay=1,blindTime=3,stunTime=2.5f;
    public float slashDamage=16,heavyDamage=29,chargeDamage=24;
    public float circleTolerance=.55f,sweepDelay=.95f,blindSpeed=1.65f;
    public Material warning,attackFill;
    [Min(0)] public float fillLead=.25f;
    Mesh fillMesh;
    Vector3[] outline;
    Vector3 fillOrigin;
    Quaternion fillRotation;
    float windupDuration;
    public Transform shield;
    public event System.Action<Mode> Changed;
    Goblin player;
    Fighter hp;
    NavMeshAgent nav;
    LineRenderer marker;
    Vector3 force,heading;
    float timer,nextGuard,nextCharge;
    public const float FallSeconds=1f, GroundedSeconds=1.25f, RiseSeconds=1.8f;
    public bool GettingUp=>State==Mode.Fallen && timer<=RiseSeconds;
    float closeTurnTime,wanderTimer;
    Vector3 wanderDirection;
    int attacks;
    bool connected,chainOverhead;
    BattleMotion motion;
    float Pace=>Phase==1?.9f:Phase==2?1.12f:1.5f;
    [Header("Recovery (seconds)")]
    [Min(0)] public float cockyRecovery=.85f, angryRecovery=.58f;
    [Min(0)] public float humiliatedRecovery=.32f, humiliatedMissRecovery=.825f;
    Transform hoard,sack;
    float lootTimer;
    public bool Vulnerable=>State is Mode.Blind or Mode.Stun or Mode.Fallen or Mode.Recover;
    void Start()
    {
        player=FindAnyObjectByType<Goblin>();
        nav=GetComponent<NavMeshAgent>();
        nav.updateRotation=false;
        nav.acceleration=22;
        nav.stoppingDistance=1f;
        nav.avoidancePriority=12;
        motion=GetComponent<BattleMotion>();
        gameObject.AddComponent<KnightEffects>();
        hp=GetComponent<Fighter>();
        hp.Hit+=Receive;
        marker=Goblin.Line(transform,warning,.09f);
        hoard=GameObject.Find("Hoard")?.transform;
        sack=GameObject.Find("Loot Sack")?.transform;
        Debug.Log("Knight phase 1 Ã¢â‚¬Â¢ Overconfident");
        Enter(Mode.Looting,1.15f);
    }
    void Enter(Mode mode,float duration=0)
    {
        // Commit to the player's position when the charge warning appears.
        // Keep this same heading through the run so the player can dodge.
        if(mode==Mode.Windup)
            transform.forward=Vector3.ProjectOnPlane(player.transform.position-transform.position,Vector3.up).normalized;
        chainOverhead=false;
        State=mode;
        timer=duration;
        closeTurnTime=0;
        if(mode==Mode.Blind) wanderTimer=0;
        nav.isStopped=mode!=Mode.Pursuing;
        if(nav.isStopped) nav.ResetPath();
        motion?.BossAction(mode,duration);
        marker.enabled=true;
        marker.positionCount=0;
        windupDuration=0;
        if(mode is Mode.Windup or Mode.Overhead or Mode.Slash or Mode.Sweep)
        {
            heading=transform.forward;
            connected=false;
            if(mode==Mode.Sweep) Arc(180,range);
            else if(mode==Mode.Slash) Arc(65,range);
            else
            {
                float length=mode==Mode.Windup?chargeRange:range+.35f;
                marker.positionCount=5;
                Vector3 side=transform.right*.68f;
                Vector3 p=transform.position+Vector3.up*.08f;
                marker.SetPositions(new[]{p-side,p+side,p+side+heading*length,p-side+heading*length,p-side});
            }
            PrepareFill(duration);
        }
        Debug.Log("Knight Ã¢â‚¬Â¢ "+mode);
        Changed?.Invoke(mode);
    }
    // Build from the committed world-space outline so knockback cannot separate the two.
    void PrepareFill(float duration)
    {
        windupDuration=duration;
        fillOrigin=transform.position+Vector3.up*.08f;
        fillRotation=Quaternion.LookRotation(heading);
        var inverse=Quaternion.Inverse(fillRotation);
        bool sector=State is Mode.Slash or Mode.Sweep;
        int count=sector?marker.positionCount:4;
        var vertices=new Vector3[count+(sector?1:0)];
        for(int i=0;i<count;i++)
            vertices[i]=inverse*(marker.GetPosition(i)-fillOrigin);
        int[] triangles;
        if(sector)
        {
            // The last vertex is the center of the fan.
            triangles=new int[(count-1)*3];
            for(int i=0;i<count-1;i++)
            {
                triangles[i*3]=count;
                triangles[i*3+1]=i;
                triangles[i*3+2]=i+1;
            }
        }
        else triangles=new[]{0,2,1,0,3,2};
        if(!fillMesh)fillMesh=new Mesh{name="Attack telegraph"};
        fillMesh.Clear();
        outline=vertices;
        fillMesh.vertices=vertices;
        fillMesh.triangles=triangles;
    }
    void LateUpdate()
    {
        if(windupDuration<=0)return;
        float drawTime=windupDuration-fillLead;
        float progress=drawTime<=0?1:Mathf.Clamp01((windupDuration-timer)/drawTime);
        marker.enabled=progress>0;
        if(!marker.enabled)return;
        // Preserve lane width. Circular attacks expand equally in both directions.
        float width=State is Mode.Slash or Mode.Sweep?progress:1;
        // Sweep follows the knight. Other attacks keep their committed origin.
        var origin=State==Mode.Sweep?transform.position+Vector3.up*.08f:fillOrigin;
        var matrix=Matrix4x4.TRS(origin,fillRotation,new Vector3(width,1,progress));
        // Use the same transform for both edges and fill. Close the rectangular lanes.
        for(int i=0;i<marker.positionCount;i++)
            marker.SetPosition(i,matrix.MultiplyPoint3x4(outline[i%outline.Length]));
        if(attackFill)Graphics.RenderMesh(new RenderParams(attackFill),fillMesh,0,matrix);
    }
    void OnDestroy()
    {
        if(fillMesh)Destroy(fillMesh);
    }
    void Arc(float angle,float radius)
    {
        marker.positionCount=33;
        for(int i=0;i<=32;i++)
            marker.SetPosition(i,transform.position+Vector3.up*.08f+
                Quaternion.Euler(0,angle*(i/16f-1),0)*transform.forward*radius);
    }
    void Receive(float damage,Vector3 shove,Kind kind)
    {
        if(!player.Active) return;
        bool sword=kind==Kind.Kit;
        var incoming=sword?Vector3.ProjectOnPlane(player.transform.position-transform.position,Vector3.up).normalized:-shove.normalized;
        bool front=Vector3.Dot(transform.forward,incoming)>=Mathf.Cos(72*Mathf.Deg2Rad);
        if(kind==Kind.Chicken){ Enter(Mode.Blind,blindTime);return; }
        if(State==Mode.Guard && front && kind!=Kind.Bomb) return;
        bool open=sword||Vulnerable||!front;
        hp.Hurt(damage*(open||kind==Kind.Bomb?1:.55f));
        force=shove*(open?1:.45f);
        if(hp.Health<=0){Enter(Mode.Defeated);return;}
        float fraction=hp.Health/hp.maximum;
        int phase=fraction<=humiliated?3:fraction<=angry?2:1;
        if(Phase!=phase)
        {
            Phase=phase;
            nav.speed=PursuitSpeed;
            Debug.Log("Knight phase "+phase+(phase==2?" Ã¢â‚¬Â¢ Angry":" Ã¢â‚¬Â¢ Humiliated"));
        }
        if(kind==Kind.Barrel && open) Enter(Mode.Fallen,FallSeconds+GroundedSeconds+RiseSeconds);
        else if(kind==Kind.Bomb || kind==Kind.Barrel || (kind==Kind.Crate && (open||State==Mode.Overhead)))
            Enter(Mode.Stun,kind==Kind.Crate?.85f:1.4f);
    }
    void Update()
    {
        if(player.finished || State==Mode.Defeated){nav.isStopped=true;return;}
        float dt=Time.deltaTime;
        timer-=dt;
        if(force.sqrMagnitude>.001f)
        {
            nav.Move(force*dt);
            force=Vector3.MoveTowards(force,Vector3.zero,23*dt);
        }
        Vector3 delta=player.transform.position-transform.position;
        delta.y=0;
        float distance=delta.magnitude;
        if(State==Mode.Looting && hoard && sack && hoard.childCount>0 && (lootTimer-=dt)<=0)
        {
            lootTimer=.32f;
            var coin=hoard.GetChild(hoard.childCount-1);
            coin.SetParent(sack);
            coin.localPosition=new Vector3(0,1.01f+timer*.1f,0);
        }
        if(State==Mode.Looting && timer<=0)
        {
            Debug.Log("Knight spotted goblin");
            Enter(Mode.Watching);
        }
        if(State is Mode.Watching or Mode.Pursuing or Mode.Guard && distance>.001f)
            transform.forward=Vector3.RotateTowards(transform.forward,delta.normalized,turn*Pace*dt*Mathf.Deg2Rad,0);
        if(!player.Active) return;
        nextGuard-=dt;nextCharge-=dt;
        switch(State)
        {
            case Mode.Pursuing:
                nav.speed=PursuitSpeed;
                // The nearest walkable point can be inset from a wall or corner.
                if(NavMesh.SamplePosition(player.transform.position,out var goal,2.5f,nav.areaMask))
                {
                    float inset=Vector3.ProjectOnPlane(goal.position-player.transform.position,Vector3.up).magnitude;
                    nav.stoppingDistance=Mathf.Clamp(range-.65f-inset,.1f,1f);
                    nav.SetDestination(goal.position);
                }
                bool facing=distance<.001f || Vector3.Dot(transform.forward,delta.normalized)>=.87f;
                // Stop chasing the player's heading if they stay on the flank.
                if(!facing && distance<=range)
                {
                    closeTurnTime+=dt;
                    if(closeTurnTime>=circleTolerance) Enter(Mode.Sweep,sweepDelay/Pace);
                    return;
                }
                closeTurnTime=0;
                if(!facing) return;
                // Keep following the path around cover until a straight run is possible.
                if(Phase>=2 && nextCharge<=0 && distance>3 && distance<=chargeRange &&
                    CanCharge(delta.normalized,distance))
                    Enter(Mode.Windup,chargeDelay/Pace);
                else if(distance<=range-.1f)
                {
                    if(attacks>0 && nextGuard<=0 && Phase<3)
                    {
                        nextGuard=7;
                        Enter(Mode.Guard,Phase==1?.72f:.55f);
                    }
                    else BeginMelee();
                }
                break;
            case Mode.Guard:
                if(timer<=0)
                {
                    if(distance<=range && Vector3.Dot(transform.forward,delta.normalized)>.7f) BeginMelee();
                    else Enter(Mode.Pursuing);
                }
                break;
            case Mode.Charge:
                float step=chargeSpeed*dt;
                if(ChargeBlocked(heading,step+.14f))
                {
                    Enter(Mode.Stun,stunTime);
                    return;
                }
                if(!player.Evading && distance<.85f+step && !connected)
                {
                    Hit(chargeDamage,13);
                    // End contact before the agent can pin the controller against a wall.
                    if(nav.Raycast(transform.position+heading*1.6f,out _)) Enter(Mode.Stun,stunTime);
                    else Recover();
                    return;
                }
                nav.Move(heading*step);
                Smash(transform.position+heading*.55f,1);

                if(timer<=0) Recover();
                break;
            case Mode.Windup:
                if(timer<=0){nextCharge=Phase==3?2.7f:5.5f;Enter(Mode.Charge,chargeRange/chargeSpeed);}
                break;
            case Mode.Slash:
            case Mode.Sweep:
            case Mode.Overhead:
                bool sweep=State==Mode.Sweep;
                if(timer>0) return;
                bool heavy=State==Mode.Overhead;
                float along=Vector3.Dot(delta,heading);
                bool inside=heavy?along>=0 && along<=range+.35f && Mathf.Abs(Vector3.Dot(delta,transform.right))<.8f:
                    distance<=range && (sweep || along>distance*.42f);
                if(inside && Physics.Linecast(transform.position+Vector3.up,player.transform.position+Vector3.up*.5f,out var hit,1<<0)
                    && hit.transform==player.transform && !player.Evading)
                {
                    if(sweep) heading=delta.normalized;
                    Hit(heavy?heavyDamage:slashDamage,heavy?10:6);
                }
                if(heavy || Phase>=2) Smash(transform.position+heading,1.35f);
                Recover();
                break;
            case Mode.Recover:
                if(timer<=0 && (!motion || !motion.SwingInProgress))
                {
                    if(chainOverhead)Enter(Mode.Overhead,.62f);
                    else Enter(Mode.Pursuing);
                }
                break;
            case Mode.Blind:
                if(timer>0) WanderBlind(dt);
                else
                {
                    if(Phase>=2) Enter(Mode.Pursuing);
                    else Enter(Mode.Recover,.5f);
                }
                break;
            default:
                if(timer<=0) Enter(Mode.Pursuing);
                break;
        }
    }
    bool CanCharge(Vector3 direction,float distance)
    {
        // Stop the path check at contact. Cover behind the goblin is fair game
        // if the goblin dodges after the warning.
        float travel=distance-.85f;
        return !nav.Raycast(transform.position+direction*travel,out _) &&
               !ChargeBlocked(direction,distance);
    }
    bool ChargeBlocked(Vector3 direction,float distance)
    {
        return Physics.SphereCast(transform.position+Vector3.up*.94f,.48f,direction,
            out var hit,distance,1<<0,QueryTriggerInteraction.Ignore) && hit.transform!=player.transform;
    }
    void WanderBlind(float dt)
    {
        wanderTimer-=dt;
        if(wanderTimer<=0)
        {
            wanderTimer=Random.Range(.58f,.95f);
            float yaw=Random.Range(55f,125f)*(Random.value<.5f?-1:1);
            wanderDirection=Quaternion.Euler(0,yaw,0)*transform.forward;
            // Try other directions near walls and pillars. Never target the goblin.
            for(int i=0;i<7;i++)
            {
                if(!nav.Raycast(transform.position+wanderDirection*blindSpeed*wanderTimer,out _)) break;
                wanderDirection=Quaternion.Euler(0,45,0)*wanderDirection;
            }
        }
        transform.forward=Vector3.RotateTowards(transform.forward,wanderDirection,300*Mathf.Deg2Rad*dt,0);
        nav.Move(transform.forward*blindSpeed*dt);
    }
    void Smash(Vector3 point,float radius)
    {
        foreach(var c in Physics.OverlapSphere(point,radius,1<<6))
            if(c.TryGetComponent(out Prop item)) item.Break();
    }
    void Hit(float amount,float push)
    {
        connected=true;
        player.GetComponent<Fighter>().Strike(amount,heading*push,Kind.Kit);
    }
    void BeginMelee()
    {
        if(++attacks%3==0) Enter(Mode.Overhead,heavyDelay/Pace);
        else Enter(Mode.Slash,slashDelay/Pace);
    }
    void Recover()
    {
        if(connected && State==Mode.Slash)
        {
            // Wait for the final sword pose before pursuit or the phase-three combo.
            Enter(Mode.Recover);
            chainOverhead=Phase==3;
            return;
        }
        float duration=Phase switch
        {
            1=>cockyRecovery,
            2=>angryRecovery,
            _=>connected?humiliatedRecovery:humiliatedMissRecovery
        };
        Enter(Mode.Recover,duration);
    }
}



