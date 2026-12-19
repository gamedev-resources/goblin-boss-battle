using UnityEngine;
using System;

public class Fighter : MonoBehaviour
{
    public float maximum=100;
    public float Health {get;private set;}
    public event Action<float,Vector3,Kind> Hit;
    public event Action Damaged;
    Renderer body;
    Color normal;
    float flash;
    void Awake()
    {
        Health=maximum;
        body=transform.Find("Visual/Body").GetComponent<Renderer>();
        normal=body.material.color;
    }
    public void Strike(float amount,Vector3 force,Kind kind)
    {
        if(Health>0) Hit?.Invoke(amount,force,kind);
    }
    public void Hurt(float damage)
    {
        Health=Mathf.Max(0,Health-damage);
        flash=Health>0?.13f:0f;
        body.material.color=flash>0?new Color(2,.12f,.08f):normal;
        Damaged?.Invoke();
    }
    void Update()
    {
        if(flash>0 && (flash-=Time.deltaTime)<=0) body.material.color=normal;
    }
}
