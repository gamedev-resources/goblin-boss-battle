using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

[RequireComponent(typeof(UIDocument))]
public partial class Encounter : MonoBehaviour
{
    Goblin player;
    Fighter hero,boss;
    BattleMotion bossMotion;
    bool showingResult;
    VisualElement root,health,stamina,enemy,charge,vitals;
    Label prompt,result;
    VisualElement slot;
    Image pickupImage;
    readonly Texture2D[] pickupIcons=new Texture2D[System.Enum.GetValues(typeof(Kind)).Length];
    Camera cam;
    float pause;
    float victoryHold=.65f;
    static readonly Color Ink=new(.045f,.043f,.075f,.9f);
    static readonly Color Brass=new(.74f,.57f,.32f);

    VisualElement Box(float w,float h,Color color,VisualElement parent=null)
    {
        var panel=new VisualElement();
        (parent??root).Add(panel);
        panel.style.position=Position.Absolute;
        panel.style.width=w;
        panel.style.height=h;
        panel.style.backgroundColor=color;
        return panel;
    }
    Label Text(float width,float height,int font)
    {
        var label=new Label();
        root.Add(label);
        var s=label.style;
        s.position=Position.Absolute;
        s.width=width;s.height=height;
        s.fontSize=font;s.unityFontStyleAndWeight=FontStyle.Bold;
        s.color=Color.white;s.backgroundColor=Ink;
        s.unityTextAlign=TextAnchor.MiddleCenter;
        s.whiteSpace=WhiteSpace.Normal;
        s.paddingLeft=s.paddingRight=4;
        return label;
    }
    VisualElement Bar(float w,float h,Color color,VisualElement parent=null)
    {
        var frame=Box(w,h,Ink,parent);
        var bar=Box(w-4,h-4,color,frame);
        bar.style.left=bar.style.top=2;
        return bar;
    }
    void PlayerPanel()
    {
        vitals=Box(360,82,Color.clear);
        vitals.name="PlayerVitals";
        var portrait=Box(82,82,Brass,vitals);
        portrait.name="Portrait";
        Round(portrait,18);
        var artwork=Box(76,76,new Color(.23f,.16f,.10f),portrait);
        artwork.style.left=artwork.style.top=3;
        Round(artwork,15);
        artwork.style.backgroundImage=Resources.Load<Texture2D>("Hud/GoblinPortrait");
        health=PlayerMeter(18,20,new Color(.65f,.83f,.29f));
        stamina=PlayerMeter(10,48,new Color(.27f,.8f,.99f));
    }
    static void Round(VisualElement element,float radius)
    {
        element.style.borderTopLeftRadius=element.style.borderTopRightRadius=radius;
        element.style.borderBottomLeftRadius=element.style.borderBottomRightRadius=radius;
    }
    VisualElement PlayerMeter(int height,int top,Color fillColor)
    {
        var track=Box(260,height,new Color(.23f,.16f,.12f,.86f),vitals);
        Round(track,height/2f);
        track.style.left=96;
        track.style.top=top;
        var fill=Box(260,height,fillColor,track);
        Round(fill,height/2f);
        return fill;
    }
    void Start()
    {
        cam=Camera.main;
        player=FindAnyObjectByType<Goblin>();
        hero=player.GetComponent<Fighter>();
        boss=player.opponent.GetComponent<Fighter>();
        bossMotion=boss.GetComponent<BattleMotion>();
        hero.Damaged+=Impact;
        boss.Damaged+=Impact;
        root=GetComponent<UIDocument>().rootVisualElement;
        enemy=Bar(540,20,new Color(.91f,.21f,.13f));
        PlayerPanel();
        charge=Bar(96,9,Color.cyan);
        slot=Box(94,94,new Color(.20f,.14f,.095f,.88f));
        slot.name="PickupSlot";
        slot.style.left=slot.style.bottom=26;
        Round(slot,16);
        slot.style.borderTopWidth=slot.style.borderRightWidth=slot.style.borderBottomWidth=slot.style.borderLeftWidth=1;
        slot.style.borderTopColor=slot.style.borderRightColor=slot.style.borderBottomColor=slot.style.borderLeftColor=Brass;
        pickupImage=new Image { scaleMode=ScaleMode.ScaleToFit, pickingMode=PickingMode.Ignore };
        pickupImage.style.position=Position.Absolute;
        pickupImage.style.top=pickupImage.style.bottom=4;
        pickupImage.style.left=pickupImage.style.right=4;
        slot.Add(pickupImage);
        foreach(Kind kind in System.Enum.GetValues(typeof(Kind)))
            pickupIcons[(int)kind]=Resources.Load<Texture2D>("Hud/"+kind);
        prompt=Text(186,32,16);
        result=Text(400,116,26);
        result.style.display=DisplayStyle.None;
        PlayOpeningCutscene();
    }
    void Impact()
    {
        cam.GetComponent<BattleCamera>().Bump(.087f);
        pause=.05f;
        if(!player.finished) Time.timeScale=.12f;
    }
    void OnDisable()
    {
        EndOpeningCutscene();
        Time.timeScale=1;
    }
    void Update()
    {
        if(cutscenePlayer)
        {
            UpdateOpeningCutscene();
            return;
        }
        if(pause>0 && (pause-=Time.unscaledDeltaTime)<=0) Time.timeScale=1;
        if(!player.finished && (boss.Health<=0||hero.Health<=0))
        {
            player.finished=true;
            Time.timeScale=1;
            pause=0;
        }
        if(player.finished && !showingResult)
        {
            if(bossMotion && (boss.Health<=0 ? !bossMotion.DeathComplete : bossMotion.SwingInProgress))return;
            // Show the settled pose unobstructed before freezing the world.
            if(boss.Health<=0 && (victoryHold-=Time.unscaledDeltaTime)>0)return;
            showingResult=true;
            Time.timeScale=0;
            result.text=(boss.Health<=0?"Victory":"Defeat")+"\n"+player.restart+"  Restart";
            result.style.display=DisplayStyle.Flex;
        }
        if(showingResult && Keyboard.current!=null && Keyboard.current[player.restart].wasPressedThisFrame)
            Restart();
    }
    public void Restart()
    {
        Time.timeScale=1;
        SceneManager.LoadScene(gameObject.scene.path);
    }
    void LateUpdate()
    {
        if(cutscenePlayer) return;
        float w=root.layout.width,h=root.layout.height;
        if(float.IsNaN(w)||w<=0) return;
        var p=cam.WorldToViewportPoint(player.transform.position+Vector3.up*1.35f);
        float x=p.x*w,y=(1-p.y)*h;
        static void Place(VisualElement el,float left,float top,bool show)
        {
            el.style.left=left;
            el.style.top=top;
            el.style.display=show?DisplayStyle.Flex:DisplayStyle.None;
        }
        Place(enemy.parent,w*.5f-270,24,player.Active);
        Place(vitals,(w-360)*.5f,h-98,!player.finished);
        Place(charge.parent,x-48,y+13,player.Aiming&&!player.finished);
        Place(prompt,Mathf.Clamp(x-93,0,w-186),y-39,player.Active&&player.Near&&!player.Held);
        if(player.Near) prompt.text=player.pickup+"  "+player.Near.name;
        Place(result,w*.5f-200,h*.5f-58,showingResult);
        enemy.style.width=536*boss.Health/boss.maximum;
        health.style.width=260*hero.Health/hero.maximum;
        stamina.style.width=260*player.Stamina;
        stamina.style.backgroundColor=player.Stamina<player.actionCost?
            new Color(1,.48f,.19f):new Color(.27f,.8f,.99f);
        charge.style.width=92*player.Charge;
        var held=player.Held;
        var icon=held?pickupIcons[(int)held.kind]:null;
        if(pickupImage.image!=icon) pickupImage.image=icon;
    }
}

