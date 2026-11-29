using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

internal static class WaterFootstepRegression
{
    private const string SheepPath = "Assets/Art/Shared/Prefabs/Character Prefabs/Animals/Sheep/SheepVar1_prefab.prefab";
    private const string ReportPath = "Assets/_temp/Water Footstep Regression~/report.txt";
    private const string ReadyKey = "WaterFootstepRegression.Ready";
    private const string DoneKey = "WaterFootstepRegression.Done.v2";
    private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;

    [InitializeOnLoadMethod]
    private static void Initialize()
    {
        EditorApplication.playModeStateChanged -= OnPlayModeChanged;
        EditorApplication.playModeStateChanged += OnPlayModeChanged;
        if (!SessionState.GetBool(ReadyKey, false)) EditorApplication.delayCall += Prepare;
    }

    private static void Prepare()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        Directory.CreateDirectory(Path.GetDirectoryName(ReportPath));
        var report = new StringBuilder();
        Scene scene = EditorSceneManager.NewPreviewScene();
        try
        {
            var sheep = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(SheepPath), scene);
            sheep.GetComponent<Animator>().enabled = false;
            string[] names = { "SHEEP_ L Foot", "SHEEP_ R Foot", "SHEEP_ L Finger0", "SHEEP_ R Finger0" };
            Transform[] bones = sheep.GetComponentsInChildren<Transform>(true);
            Transform[] feet = names.Select(name => bones.Single(bone => bone.name == name)).ToArray();

            foreach (string motion in new[] { "Walk", "Run" })
            {
                string path = "Assets/Art/Animations/Clips/Animals/Sheep/Sheep@" + motion + ".FBX";
                var clip = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>()
                    .Single(asset => !asset.name.StartsWith("__preview__"));
                int samples = Mathf.CeilToInt(clip.length * clip.frameRate) * 2;
                var heights = new float[feet.Length, samples];
                for (int frame = 0; frame < samples; frame++)
                {
                    clip.SampleAnimation(sheep, clip.length * frame / samples);
                    for (int foot = 0; foot < feet.Length; foot++)
                        heights[foot, frame] = sheep.transform.InverseTransformPoint(feet[foot].position).y;
                }

                var phases = new List<float>();
                for (int foot = 0; foot < feet.Length; foot++)
                {
                    float min = float.PositiveInfinity, max = float.NegativeInfinity;
                    for (int frame = 0; frame < samples; frame++)
                    {
                        min = Mathf.Min(min, heights[foot, frame]);
                        max = Mathf.Max(max, heights[foot, frame]);
                    }
                    Require(max - min > 0.001f, "Не удалось измерить движение копыта: " + motion + " / " + names[foot]);
                    float threshold = Mathf.Lerp(min, max, 0.15f);
                    bool found = false;
                    for (int frame = 0; frame < samples; frame++)
                    {
                        int previous = (frame + samples - 1) % samples;
                        if (heights[foot, previous] <= threshold || heights[foot, frame] > threshold) continue;
                        float phase = (float)frame / samples;
                        phases.Add(phase);
                        report.AppendLine(motion + " / " + names[foot] + ": " + phase.ToString("F4", CultureInfo.InvariantCulture));
                        found = true;
                        break;
                    }
                    Require(found, "Не найден момент касания копыта.");
                }

                phases.Sort();
                var merged = new List<float>();
                foreach (float phase in phases)
                    if (merged.Count == 0 || phase - merged[merged.Count - 1] > 1f / samples)
                        merged.Add(phase);
                if (merged.Count > 1 && merged[0] + 1f - merged[merged.Count - 1] <= 1f / samples)
                    merged.RemoveAt(merged.Count - 1);

                string metadata = File.ReadAllText(path + ".meta");
                Require(metadata.Contains("      events: []"), "В клипе уже есть события; автоматическая перезапись запрещена.");
                string newline = metadata.Contains("\r\n") ? "\r\n" : "\n";
                var events = new StringBuilder("      events:" + newline);
                foreach (float phase in merged)
                {
                    events.Append("      - time: ").Append(phase.ToString("R", CultureInfo.InvariantCulture)).Append(newline);
                    events.Append("        functionName: NotifyFootstep").Append(newline);
                    events.Append("        data: \"\"").Append(newline);
                    events.Append("        objectReferenceParameter: {fileID: 0}").Append(newline);
                    events.Append("        floatParameter: 0").Append(newline);
                    events.Append("        intParameter: 0").Append(newline);
                    events.Append("        messageOptions: 0").Append(newline);
                }
                metadata = metadata.Replace("      events: []" + newline, events.ToString());
                File.WriteAllText(path + ".meta", metadata, new UTF8Encoding(false));
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                clip = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>()
                    .Single(asset => !asset.name.StartsWith("__preview__"));
                AnimationEvent[] imported = AnimationUtility.GetAnimationEvents(clip);
                Require(imported.Length == merged.Count, "События не импортированы.");
                for (int i = 0; i < imported.Length; i++)
                    Require(Mathf.Abs(imported[i].time / clip.length - merged[i]) < 0.001f,
                        "Неверная нормализованная позиция события.");
                report.AppendLine("PASS: " + motion + ", событий " + imported.Length + ", длительность " + clip.length);
            }

            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Art/Shared/Prefabs/Character Prefabs/Animals" }))
            {
                var asset = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
                if (asset.GetComponent<AnimalServiceLocator>() != null)
                    Require(asset.GetComponents<CharacterFootstepProvider>().Length == 1, asset.name);
            }
            SessionState.SetBool(ReadyKey, true);
            report.AppendLine("READY: события подготовлены; для проверки требуется Play Mode.");
        }
        catch (Exception exception)
        {
            report.AppendLine("FAIL: " + exception);
            Debug.LogException(exception);
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(scene);
            File.WriteAllText(ReportPath, report.ToString());
        }
    }

    private static void OnPlayModeChanged(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(ReadyKey, false)
            && !SessionState.GetBool(DoneKey, false))
            EditorApplication.delayCall += RunPhysicsTest;
    }

    private static void RunPhysicsTest()
    {
        SessionState.SetBool(DoneKey, true);
        Scene scene = SceneManager.CreateScene("Water Footstep Regression", new CreateSceneParameters(LocalPhysicsMode.Physics3D));
        int requests = 0;
        Action<EnvironmentVFXType, Vector3, Vector3> count = (effect, position, normal) =>
        {
            if (effect == EnvironmentVFXType.WaterSplash) requests++;
        };
        VFXManager.EnvironmentEffectRequested += count;
        try
        {
            Vector3 origin = new Vector3(10000f, 0f, 10000f);
            var waterObject = new GameObject("Water");
            waterObject.SetActive(false);
            SceneManager.MoveGameObjectToScene(waterObject, scene);
            waterObject.transform.position = origin;
            var volume = waterObject.AddComponent<BoxCollider>();
            volume.isTrigger = true;
            volume.size = new Vector3(100f, 2f, 20f);
            var water = waterObject.AddComponent<WaterContact>();
            waterObject.SetActive(true);
            Require(volume.attachedRigidbody != null && volume.attachedRigidbody.isKinematic
                && !volume.attachedRigidbody.useGravity, "У воды нет кинематического тела.");

            var enemy = new GameObject("Enemy Without Rigidbody");
            SceneManager.MoveGameObjectToScene(enemy, scene);
            enemy.transform.position = origin + new Vector3(0f, -0.1f, 0f);
            var capsule = enemy.AddComponent<CapsuleCollider>();
            capsule.height = 2f;
            capsule.center = Vector3.up;
            var provider = enemy.AddComponent<CharacterFootstepProvider>();
            Require(capsule.attachedRigidbody == null, "Проверка требует врага без Rigidbody.");
            Physics.SyncTransforms();
            PhysicsScene physics = scene.GetPhysicsScene();
            physics.Simulate(0.02f);
            Require(((IDictionary)typeof(WaterContact).GetField("providers", Private).GetValue(water)).Count == 1,
                "Физика не зарегистрировала врага без Rigidbody.");
            enemy.transform.position += Vector3.right * 0.25f;
            provider.NotifyFootstep();
            Require(requests == 1, "Шаг врага не запрашивает всплеск.");
            File.AppendAllText(ReportPath, "PASS: настоящий OnTriggerEnter для врага без Rigidbody; шаг запрашивает всплеск.\n");

            var enemyParent = new GameObject("Inactive Enemy Parent");
            enemyParent.SetActive(false);
            SceneManager.MoveGameObjectToScene(enemyParent, scene);
            var enemyAsset = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/Art/Shared/Prefabs/Character Prefabs/Enemies/Kushkaftar/EnemyKushkaftar_prefab.prefab");
            var actualEnemy = UnityEngine.Object.Instantiate(enemyAsset, enemyParent.transform);
            foreach (var behaviour in actualEnemy.GetComponentsInChildren<MonoBehaviour>(true))
                behaviour.enabled = behaviour is CharacterFootstepProvider;
            foreach (var agent in actualEnemy.GetComponentsInChildren<NavMeshAgent>(true)) agent.enabled = false;
            foreach (var renderer in actualEnemy.GetComponentsInChildren<Renderer>(true)) renderer.enabled = false;
            actualEnemy.transform.position = origin + new Vector3(-2f, -0.1f, 0f);
            enemyParent.SetActive(true);
            var enemyAnimator = actualEnemy.GetComponent<Animator>();
            enemyAnimator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            enemyAnimator.applyRootMotion = false;
            var motor = actualEnemy.GetComponent<HumanoidAIMotor>();
            typeof(BaseHumanoidMotor).GetField("moveDirection", Private).SetValue(motor, Vector3.forward);
            motor.UpdateAnimatorLocomotion();
            var enemySource = new EnemyAIAnimatorController();
            enemySource.Init(enemyAnimator, (AnimatorOverrideController)enemyAnimator.runtimeAnimatorController,
                actualEnemy.GetComponentInChildren<CharacterAudioManager>(true), motor, null, null, null, null);
            actualEnemy.GetComponent<CharacterFootstepProvider>().Init(enemySource);
            var updateLocomotion = typeof(BaseHumanoidAnimatorController).GetMethod("UpdateLocomotionState", Private);
            object[] motorArgument = { motor };
            Physics.SyncTransforms();
            physics.Simulate(0.02f);
            int beforeEnemy = requests;
            for (int i = 0; i < 360; i++)
            {
                actualEnemy.transform.position += Vector3.right / 120f;
                Physics.SyncTransforms();
                physics.Simulate(1f / 120f);
                updateLocomotion.Invoke(enemySource, motorArgument);
                enemyAnimator.Update(1f / 120f);
            }
            Require(requests > beforeEnemy, "Анимация Кушкафтара не создаёт всплески.");
            File.AppendAllText(ReportPath, "PASS: настоящий Footstep из анимации Кушкафтара проходит через провайдер и воду.\n");

            var parent = new GameObject("Inactive Animal Parent");
            parent.SetActive(false);
            SceneManager.MoveGameObjectToScene(parent, scene);
            var sheep = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(SheepPath), parent.transform);
            foreach (var behaviour in sheep.GetComponentsInChildren<MonoBehaviour>(true))
                behaviour.enabled = behaviour is CharacterFootstepProvider;
            foreach (var agent in sheep.GetComponentsInChildren<NavMeshAgent>(true)) agent.enabled = false;
            foreach (var renderer in sheep.GetComponentsInChildren<Renderer>(true)) renderer.enabled = false;
            sheep.transform.position = origin + new Vector3(2f, -0.1f, 0f);
            parent.SetActive(true);
            var animator = sheep.GetComponent<Animator>();
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            animator.applyRootMotion = false;
            animator.SetFloat("Speed", 1f);
            animator.Play("Locomotion.Locomotion", 0, 0f);
            Physics.SyncTransforms();
            physics.Simulate(0.02f);
            int before = requests;
            SimulateAnimation(sheep, animator, physics, 1f);
            Require(requests > before, "Анимация ходьбы овцы не создаёт всплески.");
            File.AppendAllText(ReportPath, "PASS: реальные Animation Events из ходьбы овцы создают всплески.\n");

            sheep.transform.position = origin + new Vector3(2f, -0.1f, 0f);
            animator.SetFloat("Speed", 3.5f);
            animator.Play("Locomotion.Locomotion", 0, 0f);
            before = requests;
            SimulateAnimation(sheep, animator, physics, 3.5f);
            Require(requests > before, "Анимация бега овцы не создаёт всплески.");
            File.AppendAllText(ReportPath, "PASS: реальные Animation Events из бега овцы создают всплески.\n");

            animator.SetFloat("Speed", 0f);
            before = requests;
            for (int i = 0; i < 120; i++) animator.Update(1f / 120f);
            Require(requests == before, "Стоящая овца создаёт всплески.");
            File.AppendAllText(ReportPath, "PASS: остановка не создаёт всплесков.\n");

            var manager = UnityEngine.Object.FindFirstObjectByType<VFXManager>();
            Require(manager != null, "Менеджер эффектов отсутствует.");
            var pools = (List<EnvironmentVFXPool>)typeof(VFXManager).GetField("environmentPools", Private).GetValue(manager);
            var pool = pools.Single(item => item.effect == EnvironmentVFXType.WaterSplash);
            Require(pool.instances.Any(particle => particle.IsAlive(true)), "Менеджер не запустил частицы.");
            File.AppendAllText(ReportPath, "PASS: общий VFXManager действительно воспроизводит частицы.\n");
            foreach (var particle in pool.instances)
                particle.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
        catch (Exception exception)
        {
            File.AppendAllText(ReportPath, "FAIL: " + exception + "\n");
            Debug.LogException(exception);
        }
        finally
        {
            VFXManager.EnvironmentEffectRequested -= count;
            SceneManager.UnloadSceneAsync(scene);
            EditorApplication.isPlaying = false;
        }
    }

    private static void SimulateAnimation(GameObject actor, Animator animator, PhysicsScene physics, float speed)
    {
        for (int i = 0; i < 240; i++)
        {
            actor.transform.position += Vector3.right * (speed / 120f);
            Physics.SyncTransforms();
            physics.Simulate(1f / 120f);
            animator.Update(1f / 120f);
        }
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
