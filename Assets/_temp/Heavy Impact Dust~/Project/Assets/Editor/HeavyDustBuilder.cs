using System; using System.IO; using System.Linq; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine; using UnityEngine.Rendering;
/// <summary>Создаёт и проверяет одноразовый пылевой эффект тяжёлого удара о землю.</summary>
public static class HeavyDustBuilder {
 const string Output="Assets/Output/ParticleHeavyGroundImpact_prefab.prefab";
 static Material material;
 static ParticleSystem Layer(GameObject root,string name,int count,float delay,float minLife,float maxLife,float minSpeed,float maxSpeed,float minSize,float maxSize,float angle,float radius,float alpha){
  var go=new GameObject(name);go.transform.SetParent(root.transform,false);go.transform.localPosition=new Vector3(0,.08f,0);var ps=go.AddComponent<ParticleSystem>();ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
  var main=ps.main;main.duration=.12f;main.loop=false;main.playOnAwake=false;main.stopAction=ParticleSystemStopAction.None;main.simulationSpace=ParticleSystemSimulationSpace.World;main.startDelay=delay;main.startLifetime=new ParticleSystem.MinMaxCurve(minLife,maxLife);main.startSpeed=new ParticleSystem.MinMaxCurve(minSpeed,maxSpeed);main.startSize=new ParticleSystem.MinMaxCurve(minSize,maxSize);main.startRotation=new ParticleSystem.MinMaxCurve(0,Mathf.PI*2);main.maxParticles=count;main.cullingMode=ParticleSystemCullingMode.Automatic;
  main.startColor=new ParticleSystem.MinMaxGradient(new Color(.55f,.49f,.40f,alpha*.85f),new Color(.75f,.67f,.55f,alpha));
  var emission=ps.emission;emission.rateOverTime=0;emission.rateOverDistance=0;emission.SetBursts(new[]{new ParticleSystem.Burst(0,(short)count)});
  var shape=ps.shape;shape.shapeType=ParticleSystemShapeType.Cone;shape.angle=angle;shape.radius=radius;shape.radiusThickness=name=="Ground Burst"?.18f:1f;shape.rotation=new Vector3(-90,0,0);
  var size=ps.sizeOverLifetime;size.enabled=true;size.size=new ParticleSystem.MinMaxCurve(1,new AnimationCurve(new Keyframe(0,.55f),new Keyframe(.18f,1),new Keyframe(1,2.1f)));
  var fade=ps.colorOverLifetime;fade.enabled=true;var gradient=new Gradient();gradient.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(1,.035f),new GradientAlphaKey(.85f,.26f),new GradientAlphaKey(.3f,.65f),new GradientAlphaKey(0,1)});fade.color=gradient;
  var limit=ps.limitVelocityOverLifetime;limit.enabled=true;limit.limit=new ParticleSystem.MinMaxCurve(name=="Ground Burst"?10f:3f,new AnimationCurve(new Keyframe(0,1),new Keyframe(.15f,1),new Keyframe(.4f,.15f),new Keyframe(1,.025f)));limit.dampen=.5f;
  var rotation=ps.rotationOverLifetime;rotation.enabled=true;rotation.z=new ParticleSystem.MinMaxCurve(-.2f,.2f);
  var renderer=go.GetComponent<ParticleSystemRenderer>();renderer.sharedMaterial=material;renderer.renderMode=ParticleSystemRenderMode.Billboard;renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;renderer.lightProbeUsage=LightProbeUsage.Off;renderer.reflectionProbeUsage=ReflectionProbeUsage.Off;renderer.maxParticleSize=1;renderer.sortMode=ParticleSystemSortMode.Distance;
  return ps;
 }
 public static void Build(){try{
  EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
  material=AssetDatabase.LoadAssetAtPath<Material>("Assets/Shared/Bones Smoke.mat");if(material==null)throw new Exception("Не найден существующий материал пыли.");
  var root=new GameObject("ParticleHeavyGroundImpact_prefab");
  Layer(root,"Ground Burst",48,0,1.05f,1.65f,7f,11f,.8f,1.25f,87,.55f,.48f);
  Layer(root,"Impact Core",24,0,1.5f,2.4f,1.0f,2.4f,1.1f,1.7f,62,.6f,.58f);
  Layer(root,"Rising Dust",16,.055f,2.0f,2.9f,2.0f,3.8f,.9f,1.4f,32,.8f,.36f);
  PrefabUtility.SaveAsPrefabAsset(root,Output);AssetDatabase.SaveAssets();
  var saved=AssetDatabase.LoadAssetAtPath<GameObject>(Output);var systems=saved.GetComponentsInChildren<ParticleSystem>(true);if(systems.Length!=3)throw new Exception("Ожидались три слоя пыли.");
  foreach(var ps in systems){if(ps.main.loop||ps.main.playOnAwake||ps.collision.enabled||ps.noise.enabled||ps.lights.enabled)throw new Exception("Лишняя нагрузка или неверный режим частиц.");if(ps.GetComponent<ParticleSystemRenderer>().sharedMaterial!=material)throw new Exception("Повреждена ссылка материала.");}
  foreach(var ps in root.GetComponentsInChildren<ParticleSystem>()){ps.useAutoRandomSeed=false;ps.randomSeed=(uint)(1531+ps.main.maxParticles);}
  var previewMaterial=new Material(Shader.Find("Hidden/WoodDustPreview"));previewMaterial.SetTexture("_BaseMap",material.GetTexture("_BaseMap"));previewMaterial.SetColor("_BaseColor",material.GetColor("_BaseColor"));foreach(var r in root.GetComponentsInChildren<ParticleSystemRenderer>())r.sharedMaterial=previewMaterial;
  var ground=GameObject.CreatePrimitive(PrimitiveType.Plane);ground.transform.localScale=Vector3.one*20;ground.transform.position=Vector3.down*.02f;var groundMat=new Material(Shader.Find("Unlit/Color"));groundMat.color=new Color(.19f,.18f,.16f);ground.GetComponent<Renderer>().sharedMaterial=groundMat;
  var camera=new GameObject("Preview Camera").AddComponent<Camera>();camera.transform.position=new Vector3(8,5,-10);camera.transform.LookAt(new Vector3(0,.9f,0));camera.orthographic=true;camera.orthographicSize=4.3f;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.075f,.075f,.075f);camera.nearClipPlane=.05f;camera.farClipPlane=80;
  const int width=640,height=400;var rt=new RenderTexture(width,height,24);camera.targetTexture=rt;var frame=new Texture2D(width,height,TextureFormat.RGB24,false);
  Directory.CreateDirectory("Assets/Output/Frames");int peak=0;float maxHeight=0,maxRadius=0;
  for(int index=0;index<61;index++){
   float time=index*.05f;foreach(var ps in root.GetComponentsInChildren<ParticleSystem>()){ps.Simulate(time,false,true,true);peak=Math.Max(peak,root.GetComponentsInChildren<ParticleSystem>().Sum(x=>x.particleCount));var particles=new ParticleSystem.Particle[ps.main.maxParticles];int count=ps.GetParticles(particles);for(int j=0;j<count;j++){maxHeight=Mathf.Max(maxHeight,particles[j].position.y);maxRadius=Mathf.Max(maxRadius,new Vector2(particles[j].position.x,particles[j].position.z).magnitude);}}
   camera.Render();RenderTexture.active=rt;frame.ReadPixels(new Rect(0,0,width,height),0,0);frame.Apply();File.WriteAllBytes("Assets/Output/Frames/frame_"+index.ToString("D3")+".png",frame.EncodeToPNG());
  }
  RenderTexture.active=null;
  foreach(var ps in root.GetComponentsInChildren<ParticleSystem>()){ps.Simulate(3.5f,false,true,true);if(ps.particleCount!=0)throw new Exception("Частицы не исчезли за 3.5 секунды: "+ps.name+" count="+ps.particleCount);}
  File.WriteAllText("Assets/Output/verification.txt",$"PASS: prefab reload, 3 finite layers, shared material, no collision/noise/lights; peak {peak} particles; max center height {maxHeight:F2}m; max center radius {maxRadius:F2}m; zero particles at 3.5s.\nPreview uses the existing texture and an alpha-blended substitute shader in an isolated built-in renderer project.");
  EditorApplication.Exit(0);
 }catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}}
}
