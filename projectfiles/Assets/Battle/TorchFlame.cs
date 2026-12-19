using UnityEngine;

public class TorchFlame : MonoBehaviour
{
    float phase;
    Vector3 scale;
    Quaternion facing;

    void Awake()
    {
        phase=Vector3.Dot(transform.position,new Vector3(3.71f,2.1f,5.13f));
        scale=transform.localScale;
        facing=transform.localRotation;
    }

    void Update()
    {
        float t=Time.time+phase;
        float pulse=.10f*Mathf.Sin(13*t)+.055f*Mathf.Sin(23*t+phase);
        transform.localScale=Vector3.Scale(scale,new(1-pulse*.4f,1+pulse,1-pulse*.4f));
        transform.localRotation=facing*Quaternion.Euler(4*Mathf.Sin(9*t),0,6*Mathf.Sin(7*t)+3*Mathf.Sin(17*t));
    }
}
