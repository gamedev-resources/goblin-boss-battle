using UnityEditor;
using UnityEngine;
using System.IO;
using System.Linq;
using System.Collections.Generic;

// Run Tools/bake_characters.py first. Only the final mesh and texture are imported per rig.
public static class BattleRigImport
{
    const string Base="Assets/Battle/Characters";
    const string Source="Library/BattleImport/";
    static T Save<T>(T value,string path) where T:Object
    {
        var existing=AssetDatabase.LoadAssetAtPath<T>(path);
        if(!existing){AssetDatabase.CreateAsset(value,path);return value;}
        EditorUtility.CopySerialized(value,existing);
        EditorUtility.SetDirty(existing);
        Object.DestroyImmediate(value);
        return existing;
    }
    static Transform New(string name,Transform parent)
    {
        var t=new GameObject(name).transform;
        t.SetParent(parent,false);
        return t;
    }
    [MenuItem("Battle/Import Chicken")]
    public static void ImportChicken()=>Import("Chicken");
    public static void Import(string actor)
    {
        var dir=Base+"/"+actor+"/";
        Directory.CreateDirectory(dir+"Clips");
        var texture=actor+(actor=="Knight"?".jpg":".png");
        File.Copy(Source+texture,dir+texture,true);
        AssetDatabase.Refresh();
        var mat=new Material(Shader.Find(actor=="Chicken"?"Universal Render Pipeline/Unlit":"Universal Render Pipeline/Lit")){name=actor};
        mat.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(dir+texture);
        mat.SetFloat("_Cull",0);
        if(actor=="Chicken")mat.SetColor("_BaseColor",new Color(.84f,.84f,.86f,1));
        else mat.SetFloat("_Smoothness",.23f);
        mat=Save(mat,dir+actor+".mat");
        using var r=new BinaryReader(File.OpenRead(Source+actor+".bin"));
        int I()=>r.ReadInt32();
        float F()=>r.ReadSingle();
        Vector3 V()=>new(F(),F(),F());
        using var edit=new PrefabUtility.EditPrefabContentsScope("Assets/Battle/Prefabs/"+actor+".prefab");
        var root=edit.prefabContentsRoot;
        var visual=root.transform.Find("Visual");
        foreach(Transform child in visual.Cast<Transform>().ToArray())
            if(actor=="Chicken"||child.name=="Body"||child.name=="Facing"||child.name=="Hips"||child.name=="Shield"||child.name=="Sword")
                Object.DestroyImmediate(child.gameObject);
        visual.localScale=Vector3.one*((actor=="Goblin"?1.25f:2.2f)/1.9f);
        var bones=new Transform[I()];
        for(int i=0;i<bones.Length;i++)
        {
            string name=r.ReadString();int parent=I();
            var t=bones[i]=New(name,parent<0?visual:bones[parent]);
            t.localPosition=V();t.localRotation=new Quaternion(F(),F(),F(),F());
        }
        var mesh=new Mesh{name=actor};
        var count=I();
        var indices=Enumerable.Range(0,count).ToArray();
        mesh.vertices=indices.Select(_=>V()).ToArray();
        mesh.normals=indices.Select(_=>V()).ToArray();
        mesh.uv=indices.Select(_=>new Vector2(F(),F())).ToArray();
        var weights=new BoneWeight[count];
        for(int i=0;i<count;i++)weights[i]=new BoneWeight{boneIndex0=I(),boneIndex1=I(),boneIndex2=I(),boneIndex3=I()};
        for(int i=0;i<count;i++)
        {
            weights[i].weight0=F();weights[i].weight1=F();weights[i].weight2=F();weights[i].weight3=F();
        }
        mesh.boneWeights=weights;
        mesh.triangles=Enumerable.Range(0,I()).Select(_=>I()).ToArray();
        mesh.bindposes=bones.Select(t=>t.worldToLocalMatrix*visual.localToWorldMatrix).ToArray();
        mesh.RecalculateTangents();
        var body=New("Body",visual).gameObject.AddComponent<SkinnedMeshRenderer>();
        body.sharedMesh=Save(mesh,dir+actor+".asset");
        body.sharedMaterial=mat;
        body.bones=bones;body.rootBone=visual;body.localBounds=new Bounds(Vector3.up,new Vector3(4,4,4));
        if(actor=="Chicken")
        {
            visual.localScale=Vector3.one*(.66f/1.9f);
            visual.localPosition=Vector3.down*.33f;
            if(!root.GetComponent<ChickenMotion>())root.AddComponent<ChickenMotion>();
            AssetDatabase.SaveAssets();
            return;
        }
        if(!visual.TryGetComponent(out Animator anim))anim=visual.gameObject.AddComponent<Animator>();
        anim.cullingMode=AnimatorCullingMode.AlwaysAnimate;
        if(!root.TryGetComponent(out BattleMotion motion))motion=root.AddComponent<BattleMotion>();
        motion.animator=anim;
        motion.left=bones.First(t=>t.name=="LeftHand");
        motion.right=bones.First(t=>t.name=="RightHand");
        if(actor=="Knight")
        {
            var sword=New("Sword",motion.right);
            FitSword(sword);
            var shield=New("Shield",motion.left);
            shield.localPosition=new(0,.1f,0);
            root.GetComponent<Knight>().shield=shield;
            void Part(Transform handle,string name,Vector3 offset,Vector3 size,string color)
            {
                var obj=GameObject.CreatePrimitive(PrimitiveType.Cube);
                Object.DestroyImmediate(obj.GetComponent<Collider>());
                obj.name=name;obj.transform.SetParent(handle,false);
                obj.transform.localPosition=offset;obj.transform.localScale=size;
                obj.GetComponent<Renderer>().sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/Battle/Materials/"+color+".mat");
            }
            Part(sword,"Hilt",Vector3.zero,new(.38f,.055f,.055f),"39333B");
            Part(sword,"Guard",Vector3.right*.2f,new(.065f,.38f,.08f),"DA9837");
            Part(sword,"Blade",Vector3.right*.77f,new(1.12f,.14f,.05f),"DBF0FF");
            Room.AddArt(shield,"shield",Vector3.zero,.88f);
        }
        var clips=new AnimationClip[I()];
        for(int ci=0;ci<clips.Length;ci++)
        {
            var clip=new AnimationClip{name=r.ReadString(),frameRate=30};
            int frames=I();
            var times=Enumerable.Range(0,frames).Select(_=>F()).ToArray();
            var bindings=new List<EditorCurveBinding>();
            var curves=new List<AnimationCurve>();
            void Track(int index,string property,int channels)
            {
                var path=AnimationUtility.CalculateTransformPath(bones[index],visual);
                var keys=Enumerable.Range(0,channels).Select(_=>new Keyframe[frames]).ToArray();
                for(int frame=0;frame<frames;frame++)
                    for(int d=0;d<channels;d++)keys[d][frame]=new Keyframe(times[frame],F());
                for(int d=0;d<channels;d++)
                {
                    var values=Simplify(keys[d],channels==3?.0015f:.001f);
                    bindings.Add(EditorCurveBinding.FloatCurve(path,typeof(Transform),property+"."+"xyzw"[d]));
                    curves.Add(new AnimationCurve(values));
                }
            }
            Track(0,"m_LocalPosition",3);
            int tracks=I();
            for(int i=0;i<tracks;i++)Track(I(),"m_LocalRotation",4);
            AnimationUtility.SetEditorCurves(clip,bindings.ToArray(),curves.ToArray());
            clip.EnsureQuaternionContinuity();
            var settings=AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime=new[]{0,14,21,721,551,673,674}.Contains(int.Parse(clip.name.Split('_')[0]));
            AnimationUtility.SetAnimationClipSettings(clip,settings);
            clips[ci]=Save(clip,dir+"Clips/"+clip.name+".anim");
        }
        int[] used=actor=="Goblin"?new[]{0,14,21,138,159,178,219,239,276,348,466,490,551}
            :new[]{0,8,14,721,99,138,178,219,237,276,350,490,673,674};
        motion.clips=clips.Where(c=>used.Contains(int.Parse(c.name.Split('_')[0]))).ToArray();
        AssetDatabase.SaveAssets();
    }
    // The clips leave finger bones in their bind pose. Curl them once at import.
    public static void FitSword(Transform sword)
    {
        var wrist=sword.parent;
        sword.SetLocalPositionAndRotation(new(0,.14f,.054f),Quaternion.Euler(0,159,0));
        foreach(var finger in new[]{"Index","Middle","Ring","Little"})
        {
            var joint=wrist.Find("Right"+finger+"Proximal");
            if(!joint)continue;
            foreach(float bend in new[]{46f,52f,28f})
            {
                joint.Rotate(-sword.right,bend,Space.World);
                if(joint.childCount==0)break;
                joint=joint.GetChild(0);
            }
        }
    }
    // Preserve extrema and timing while removing redundant samples from the dense GLB curves.
    static Keyframe[] Simplify(Keyframe[] keys,float tolerance)
    {
        var output=new List<Keyframe>{keys[0]};
        void Segment(int start,int end)
        {
            var a=keys[start];var b=keys[end];
            float slope=(b.value-a.value)/(b.time-a.time);
            float worst=tolerance;
            int split=-1;
            for(int i=start+1;i<end;i++)
            {
                float error=Mathf.Abs(keys[i].value-a.value-slope*(keys[i].time-a.time));
                if(error>worst){worst=error;split=i;}
            }
            if(split>=0){Segment(start,split);Segment(split,end);return;}
            var previous=output[output.Count-1];
            previous.outTangent=slope;
            output[output.Count-1]=previous;
            b.inTangent=slope;
            output.Add(b);
        }
        Segment(0,keys.Length-1);
        return output.ToArray();
    }
}
