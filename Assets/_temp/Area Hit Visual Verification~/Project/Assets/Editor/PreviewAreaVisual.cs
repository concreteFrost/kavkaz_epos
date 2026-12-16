using System.IO;
using UnityEditor;
using UnityEngine;
public static class PreviewAreaVisual
{
    public static void Run()
    {
        var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
        var material = new Material(Shader.Find("Unlit/Color")); material.color = new Color(.12f,.13f,.1f);
        ground.GetComponent<Renderer>().sharedMaterial = material;
        var camera = new GameObject("Camera").AddComponent<Camera>();
        camera.transform.position = new Vector3(6,7,-9); camera.transform.LookAt(new Vector3(0,1.5f,0));
        camera.orthographic = true; camera.orthographicSize = 4.5f; camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = new Color(.04f,.04f,.05f);
        camera.targetTexture = new RenderTexture(900,900,24);
        Capture(camera,"AreaHitWarning_prefab",.35f,"warning.png");
        Capture(camera,"SkvernaAreaHitVisual_prefab",.12f,"impact.png");
        EditorApplication.Exit(0);
    }
    static void Capture(Camera camera,string prefab,float time,string path)
    {
        var effect = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Output/"+prefab+".prefab"));
        foreach(var p in effect.GetComponentsInChildren<ParticleSystem>()) p.Simulate(time,false,true,true);
        camera.Render(); RenderTexture.active=camera.targetTexture;
        var texture = new Texture2D(900,900,TextureFormat.RGB24,false); texture.ReadPixels(new Rect(0,0,900,900),0,0); texture.Apply();
        File.WriteAllBytes("../"+path, texture.EncodeToPNG()); Object.DestroyImmediate(effect); Object.DestroyImmediate(texture);
    }
}
