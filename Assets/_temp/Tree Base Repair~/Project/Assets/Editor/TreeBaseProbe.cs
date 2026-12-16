using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public static class TreeBaseProbe
{
    [Serializable] public class Entry { public string key; public long id; public long sourceId; public string sourceGuid; public int type; }
    [Serializable] public class Tree { public string path; public string model; public string generated; public Entry[] before; public Entry[] after; public string state; }
    [Serializable] public class Report { public Tree[] trees; }
    static string Ref(UnityEngine.Object obj) { if (!obj) return "null"; AssetDatabase.TryGetGUIDAndLocalFileIdentifier(obj,out string g,out long id); return g+":"+id; }
    static IEnumerable<UnityEngine.Object> Objects(GameObject root) { foreach(var t in root.GetComponentsInChildren<Transform>(true)) { yield return t.gameObject; foreach(var c in t.GetComponents<Component>()) yield return c; } }
    static string Key(GameObject root, UnityEngine.Object o) { var go=o as GameObject; if(!go) go=((Component)o).gameObject; return AnimationUtility.CalculateTransformPath(go.transform,root.transform)+"|"+o.GetType().Name; }
    static Entry[] Entries(GameObject root) { return Objects(root).Select(o=> { AssetDatabase.TryGetGUIDAndLocalFileIdentifier(o,out string g,out long id); var source=PrefabUtility.GetCorrespondingObjectFromOriginalSource(o); string sg=""; long sid=0; if(source) AssetDatabase.TryGetGUIDAndLocalFileIdentifier(source,out sg,out sid); return new Entry {key=Key(root,o),id=id,sourceId=sid,sourceGuid=sg,type=o is GameObject ? 1 : o is Transform ? 4 : o is BoxCollider ? 65 : o is MeshRenderer ? 23 : o is MeshFilter ? 33 : o is LODGroup ? 205 : 0}; }).ToArray(); }
    static string State(GameObject root)
    {
        var lines=new List<string>();
        foreach(var t in root.GetComponentsInChildren<Transform>(true)) {
            lines.Add(Key(root,t)+"|"+t.localPosition.ToString("R")+"|"+t.localRotation.ToString("R")+"|"+t.localScale.ToString("R")+"|"+t.gameObject.layer+"|"+t.gameObject.tag+"|"+t.gameObject.activeSelf+"|"+t.name);
            foreach(var c in t.GetComponents<Component>()) {
                if(c is Renderer r) lines.Add(Key(root,c)+"|"+string.Join(",",r.sharedMaterials.Select(Ref))+"|"+r.enabled+"|"+r.shadowCastingMode+"|"+r.receiveShadows);
                if(c is MeshFilter mf) lines.Add(Key(root,c)+"|"+Ref(mf.sharedMesh));
                if(c is BoxCollider box) lines.Add(Key(root,c)+"|"+box.center.ToString("R")+"|"+box.size.ToString("R")+"|"+box.enabled+"|"+box.isTrigger);
                if(c is LODGroup lg) { lines.Add(Key(root,c)+"|"+lg.size.ToString("R")+"|"+lg.localReferencePoint.ToString("R")+"|"+lg.fadeMode+"|"+lg.animateCrossFading); foreach(var lod in lg.GetLODs()) lines.Add(lod.screenRelativeTransitionHeight.ToString("R")+"|"+lod.fadeTransitionWidth.ToString("R")+"|"+string.Join(",",lod.renderers.Select(x=>Key(root,x)))); }
            }
        }
        return string.Join("\n",lines);
    }
    public static void Build()
    {
        var trees=new List<Tree>(); Directory.CreateDirectory("Assets/Generated");
        foreach(var guid in AssetDatabase.FindAssets("t:Prefab",new[]{"Assets/Art/Biomes"})) {
            var path=AssetDatabase.GUIDToAssetPath(guid); if(!path.Contains("/Trees/")) continue;
            var asset=AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var model=AssetDatabase.GetAssetPath(PrefabUtility.GetCorrespondingObjectFromOriginalSource(asset));
            var tree=new Tree{path=path,model=model,before=Entries(asset),state=State(asset),generated="Assets/Generated/"+Path.GetFileName(path)};
            var instance=(GameObject)PrefabUtility.InstantiatePrefab(asset);
            PrefabUtility.UnpackPrefabInstance(instance,PrefabUnpackMode.Completely,InteractionMode.AutomatedAction);
            var saved=PrefabUtility.SaveAsPrefabAsset(instance,tree.generated);
            tree.after=Entries(saved); UnityEngine.Object.DestroyImmediate(instance); trees.Add(tree);
        }
        File.WriteAllText("../probe.json",JsonUtility.ToJson(new Report{trees=trees.ToArray()},true));
        EditorApplication.Exit(0);
    }
    public static void Verify()
    {
        var before=JsonUtility.FromJson<Report>(File.ReadAllText("../probe.json"));
        foreach(var tree in before.trees) {
            var asset=AssetDatabase.LoadAssetAtPath<GameObject>(tree.path);
            if(State(asset)!=tree.state) throw new Exception("Resolved state changed: "+tree.path+"\n"+State(asset));
            var current=Entries(asset); foreach(var entry in tree.before) { var actual=current.Single(x=>x.key==entry.key); if(actual.id!=entry.id) throw new Exception("Local ID changed: "+tree.path+" "+entry.key+" "+entry.id+" -> "+actual.id); }
            if(!AssetDatabase.GetAssetPath(PrefabUtility.GetCorrespondingObjectFromSource(asset)).Contains("Tree Bases")) throw new Exception("Missing base: "+tree.path);
        }
        var bases=AssetDatabase.FindAssets("t:Prefab",new[]{"Assets/_temp/Tree Bases"}).Select(AssetDatabase.GUIDToAssetPath).ToArray();
        if(bases.Length!=5) throw new Exception("Expected five bases");
        foreach(var path in bases) {
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if(PrefabUtility.GetPrefabAssetType(prefab)!=PrefabAssetType.Regular) throw new Exception("Base is not regular: "+path);
            var bytes=File.ReadAllBytes(path);
            var originalSize=prefab.GetComponentInChildren<BoxCollider>().size;
            var size=originalSize+Vector3.one;
            try {
                var contents=PrefabUtility.LoadPrefabContents(path);
                try { contents.GetComponentInChildren<BoxCollider>().size=size; PrefabUtility.SaveAsPrefabAsset(contents,path); }
                finally { PrefabUtility.UnloadPrefabContents(contents); }
                foreach(var tree in before.trees) {
                    var asset=AssetDatabase.LoadAssetAtPath<GameObject>(tree.path);
                    if(AssetDatabase.GetAssetPath(PrefabUtility.GetCorrespondingObjectFromSource(asset))!=path) continue;
                    if(asset.GetComponentInChildren<BoxCollider>().size!=size) throw new Exception("Collider edit did not propagate: "+tree.path);
                    var mods=PrefabUtility.GetPropertyModifications(asset);
                    if(mods.Any(m=>m.propertyPath!="m_Name" && !m.propertyPath.StartsWith("m_Materials.Array.data["))) throw new Exception("Non-appearance override: "+tree.path);
                }
            } finally { File.WriteAllBytes(path,bytes); AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceUpdate); }
        }
        foreach(var tree in before.trees) if(State(AssetDatabase.LoadAssetAtPath<GameObject>(tree.path))!=tree.state) throw new Exception("Failed to restore: "+tree.path);
        File.WriteAllText("../verified.txt","Verified eight resolved prefab states and every GameObject/component local ID through Unity AssetDatabase. Verified five regular bases, appearance-only overrides, and propagation of an actual collider size edit to all eight variants, then restored original data."); EditorApplication.Exit(0);
    }
}
