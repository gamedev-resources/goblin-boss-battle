using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using Unity.AI.Navigation;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using static UnityEngine.PrimitiveType;

public static partial class Room
{
    const string Root="Assets/Battle/";
    const string Path="Assets/Scenes/ThroneRoom.unity";
    static Transform hall;
    static Material Paint(string hex, bool unlit=false)
    {
        string path=Root+"Materials/"+hex+(unlit?"Glow":"")+".mat";
        var m=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(m) return m;
        m=new Material(Shader.Find("Universal Render Pipeline/"+(unlit?"Unlit":"Lit")));
        ColorUtility.TryParseHtmlString("#"+hex,out var col);
        m.color=col;
        if(!unlit) m.SetFloat("_Smoothness",.23f);
        AssetDatabase.CreateAsset(m,path);
        return m;
    }
    static GameObject Node(string name,Transform parent=null)
    {
        var o=new GameObject(name);
        o.transform.SetParent(parent,false);
        return o;
    }
    internal static void AddArt(Transform parent,string name,Vector3 center,float height,float yaw=0)
    {
        string path=Root+"Art/"+name;
        var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path+".obj");
        var obj=Node(name,parent);
        var t=obj.transform;
        t.localRotation=Quaternion.Euler(0,yaw,0);
        t.localScale=Vector3.one*(height/mesh.bounds.size.y);
        t.localPosition=center-t.localRotation*(mesh.bounds.center*t.localScale.x);
        obj.AddComponent<MeshFilter>().sharedMesh=mesh;
        obj.AddComponent<MeshRenderer>().sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>(path+".mat");
    }
    static GameObject Shape(Transform parent,string name,PrimitiveType type,Vector3 pos,Vector3 size,string color,bool solid=false)
    {
        var o=GameObject.CreatePrimitive(type);
        o.name=name;
        o.transform.SetParent(parent,false);
        o.transform.localPosition=pos;
        o.transform.localScale=size;
        o.GetComponent<Renderer>().sharedMaterial=Paint(color);
        if(!solid) Object.DestroyImmediate(o.GetComponent<Collider>());
        return o;
    }
    static GameObject Box(string name,float x,float y,float z,float w,float h,float d,string color="787C84",bool solid=true)
        => Shape(hall,name,Cube,new(x,y,z),new(w,h,d),color,solid);
    static void Save()
    {
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene(),Path);
        AssetDatabase.SaveAssets();
    }
    public static void Arena()
    {
        if(SceneManager.GetActiveScene().isDirty || System.IO.File.Exists(Path)) throw new System.InvalidOperationException("Check scene before creating arena");
        foreach(string folder in new[]{"Materials","Prefabs"})
            if(!AssetDatabase.IsValidFolder(Root+folder)) AssetDatabase.CreateFolder("Assets/Battle",folder);
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
        hall=Node("Great Hall").transform;
        Box("Foundation",0,-.11f,0,8.4f,.2f,8.4f,"494C54");
        for(int x=0;x<8;x++) for(int z=0;z<8;z++)
            Box("Flagstone",x-3.5f,-.012f,z-3.5f,.987f,.024f,.987f,(x*7+z*3)%5<2?"96979B":"909195",false);
        for(int i=0;i<4;i++)
        {
            var wall=Node("Wall",hall).transform;
            wall.localRotation=Quaternion.Euler(0,i*90,0);
            Shape(wall,"Stone",Cube,new(0,1.4f,4.15f),new(8.6f,2.8f,.3f),"696C75",true);
            Shape(wall,"Plinth",Cube,new(0,.14f,4),new(8,.28f,.16f),"525560");
            Shape(wall,"Cornice",Cube,new(0,2.72f,4),new(8,.2f,.24f),"93949B");
            foreach(int s in new[]{-1,1})
            {
                Shape(wall,"Pier",Cube,new(s*2.64f,1.4f,4),new(.34f,2.8f,.3f),"80838B");
                if(i!=2) continue;
                Shape(wall,"Gate",Cube,new(.63f*s,1.17f,3.96f),new(1.23f,2.34f,.1f),"41444C");
                Shape(wall,"Handle",Sphere,new(.18f*s,1,3.86f),Vector3.one*.14f,"BABBC0");
                Shape(wall,"Jamb",Cube,new(s*1.35f,1.2f,3.9f),new(.2f,2.4f,.26f),"ABACB2");
            }
        }
        Box("Dais",0,.21f,3.18f,4,.42f,1.65f,"686B74");
        for(int j=0;j<3;j++) Box("Step",0,.07f*j+.07f,1.87f+j*.29f,3.3f,.14f*(j+1),.31f,"A7A8AE");
        Box("Seat",0,.73f,3.33f,1.38f,.62f,1,"4D505A");
        Box("High back",0,1.54f,3.78f,1.45f,2.24f,.23f,"4D505A");
        Box("Inset",0,1.75f,3.64f,1.1f,1.42f,.06f,"777A84",false);
        foreach(int s in new[]{-1,1})
        {
            Box("Arm",s*.66f,1.18f,3.3f,.2f,.44f,1,"A2A5AC");
            foreach(float z in new[]{-1.42f,1.12f})
            {
                var p=Node("Column",hall).transform;
                p.localPosition=new(s*2.18f,0,z);
                Shape(p,"Shaft",Cylinder,new(0,1.2f,0),new(.54f,1.2f,.54f),"767985",true);
                foreach(float y in new[]{.12f,2.35f}) Shape(p,"Trim",Cube,new(0,y,0),new(.7f,.24f,.7f),"545863",true);
            }
        }
        var sun=Node("Skylight").AddComponent<Light>();
        sun.type=LightType.Directional;
        sun.transform.rotation=Quaternion.Euler(63,-32,0);
        sun.intensity=1.65f;
        sun.shadows=LightShadows.Soft;
        RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight=new Color(.68f,.7f,.79f);
        var cam=Node("Main Camera").AddComponent<Camera>();
        cam.tag="MainCamera";
        cam.gameObject.AddComponent<AudioListener>();
        cam.transform.SetPositionAndRotation(new(0,8,-6),Quaternion.Euler(53,0,0));
        cam.fieldOfView=52;
        cam.clearFlags=CameraClearFlags.SolidColor;
        cam.backgroundColor=new Color(.07f,.08f,.11f);
        var surface=hall.gameObject.AddComponent<NavMeshSurface>();
        surface.collectObjects=CollectObjects.Children;
        surface.useGeometry=NavMeshCollectGeometry.PhysicsColliders;
        surface.overrideVoxelSize=true;
        surface.voxelSize=.06f;
        surface.BuildNavMesh();
        AssetDatabase.CreateAsset(surface.navMeshData,Root+"Hall.asset");
        Save();
    }
}
