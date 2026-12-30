using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEditor.XR.OpenXR.Features;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEngine;
using UnityEngine.XR.Management;
using UnityEngine.XR.OpenXR;

namespace Branchbound.EditorTools
{
    /// <summary>Menu: Branchbound > ... (scene, settings, baking and APK builds).</summary>
    public static class ProjectSetup
    {
        const string Root = "Assets/MonkeyGame";
        const string Boot = Root + "/Scenes/Boot.unity";
        const string OpenXR = "UnityEngine.XR.OpenXR.OpenXRLoader";

        [MenuItem("Branchbound/1. Set Up Project")]
        public static void SetUp()
        {
            Directory.CreateDirectory(Root + "/Scenes");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            // Maps enable fog at runtime; the build keeps the fog shader variants only if a scene uses fog.
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            EditorSceneManager.SaveScene(scene, Boot);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(Boot, true) };

            PlayerSettings.companyName = "BananaTagers";
            PlayerSettings.productName = "Banana Tagers";
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.bananatagers.game");
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.forceInternetPermission = true;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            AssetDatabase.SaveAssets();
            Debug.Log("Branchbound set up. Press Play to try it with mouse and keyboard.");
        }

        [MenuItem("Branchbound/2. Build Quest APK")]
        public static void BuildQuest() { Build(true, "Builds/BananaTagers-Quest.apk"); }

        [MenuItem("Branchbound/3. Build Android Phone APK")]
        public static void BuildPhone() { Build(false, "Builds/BananaTagers-Phone.apk"); }

        static void Build(bool vr, string path)
        {
            if (!File.Exists(Boot)) SetUp();
            ConfigureAndroid(vr);
            Directory.CreateDirectory("Builds");
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { Boot }, locationPathName = path, target = BuildTarget.Android,
            });
            if (report.summary.result == BuildResult.Succeeded) Debug.Log("Built " + path);
            else Debug.LogError("Build failed; see the Console above.");
        }

        /// <summary>
        /// For Unity Build Automation (cloud builds with no computer): put
        /// Branchbound.EditorTools.ProjectSetup.CloudPreExport in "Pre-export method name".
        /// </summary>
        public static void CloudPreExport()
        {
            SetUp();
            ConfigureAndroid(true);
            EditorUserBuildSettings.buildAppBundle = false;   // an .apk can be installed directly
            AssetDatabase.SaveAssets();
        }

        static void ConfigureAndroid(bool vr)
        {
            const BuildTargetGroup group = BuildTargetGroup.Android;
            // Create the XR settings if nobody has opened Project Settings yet.
            XRGeneralSettingsPerBuildTarget settings;
            if (!EditorBuildSettings.TryGetConfigObject(XRGeneralSettings.k_SettingsKey, out settings) || settings == null)
            {
                Directory.CreateDirectory("Assets/XR");
                settings = ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>();
                AssetDatabase.CreateAsset(settings, "Assets/XR/XRGeneralSettingsPerBuildTarget.asset");
                EditorBuildSettings.AddConfigObject(XRGeneralSettings.k_SettingsKey, settings, true);
            }
            if (!settings.HasSettingsForBuildTarget(group)) settings.CreateDefaultSettingsForBuildTarget(group);
            if (!settings.HasManagerSettingsForBuildTarget(group)) settings.CreateDefaultManagerSettingsForBuildTarget(group);

            var all = settings.SettingsForBuildTarget(group);
            if (vr) XRPackageMetadataStore.AssignLoader(all.Manager, OpenXR, group);
            else XRPackageMetadataStore.RemoveLoader(all.Manager, OpenXR, group);
            all.InitManagerOnStart = vr;
            if (vr) EnableQuestFeatures();
            EditorUtility.SetDirty(settings);
            EditorUtility.SetDirty(all);
            EditorUtility.SetDirty(all.Manager);
            PlayerSettings.Android.minSdkVersion = (AndroidSdkVersions)(vr ? 32 : 26);
            AssetDatabase.SaveAssets();
        }

        /// <summary>Turns on Quest support and the Touch controllers, so nobody has to tick them by hand.</summary>
        static void EnableQuestFeatures()
        {
            FeatureHelpers.RefreshFeatures(BuildTargetGroup.Android);
            var settings = OpenXRSettings.GetSettingsForBuildTargetGroup(BuildTargetGroup.Android);
            if (settings == null) { Debug.LogError("OpenXR settings are missing: open Project Settings > XR Plug-in Management once."); return; }
            foreach (var feature in settings.GetFeatures())
            {
                string type = feature.GetType().Name;
                if (type != "MetaQuestFeature" && type != "OculusTouchControllerProfile" &&
                    type != "MetaQuestTouchPlusControllerProfile") continue;
                feature.enabled = true;
                EditorUtility.SetDirty(feature);
            }
            EditorUtility.SetDirty(settings);
        }

        [MenuItem("Branchbound/Bake Map Scenes and Monkey Prefab")]
        public static void Bake()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            SaveData.Load();
            Directory.CreateDirectory(Root + "/Scenes");
            Directory.CreateDirectory(Root + "/Prefabs");
            Directory.CreateDirectory(Root + "/Materials");
            for (int i = 0; i < Maps.Names.Length; i++)
            {
                var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
                var root = new GameObject(Maps.Names[i]);
                Maps.Build(i, root.transform);
                SaveMaterials(root);
                EditorSceneManager.SaveScene(scene, Root + "/Scenes/" + Maps.Names[i] + "Preview.unity");
            }
            var monkey = MonkeyAvatar.Create("Monkey", false);
            monkey.SetPose(new Vector3(0, 1.2f, 0), Quaternion.identity, new Vector3(-0.4f, 0.7f, 0.3f), Quaternion.identity,
                new Vector3(0.4f, 0.7f, 0.3f), Quaternion.identity);
            SaveMaterials(monkey.gameObject);
            Directory.CreateDirectory(Root + "/Meshes");
            int meshNumber = 0;
            foreach (var filter in monkey.GetComponentsInChildren<MeshFilter>())     // generated shapes must be assets too
                if (filter.sharedMesh != null && !AssetDatabase.Contains(filter.sharedMesh))
                    AssetDatabase.CreateAsset(filter.sharedMesh, Root + "/Meshes/Monkey" + meshNumber++ + ".asset");
            PrefabUtility.SaveAsPrefabAsset(monkey.gameObject, Root + "/Prefabs/Monkey.prefab");
            Object.DestroyImmediate(monkey.gameObject);
            AssetDatabase.SaveAssets();
            EditorSceneManager.OpenScene(Root + "/Scenes/ForestPreview.unity");
        }

        static void SaveMaterials(GameObject root)
        {
            foreach (var r in root.GetComponentsInChildren<MeshRenderer>())
            {
                var m = r.sharedMaterial;
                if (m == null || AssetDatabase.Contains(m) || !m.name.StartsWith("BB_")) continue;
                string path = Root + "/Materials/" + m.name + ".mat";
                var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (existing != null) r.sharedMaterial = existing;
                else AssetDatabase.CreateAsset(m, path);
            }
        }
    }
}
