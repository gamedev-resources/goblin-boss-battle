using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using UnityEngine.AI;

// Pose only the visual hierarchy. Gameplay owns translation, hits, and action timing.
[DefaultExecutionOrder(50)]
public class BattleMotion : MonoBehaviour
{
    public Animator animator;
    public AnimationClip[] clips;
    public Transform left,right;
    public Material swordTrail;
    TrailRenderer edge,wake;
    float swingRemaining;
    PlayableGraph graph;
    AnimationMixerPlayable mixer;
    AnimationLayerMixerPlayable layers;
    AnimationMixerPlayable arms;
    AvatarMask upperBody;
    float pickupTime,pickupRate,carryTime,blockTime;
    readonly Dictionary<int,int> slots=new();
    AnimationClipPlayable[] poses;
    Goblin goblin;
    Knight knight;
    NavMeshAgent agent;
    Fighter fighter;
    int current=-1, action=-1;
    float remaining, duration, elapsed, rate, endTime;
    bool looping,dead;
    Transform swordGrip;
    Quaternion swordRest;
    public bool DeathComplete=>dead && elapsed>=endTime;
    public bool SwingInProgress=>(action is 219 or 99 or 237) && elapsed<endTime;
    Vector3 previous;
    Quaternion bladeRotation;
    bool gripReady;
    WalkArm leftArm,rightArm;

    // The combat walk holds both hands in guard. Use the goblin's relaxed
    // bind pose for an empty-handed stride, with room for the cardboard box.
    struct WalkArm
    {
        readonly Transform shoulder,upper,forearm,hand;
        readonly Quaternion shoulderRest,upperRest,forearmRest,handRest;

        public WalkArm(Transform wrist,Transform root,float side)
        {
            hand=wrist;
            forearm=hand.parent;
            upper=forearm.parent;
            shoulder=upper.parent;
            shoulderRest=shoulder.localRotation;
            upperRest=Quaternion.AngleAxis(-16f*side,Vector3.forward)
                *Quaternion.Inverse(root.rotation)*upper.rotation;
            forearmRest=forearm.localRotation;
            handRest=hand.localRotation;
        }

        public void Swing(Quaternion facing,float stride,float weight)
        {
            shoulder.localRotation=Quaternion.Slerp(shoulder.localRotation,shoulderRest,weight);
            var target=facing*Quaternion.AngleAxis(-28f*stride,Vector3.right)*upperRest;
            upper.rotation=Quaternion.Slerp(upper.rotation,target,weight);
            forearm.localRotation=Quaternion.Slerp(forearm.localRotation,forearmRest,weight);
            hand.localRotation=Quaternion.Slerp(hand.localRotation,handRest,weight);
        }
    }

    void PrepareWalk()
    {
        leftArm=new WalkArm(left,transform,-1);
        rightArm=new WalkArm(right,transform,1);
    }

    void SwingArms(float phase,float weight)
    {
        // Clip 21 opens on the right foot, with the left foot forward halfway through.
        float stride=Mathf.Cos(2*Mathf.PI*(phase-.045f));
        leftArm.Swing(transform.rotation,stride,weight);
        rightArm.Swing(transform.rotation,-stride,weight);
    }
    void Awake()
    {
        fighter=GetComponent<Fighter>();
        goblin=GetComponent<Goblin>();
        if(goblin)PrepareWalk();
        knight=GetComponent<Knight>();
        if(knight)swordGrip=right.Find("Sword");
        if(knight && swordTrail)
        {
            var blade=right.Find("Sword/Blade");
            if(blade)
            {
                edge=CreateTrail(blade,Vector3.right*.48f,.075f,.14f,Color.white);
                wake=CreateTrail(blade,Vector3.right*.33f,.4f,.19f,new Color(.65f,.88f,1,.55f));
            }
        }
        agent=GetComponent<NavMeshAgent>();
        previous=transform.position;
        fighter.Damaged+=React;
    }
    TrailRenderer CreateTrail(Transform blade,Vector3 offset,float width,float lifetime,Color tint)
    {
        var trail=new GameObject("Sword trail").AddComponent<TrailRenderer>();
        trail.emitting=false;
        trail.transform.SetParent(blade,false);
        trail.transform.localPosition=offset;
        trail.sharedMaterial=swordTrail;
        trail.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        trail.time=lifetime;
        trail.minVertexDistance=.025f;
        trail.numCornerVertices=3;
        trail.widthCurve=new AnimationCurve(new Keyframe(0,.45f),new Keyframe(.25f,1),new Keyframe(1,0));
        trail.widthMultiplier=width;
        trail.startColor=tint;
        tint.a=0;
        trail.endColor=tint;
        return trail;
    }
    void Start()
    {
        graph=PlayableGraph.Create(name+" Motion");
        graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
        mixer=AnimationMixerPlayable.Create(graph,clips.Length);
        poses=new AnimationClipPlayable[clips.Length];
        for(int i=0;i<clips.Length;i++)
        {
            int id=int.Parse(clips[i].name.Split('_')[0]);
            slots.Add(id,i);
            poses[i]=AnimationClipPlayable.Create(graph,clips[i]);
            if(!goblin || (id!=276 && id!=551 && id!=138))
                graph.Connect(poses[i],0,mixer,i);
        }
        var output=AnimationPlayableOutput.Create(graph,"Pose",animator);
        if(goblin)
        {
            // Generic rig. Keep the root, hips and both legs on the locomotion layer.
            upperBody=new AvatarMask();
            upperBody.AddTransformPath(animator.transform);
            // AddTransformPath includes the Visual object. Clip bindings start at its children.
            int prefix=upperBody.GetTransformPath(0).Length+1;
            for(int i=0;i<upperBody.transformCount;i++)
            {
                string path=i==0 ? string.Empty : upperBody.GetTransformPath(i).Substring(prefix);
                upperBody.SetTransformPath(i,path);
                upperBody.SetTransformActive(i,path=="Hips/Spine" || path.StartsWith("Hips/Spine/"));
            }
            arms=AnimationMixerPlayable.Create(graph,2);
            graph.Connect(poses[slots[276]],0,arms,0);
            graph.Connect(poses[slots[551]],0,arms,1);
            layers=AnimationLayerMixerPlayable.Create(graph,3);
            graph.Connect(mixer,0,layers,0);
            graph.Connect(arms,0,layers,1);
            graph.Connect(poses[slots[138]],0,layers,2);
            layers.SetInputWeight(0,1);
            layers.SetLayerMaskFromAvatarMask(1,upperBody);
            layers.SetLayerMaskFromAvatarMask(2,upperBody);
            output.SetSourcePlayable(layers);
        }
        else output.SetSourcePlayable(mixer);
        graph.Play();
        if(goblin) Act(348,goblin.opening*.94f);
        else if(knight.State==Knight.Mode.Looting)BossAction(knight.State,1.15f);
    }
    void OnDestroy()
    {
        if(graph.IsValid()) graph.Destroy();
        if(upperBody)Destroy(upperBody);
    }
    void React()
    {
        if(fighter.Health<=0)
        {
            dead=true;
            if(knight)
            {
                if(swordGrip)swordRest=swordGrip.localRotation;
                Act(8,clips[slots[8]].length);
            }
            else Act(490,.94f,.48f,1);
        }
        else if(goblin && !goblin.Blocking && action<0) Act(178,.28f,0,.43f);
    }
    public void Act(int id,float seconds,float from=0,float to=1)
    {
        if(!graph.IsValid())return;
        action=id;remaining=seconds;
        if(goblin && id==276)
        {
            float length=clips[slots[id]].length;
            pickupTime=length*from;
            pickupRate=length*(to-from)/seconds;
            return;
        }
        Play(id,seconds,from,to,true);
    }
    void Play(int id,float seconds=0,float from=0,float to=1,bool restart=false)
    {
        int index=slots[id];
        if(!restart && current==index)return;
        current=index;
        duration=clips[index].length;
        elapsed=duration*from;
        endTime=duration*to;
        looping=seconds<=0;
        rate=looping?1:(endTime-elapsed)/seconds;
    }
    void HeroPose(float speed)
    {
        if(goblin.Evading && action!=159)Act(159,.36f,.12f,.9f);
        if(action>=0 && action!=276)return;
        if(speed<.25f)Play(0);
        else if(speed>goblin.walkSpeed+.25f)Play(14);
        else
        {
            Play(21);
            rate=1.55f*Mathf.Clamp01(speed/goblin.walkSpeed);
        }
    }
    void UpdateUpperBody(float dt,float speed)
    {
        bool pickup=action==276 && goblin.Held;
        bool carry=action<0 && goblin.Held && goblin.Held.kind!=Kind.Kit && !goblin.Blocking;
        float step=dt*10;
        // Raise the shield once and hold it, independent of the stride clock.
        bool block=goblin.Blocking && action<0 && !dead;
        if(block)
        {
            blockTime=Mathf.Min(.4f,blockTime+dt);
            int index=slots[138];
            poses[index].SetTime(clips[index].length*Mathf.Lerp(.12f,.36f,blockTime/.4f));
        }
        else blockTime=0;
        layers.SetInputWeight(2,Mathf.MoveTowards(layers.GetInputWeight(2),block?1:0,step));
        float weight=Mathf.MoveTowards(layers.GetInputWeight(1),pickup || carry?1:0,step);
        layers.SetInputWeight(1,weight);
        if(pickup)
        {
            pickupTime+=dt*pickupRate;
            poses[slots[276]].SetTime(pickupTime);
            carryTime=0;
        }
        if(carry)
        {
            int index=slots[551];
            if(speed>=.25f)carryTime=(carryTime+dt*Mathf.Min(speed*.42f,2))%clips[index].length;
            poses[index].SetTime(carryTime);
        }
        if(pickup || carry)
        {
            float mix=pickup?0:Mathf.MoveTowards(arms.GetInputWeight(1),1,step);
            arms.SetInputWeight(0,1-mix);
            arms.SetInputWeight(1,mix);
        }
    }
    void BossPose()
    {
        if(action>=0)return;
        switch(knight.State)
        {
            case Knight.Mode.Pursuing:
                float speed=agent.velocity.magnitude;
                if(speed<.18f)Play(0);
                else if(knight.Phase==1)
                {
                    Play(721);
                    rate=1.5f*Mathf.Clamp01(speed/knight.cockySpeed);
                }
                else Play(14);
                break;
            case Knight.Mode.Blind:Play(674);break;
            case Knight.Mode.Charge:Play(673);break;
            case Knight.Mode.Fallen:
                // The non-looping fall holds its last frame until recovery starts.
                if(knight.GettingUp)Play(350,Knight.RiseSeconds);
                break;
            case Knight.Mode.Stun:Play(178,1.4f,0,.75f);break;
            default:Play(0);break;
        }
    }
    public void BossAction(Knight.Mode state,float seconds)
    {
        if(!graph.IsValid()||dead)return;
        if(state!=Knight.Mode.Recover)action=-1;
        switch(state)
        {
            case Knight.Mode.Looting:Act(276,seconds,.04f,.34f);break;
            case Knight.Mode.Guard:Act(138,seconds,.06f,.45f);break;
            // Match hand contact to the end of each gameplay warning.
            case Knight.Mode.Slash:Act(219,seconds*1.32f,.08f,.46f);break;
            case Knight.Mode.Sweep:Act(99,seconds*1.3f,.48f,.77f);break;
            case Knight.Mode.Overhead:Act(237,seconds*1.23f,.41f,.64f);break;
            case Knight.Mode.Windup:Act(673,seconds,0,.13f);break;
            case Knight.Mode.Charge:Play(673,restart:true);break;
            case Knight.Mode.Stun:Act(178,seconds);break;
            case Knight.Mode.Fallen:Play(490,Knight.FallSeconds,.48f,1,true);break;
        }
        // Start just before contact and keep emitting through the follow-through in Recover.
        if(state is Knight.Mode.Slash or Knight.Mode.Sweep or Knight.Mode.Overhead)
            swingRemaining=remaining-seconds+Mathf.Min(.24f,seconds*.3f);
    }
    void LateUpdate()
    {
        float dt=dead?Time.unscaledDeltaTime:Time.deltaTime;
        var moved=Vector3.ProjectOnPlane(transform.position-previous,Vector3.up);
        previous=transform.position;
        float speed=moved.magnitude/Mathf.Max(.001f,dt);
        if(!dead)
        {
            if((remaining-=dt)<=0 && !SwingInProgress)action=-1;
            if(goblin)HeroPose(speed);else BossPose();
        }
        elapsed+=dt*rate;
        if(looping)elapsed%=duration;
        else elapsed=Mathf.Min(elapsed,endTime);
        poses[current].SetTime(elapsed);
        float blend=Mathf.Clamp01(dt*(action==159?42:20));
        float rest=0;
        for(int i=0;i<clips.Length;i++)
        {
            if(i==current)continue;
            float w=mixer.GetInputWeight(i)*(1-blend);
            if(w<.001f)w=0;
            mixer.SetInputWeight(i,w);rest+=w;
        }
        mixer.SetInputWeight(current,1-rest);
        if(goblin)UpdateUpperBody(dt,speed);
        graph.Evaluate(0);
        if(knight && edge)
        {
            bool swinging=(action is 219 or 99 or 237) && remaining<=swingRemaining;
            edge.emitting=wake.emitting=swinging;
        }
        if(goblin && action==348)
        {
            // The short forearms need support until the weight shifts to the feet.
            float support=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.52f,.64f,elapsed/duration));
            if(support>0)
            {
                PlantPalm(left,-1,support);
                PlantPalm(right,1,support);
            }
        }
        if(goblin && !goblin.Held)
        {
            int walk=slots[21];
            float weight=mixer.GetInputWeight(walk);
            if(weight>0)SwingArms((float)poses[walk].GetTime()/clips[walk].length,weight);
        }
        if(knight && !dead)
        {
            int walk=slots[721];
            float weight=mixer.GetInputWeight(walk);
            if(weight>0 && swordGrip)
            {
                var blade=transform.TransformDirection(.36f,.2f,1);
                var turn=Quaternion.FromToRotation(swordGrip.right,blade);
                right.rotation=Quaternion.Slerp(Quaternion.identity,turn,weight)*right.rotation;
            }
        }
        if(knight || (goblin.Held && goblin.Held.kind==Kind.Kit))AlignWeapons(dt);
        else if(goblin)AlignCarry();
    }
    void PlantPalm(Transform wrist,float side,float weight)
    {
        var elbow=wrist.parent;
        var upper=elbow.parent;
        var clavicle=upper.parent;
        var goal=transform.TransformPoint(side*.155f,.042f,.135f);
        float a=Vector3.Distance(upper.position,elbow.position);
        float b=Vector3.Distance(elbow.position,wrist.position);
        var reach=goal-upper.position;
        if(reach.magnitude>a+b)
        {
            var shift=reach.normalized*(reach.magnitude-a-b+.002f);
            var axis=upper.position-clavicle.position;
            var tilt=Quaternion.FromToRotation(axis,axis+shift);
            clavicle.rotation=Quaternion.Slerp(Quaternion.identity,tilt,weight)*clavicle.rotation;
            reach=goal-upper.position;
        }
        float distance=Mathf.Clamp(reach.magnitude,Mathf.Abs(a-b)+.001f,a+b-.001f);
        var axisToHand=reach.normalized;
        var bend=Vector3.ProjectOnPlane(side*transform.right-transform.forward,axisToHand).normalized;
        float along=(a*a-b*b+distance*distance)/(2*distance);
        var elbowDir=axisToHand*along+bend*Mathf.Sqrt(Mathf.Max(0,a*a-along*along));
        var aim=Quaternion.FromToRotation(elbow.position-upper.position,elbowDir);
        upper.rotation=Quaternion.Slerp(Quaternion.identity,aim,weight)*upper.rotation;
        var lowerAim=Quaternion.FromToRotation(wrist.position-elbow.position,goal-elbow.position);
        elbow.rotation=Quaternion.Slerp(Quaternion.identity,lowerAim,weight)*elbow.rotation;
        var fingers=transform.forward+side*.45f*transform.right;
        wrist.rotation=Quaternion.Slerp(wrist.rotation,Quaternion.LookRotation(-transform.up,fingers),weight);
    }
    // The knight's sword is fixed to the palm. Only the goblin's pickup needs aiming.
    void AlignWeapons(float dt)
    {
        float t=elapsed/duration;
        float yaw=23,pitch=13;
        bool guard=knight?knight.State==Knight.Mode.Guard:goblin.Blocking;
        var shieldFacing=transform.rotation*Quaternion.Euler(0,guard?0:-36,0);
        var shieldPos=left.TransformPoint(0,.1f,0)+shieldFacing*Vector3.forward*(knight?.135f:.075f);
        if(knight)
        {
            if(dead)
            {
                float u=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.36f,.60f,t));
                if(swordGrip)
                {
                    var rest=right.rotation*swordRest;
                    var flat=Vector3.ProjectOnPlane(right.position-left.position,Vector3.up).normalized;
                    swordGrip.rotation=Quaternion.Slerp(Quaternion.identity,Quaternion.FromToRotation(rest*Vector3.right,flat),u)*rest;
                }
                shieldFacing=Quaternion.Slerp(shieldFacing,transform.rotation*Quaternion.Euler(-90,0,0),u);
                shieldPos=Vector3.Lerp(shieldPos,left.position-Vector3.up*.045f,u);
                shieldPos.y=Mathf.Max(shieldPos.y,transform.position.y+Mathf.Lerp(.47f,.16f,u));
            }
            knight.shield.SetPositionAndRotation(shieldPos,shieldFacing);
            return;
        }
        const float strikeStart=.28f,strikeEnd=.47f;
        if(action==219)
        {
            float strike=Mathf.InverseLerp(strikeStart,strikeEnd,t);
            yaw=Mathf.Lerp(87,-64,strike);
            pitch=Mathf.Lerp(-30,5,strike);
        }
        else if(guard){yaw=45;pitch=-55;}
        else if(dead || action==490 || action==159){pitch=0;yaw=80;}
        var desired=transform.rotation*Quaternion.Euler(pitch,yaw,0)*Quaternion.Euler(0,-90,0);
        bladeRotation=gripReady?Quaternion.Slerp(bladeRotation,desired,1-Mathf.Exp(-35*dt)):desired;
        gripReady=true;
        // Follow the animated palm throughout locomotion, including the blend back to idle.
        // Attacks retain their authored sweep from the first frame.
        float locomotion=action<0 && !guard && !dead
            ? Mathf.Clamp01(mixer.GetInputWeight(slots[21])+mixer.GetInputWeight(slots[14])) : 0;
        var palm=right.rotation*Quaternion.Euler(0,159,0);
        var grip=Vector3.Lerp(new Vector3(0,.12f,0),new Vector3(0,.14f,.05f),locomotion);
        goblin.hand.SetPositionAndRotation(right.TransformPoint(grip),Quaternion.Slerp(bladeRotation,palm,locomotion));
        goblin.offHand.SetPositionAndRotation(shieldPos,shieldFacing);
        if(!edge && swordTrail)
        {
            // Keep the emitters on the hand so they survive dropping and re-equipping the kit.
            edge=CreateTrail(goblin.hand,Vector3.right*.79f,.056f,.14f,Color.white);
            wake=CreateTrail(goblin.hand,Vector3.right*.6f,.3f,.19f,new Color(.65f,.88f,1,.55f));
        }
        if(edge)edge.emitting=wake.emitting=action==219 && t>=strikeStart && t<=strikeEnd+.05f;
    }
    void AlignCarry()
    {
        if(edge)edge.emitting=wake.emitting=false;
        gripReady=false;
        if(!goblin.Held)return;
        float radius=goblin.Held.radius;
        float y=Mathf.Clamp((left.position.y+right.position.y)*.5f-transform.position.y,.525f,.875f);
        goblin.hand.SetLocalPositionAndRotation(new Vector3(0,y,.13125f+radius),Quaternion.identity);
        if(action>=0 || dead)return;
        // Pull each wrist toward the near side of the prop without stretching the arm.
        foreach(var wrist in new[]{left,right})
        {
            var elbow=wrist.parent;
            var shoulder=elbow.parent;
            var target=goblin.hand.TransformPoint((wrist==left?-1:1)*radius*.64f,0,-radius*.8f);
            for(int i=0;i<3;i++)
            {
                AimJoint(elbow,wrist,target);
                AimJoint(shoulder,wrist,target);
            }
        }
    }
    static void AimJoint(Transform joint,Transform wrist,Vector3 target)
    {
        joint.rotation=Quaternion.FromToRotation(wrist.position-joint.position,target-joint.position)*joint.rotation;
    }
}
