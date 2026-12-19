using UnityEngine;
using UnityEngine.UIElements;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Linq;
using static UnityEngine.PrimitiveType;

public static partial class Room
{
    public static void Finish()
    {
        var panel=ScriptableObject.CreateInstance<PanelSettings>();
        panel.scaleMode=PanelScaleMode.ScaleWithScreenSize;
        panel.referenceResolution=new(1440,900);
        panel.match=.6f;
        string theme=Root+"Battle.tss";
        System.IO.File.WriteAllText(theme,"@import url(\"unity-theme://default\");");
        AssetDatabase.ImportAsset(theme);
        panel.themeStyleSheet=AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(theme);
        AssetDatabase.CreateAsset(panel,Root+"HUD.asset");
        var ui=Node("Encounter");
        ui.AddComponent<UIDocument>().panelSettings=panel;
        ui.AddComponent<Encounter>();
        var sack=Node("Loot Sack");
        AddArt(sack.transform,"loot_sack",new(0,.46f,0),.92f,180);
        Spawn(sack,new(.96f,0,7.22f));
        var chest=Node("Treasure Chest");
        Shape(chest.transform,"Visual",Cube,new(0,.34f,0),new(1.05f,.68f,.66f),"965125");
        Shape(chest.transform,"Latch",Cube,new(0,.4f,-.34f),new(.18f,.22f,.07f),"FFBC26");
        Spawn(chest,new(-2.85f,0,8.94f));
        var coin=Node("Coin");
        Shape(coin.transform,"Visual",Cylinder,Vector3.zero,new(.22f,.024f,.22f),"FFBC26");
        var prefab=PrefabUtility.SaveAsPrefabAsset(coin,Root+"Prefabs/Coin.prefab");
        Object.DestroyImmediate(coin);
        var pile=Node("Hoard").transform;
        var random=new System.Random(27);
        foreach(var center in new[]{new Vector3(1.34f,.42f,8.95f),new(-1.28f,.42f,9),new(-.78f,0,7.34f),new(2.75f,0,8.53f)})
        for(int i=0;i<35;i++)
        {
            var instance=(GameObject)PrefabUtility.InstantiatePrefab(prefab,pile);
            var offset=new Vector3((float)random.NextDouble()-.5f,0,(float)random.NextDouble()-.5f);
            instance.transform.position=center+offset+Vector3.up*(.025f+Mathf.Max(0,.5f-offset.magnitude)*.6f);
        }
        var scenes=EditorBuildSettings.scenes.Where(s=>s.path!=Path).ToList();
        scenes.Insert(0,new EditorBuildSettingsScene(Path,true));
        EditorBuildSettings.scenes=scenes.ToArray();
        Save();
    }
}
