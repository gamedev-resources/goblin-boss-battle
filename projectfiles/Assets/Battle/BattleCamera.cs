using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;

public class BattleCamera : MonoBehaviour
{
    public Goblin player;
    public float sensitivity=.19f,follow=10,pitch=54,minimumDistance=10;
    public Quaternion Heading => Quaternion.Euler(0,yaw,0);
    float yaw,shake,distance;
    Vector3 focus;
    readonly Dictionary<Transform,Renderer[]> cutaways=new();
    Camera cam;
    void Start()
    {
        cam=GetComponent<Camera>();
        foreach(Transform t in GameObject.Find("Great Hall").transform)
            if(t.name=="Wall") cutaways.Add(t,t.GetComponentsInChildren<Renderer>());
        Frame(1);
    }
    public void Bump(float amount)=>shake=Mathf.Max(shake,amount);
    void LateUpdate()
    {
        if(player.OpeningProgress>=1 && Goblin.Press(player.orbit)) yaw+=Mouse.current.delta.ReadValue().x*sensitivity;
        Frame(1-Mathf.Exp(-follow*Time.unscaledDeltaTime));
    }
    void Frame(float blend)
    {
        Vector3 a=player.transform.position+Vector3.up*.6f;
        Vector3 b=player.opponent.position+Vector3.up*.8f;
        focus=Vector3.Lerp(focus,(a+b)*.5f,blend);
        var rot=Heading*Quaternion.Euler(pitch,0,0);
        var half=Quaternion.Inverse(rot)*(a-b)*.5f;
        float span=Mathf.Max((Mathf.Abs(half.x)+2)/cam.aspect,Mathf.Abs(half.y)+2);
        distance=Mathf.Lerp(distance,Mathf.Max(minimumDistance,span/Mathf.Tan(cam.fieldOfView*Mathf.Deg2Rad*.5f)+Mathf.Abs(half.z)),blend);
        // Leave the lower 15% of the view clear for the player panel.
        var feet=Quaternion.Inverse(rot)*(player.transform.position-focus);
        float halfHeight=(distance+feet.z)*Mathf.Tan(cam.fieldOfView*Mathf.Deg2Rad*.5f);
        float adjustment=Mathf.Min(0,feet.y+.7f*halfHeight);
        var target=focus+rot*Vector3.up*adjustment;
        float radius=distance;
        float progress=player.OpeningProgress;
        if(progress<1)
        {
            // Hold the close shot, then turn and lift before pulling back past the gate.
            float Ease(float start,float end)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(start,end,progress));
            float arc=Ease(.28f,.92f);
            float lift=Ease(.25f,.85f);
            float pull=Ease(.55f,1);
            float front=player.transform.eulerAngles.y+180f;
            rot=Quaternion.Euler(Mathf.Lerp(16,pitch,lift),Mathf.Lerp(front,yaw,arc),0);
            var close=player.transform.position+Vector3.up*Mathf.Lerp(.32f,.55f,Ease(0,.55f));
            target=Vector3.Lerp(close,target,pull);
            radius=Mathf.Lerp(1.95f,distance,pull);
        }
        transform.SetPositionAndRotation(target-rot*Vector3.forward*radius+Random.insideUnitSphere*shake,rot);
        shake=Mathf.MoveTowards(shake,0,Time.unscaledDeltaTime*.65f);
        foreach(var pair in cutaways)
        {
            var t=pair.Key;
            bool hide=Vector3.Dot(t.forward,transform.position)>9;
            foreach(var r in pair.Value) r.enabled=!hide;
        }
    }
}
