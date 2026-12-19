using UnityEngine;

// Follow the animated bones after BattleMotion has evaluated the pose.
[DefaultExecutionOrder(80)]
public class KnightEffects : MonoBehaviour
{
    Knight knight;
    Transform neck,chest;
    Vector3 neckAnchor,chestAnchor;
    BattleMotion motion;
    Mesh feather,star,drop;
    Material white,gold,blue;

    void Awake()
    {
        knight=GetComponent<Knight>();
        motion=GetComponent<BattleMotion>();
        var body=GetComponentInChildren<SkinnedMeshRenderer>();
        var bones=body.bones;
        // The face vertices on this rig are driven primarily by Neck and UpperChest.
        var eyeLevel=new Vector3(0,1.42f,.31f);
        var bind=body.sharedMesh.bindposes;
        for(int i=0;i<bones.Length;i++)
        {
            if(bones[i].name=="Neck"){neck=bones[i];neckAnchor=bind[i].MultiplyPoint3x4(eyeLevel);}
            if(bones[i].name=="UpperChest"){chest=bones[i];chestAnchor=bind[i].MultiplyPoint3x4(eyeLevel);}
        }
        feather=ChickenConfetti.Feather();
        var rim=new Vector3[10];
        for(int i=0;i<rim.Length;i++)
            rim[i]=Quaternion.Euler(0,0,36*i)*Vector3.up*(i%2==0?.54f:.24f);
        star=ChickenConfetti.Shape(rim);
        drop=ChickenConfetti.Shape(new Vector3[]{new(0,.6f),new(.22f,.02f),new(.27f,-.2f),
            new(.18f,-.39f),new(0,-.46f),new(-.18f,-.39f),new(-.27f,-.2f),new(-.22f,.02f)});
        white=new Material(Shader.Find("Universal Render Pipeline/Unlit")){color=Color.white};
        white.SetFloat("_Cull",0);
        gold=new Material(white){color=new Color(1,.68f,.04f)};
        blue=new Material(white){color=new Color(.23f,.8f,1)};
    }
    static void Draw(Mesh mesh,Material mat,Vector3 p,Quaternion rotation,float size)
    {
        Graphics.DrawMesh(mesh,Matrix4x4.TRS(p,rotation,Vector3.one*size),mat,0,null,0,null,false,false);
    }
    void LateUpdate()
    {
        var cam=Camera.main;
        if(!cam || !neck || !chest)return;
        var view=cam.transform.rotation;
        var center=Vector3.Lerp(neck.TransformPoint(neckAnchor),chest.TransformPoint(chestAnchor),.25f);
        float t=Time.time;
        switch(knight.State)
        {
            case Knight.Mode.Blind:
                for(int i=0;i<15;i++)
                {
                    float phase=i*2.39996f;
                    float a=phase+t*(1.15f+.42f*Mathf.Sin(phase*4));
                    float radius=.28f+.105f*Mathf.Sin(phase*5+2.3f*t)+.055f*Mathf.Cos(phase*2-t);
                    float bob=.155f*Mathf.Sin(phase*3+t*2)+.08f*Mathf.Cos(phase*5+3*t);
                    var pos=center+new Vector3(radius*Mathf.Cos(a),bob,radius*Mathf.Sin(a));
                    float tilt=32*Mathf.Sin(phase+1.7f*t);
                    var rotation=view*Quaternion.Euler(0,tilt,phase*57+t*85*Mathf.Cos(phase)+tilt);
                    Draw(feather,white,pos,rotation,.14f+.025f*(i%3));
                }
                break;
            case Knight.Mode.Stun:
            case Knight.Mode.Fallen:
                for(int i=0;i<5;i++)
                {
                    float a=t*4+i*Mathf.PI*.4f;
                    var pos=center+new Vector3(.33f*Mathf.Cos(a),.27f+.06f*Mathf.Sin(2*a),.33f*Mathf.Sin(a));
                    Draw(star,gold,pos,view*Quaternion.Euler(0,0,t*120),.17f);
                }
                break;
            case Knight.Mode.Recover:
                if(motion.SwingInProgress)break;
                for(int i=0;i<3;i++)
                {
                    float u=Mathf.Repeat(t*1.7f+i/3f,1);
                    var pos=center+cam.transform.right*(.27f+.12f*u)+Vector3.up*(.18f-.45f*u*u);
                    Draw(drop,blue,pos,view*Quaternion.Euler(0,0,18),.15f*Mathf.Sin(u*Mathf.PI));
                }
                break;
            case Knight.Mode.Guard:
                var shield=knight.shield;
                Draw(star,white,shield.TransformPoint(.17f,.24f,.16f),view,.17f+.07f*Mathf.Sin(13*t));
                break;
        }
    }
    void OnDestroy()
    {
        Destroy(feather);Destroy(star);Destroy(drop);
        Destroy(white);Destroy(gold);Destroy(blue);
    }
}

