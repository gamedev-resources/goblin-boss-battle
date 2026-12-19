using UnityEngine;
using UnityEngine.InputSystem;

public partial class Goblin : MonoBehaviour
{
    public Key forward=Key.W, back=Key.S, left=Key.A, right=Key.D, sprint=Key.LeftShift,
        jump=Key.Space, dodge=Key.LeftCtrl, pickup=Key.E, drop=Key.Q, restart=Key.R;
    public enum Button { Left, Right, Middle }
    public Button attack=Button.Left, block=Button.Right, orbit=Button.Middle;
    public float arenaHalfSize=10;
    public bool Evading=>roll>0;
    public float walkSpeed=2.16f, runSpeed=5.25f, acceleration=38, turnRate=1080, gravity=22, jumpHeight=1.25f;
    [Range(.1f,1f)] public float heavyWalkMultiplier=.8f;
    public float dodgeSpeed=6,dodgeDuration=.22f,dodgeCooldown=.78f,opening=5;
    [Header("Stamina")]
    [Min(.1f)] public float sprintSeconds=4, refillSeconds=3;
    [Min(0)] public float refillDelay=1;
    [Range(0,1)] public float actionCost=.15f;
    [Range(0,1)] public float dodgeCost=.10f;
    public float Stamina {get;private set;}=1;
    float refillWait;
    bool exhausted;
    public Transform hand,offHand,opponent;
    public bool Active => elapsed>=opening && !finished && !OpeningCutscenePlaying;
    internal bool OpeningCutscenePlaying {get;set;}
    public float OpeningProgress => opening>0?Mathf.Clamp01(elapsed/opening):1f;
    public bool finished;
    float elapsed,vertical,roll,cooldown;
    Vector3 speed,rollDirection,impulse;
    CharacterController motor;
    BattleCamera view;
    public static bool Press(Button b)
    {
        var m=Mouse.current;
        return m!=null && (b==Button.Left?m.leftButton:b==Button.Right?m.rightButton:m.middleButton).isPressed;
    }
    void Awake()
    {
        motor=GetComponent<CharacterController>();
        view=Camera.main.GetComponent<BattleCamera>();
    }
    partial void Interact(Keyboard keys,ref Vector3 facing);
    bool SpendAction()=>SpendStamina(actionCost);
    bool SpendStamina(float cost)
    {
        if(Stamina+.000001f<cost) return false;
        Stamina=Mathf.Max(0,Stamina-cost);
        refillWait=refillDelay;
        return true;
    }
    bool UpdateStamina(bool sprintRequested,float dt)
    {
        if(!sprintRequested || Stamina>=1) exhausted=false;
        else if(Stamina<=0) exhausted=true;
        if(sprintRequested && !exhausted && Stamina>0)
        {
            Stamina=Mathf.Max(0,Stamina-dt/sprintSeconds);
            exhausted=Stamina<=0;
            refillWait=refillDelay;
            return true;
        }
        // Only regenerate for the portion of this frame after the delay.
        float available=Mathf.Max(0,dt-refillWait);
        refillWait=Mathf.Max(0,refillWait-dt);
        Stamina=Mathf.Min(1,Stamina+available/refillSeconds);
        return false;
    }
    void Update()
    {
        elapsed+=Time.deltaTime;
        var k=Keyboard.current;
        if(!Active || k==null) return;
        int Axis(Key a,Key b)=>(k[a].isPressed?1:0)-(k[b].isPressed?1:0);
        var dir=view.Heading*new Vector3(Axis(right,left),0,Axis(forward,back)).normalized;
        var face=dir;
        bool running=UpdateStamina(k[sprint].isPressed && dir.sqrMagnitude>0 && !Evading,Time.deltaTime);
        Interact(k,ref face);
        Move(dir,face,running,k[jump].wasPressedThisFrame,k[dodge].wasPressedThisFrame);
    }
    public void Move(Vector3 dir,Vector3 face,bool running,bool leap,bool evade)
    {
        float dt=Time.deltaTime;
        cooldown-=dt;
        roll-=dt;
        if(evade && cooldown<=0 && motor.isGrounded && SpendStamina(dodgeCost))
        {
            roll=dodgeDuration;
            cooldown=dodgeCooldown;
            rollDirection=dir==Vector3.zero?transform.forward:dir;
        }
        if(motor.isGrounded && vertical<=0)
        {
            vertical=leap?Mathf.Sqrt(2*gravity*jumpHeight):-2;
            if(leap)GetComponent<BattleMotion>()?.Act(466,2*vertical/gravity,.18f,.83f);
        }
        vertical-=gravity*dt;
        if(face.sqrMagnitude>.01f)
            transform.rotation=Quaternion.RotateTowards(transform.rotation,Quaternion.LookRotation(face),turnRate*dt);
        bool heavy=Held && (Held.kind==Kind.Barrel || Held.kind==Kind.Crate);
        float targetSpeed=running?runSpeed:walkSpeed*(heavy?heavyWalkMultiplier:1f);
        speed=Vector3.MoveTowards(speed,dir*targetSpeed,acceleration*dt);
        // Limit knockback before resolving contacts in narrow gaps.
        var displacement=((roll>0?rollDirection*dodgeSpeed:speed)+impulse+Vector3.up*vertical)*dt;
        var limit=arenaHalfSize-motor.radius-motor.skinWidth;
        Vector3 Inside(Vector3 p)=>new(Mathf.Clamp(p.x,-limit,limit),Mathf.Max(p.y,-.05f),Mathf.Clamp(p.z,-limit,limit));
        var goal=Inside(transform.position+displacement);
        motor.Move(goal-transform.position);
        var safe=Inside(transform.position);
        if((transform.position-safe).sqrMagnitude>.0001f)
        {
            motor.enabled=false;
            transform.position=safe;
            motor.enabled=true;
        }
        impulse=Vector3.MoveTowards(impulse,Vector3.zero,28*dt);
    }
}

