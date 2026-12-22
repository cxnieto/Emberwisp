using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

public static class EmberwispSetup
{
    const string Root = "Assets/Emberwisp", Mats = Root + "/Resources/Mats/", ScenePath = Root + "/Scenes/Main.unity";

    [MenuItem("Emberwisp/Build Scene")]
    public static void BuildScene()
    {
        Directory.CreateDirectory(Mats);
        Directory.CreateDirectory(Root + "/Scenes");
        AssetDatabase.Refresh();
        AssetDatabase.ImportAsset(Root + "/Resources", ImportAssetOptions.ForceUpdate | ImportAssetOptions.ImportRecursive);

        Mat("M_Cloth", "Emberwisp/Cloth");
        Mat("M_Dark", "Emberwisp/Dark");
        Mat("M_Puppet", "Emberwisp/Puppet");
        Mat("M_Danger", "Emberwisp/Puppet").SetFloat("_RimSize", 4.5f);
        Mat("M_Spark", "Emberwisp/Puppet").SetTexture("_MainTex", AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/spark.png"));

        var rp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/PC_RPAsset.asset");
        rp.renderScale = 1f;
        rp.msaaSampleCount = 1;
        EditorUtility.SetDirty(rp);
        var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>("Assets/Settings/PC_Renderer.asset");
        foreach (var f in renderer.rendererFeatures) f.SetActive(false);
        EditorUtility.SetDirty(renderer);

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var cam = new GameObject("Main Camera") { tag = "MainCamera" }.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = 5f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.075f, 0.05f, 0.07f);
        cam.transform.position = new Vector3(0f, 0f, -10f);
        cam.gameObject.AddComponent<AudioListener>();
        var extra = cam.GetUniversalAdditionalCameraData();
        extra.renderPostProcessing = false;
        extra.antialiasing = AntialiasingMode.None;
        new GameObject("Emberwisp").AddComponent<Game>();

        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/icon.png");
        if (icon) PlayerSettings.SetIcons(UnityEditor.Build.NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
        PlayerSettings.bundleVersion = "2.0.0";
        AssetDatabase.SaveAssets();
        Debug.Log("Emberwisp scene built");
    }

    static Material Mat(string name, string shader)
    {
        string path = Mats + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!m)
        {
            m = new Material(Shader.Find(shader));
            AssetDatabase.CreateAsset(m, path);
        }
        m.shader = Shader.Find(shader);
        EditorUtility.SetDirty(m);
        return m;
    }

    [MenuItem("Emberwisp/Build Windows")]
    public static void BuildWindows()
    {
        string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
        BuildReport report = BuildPipeline.BuildPlayer(scenes, Path.Combine("Builds", "Windows", "Emberwisp.exe"), BuildTarget.StandaloneWindows64, BuildOptions.None);
        BuildSummary s = report.summary;
        Debug.Log($"Emberwisp build: {s.result}, errors={s.totalErrors}, warnings={s.totalWarnings}, size={s.totalSize / (1024 * 1024)} MB");
    }

    [MenuItem("Emberwisp/Clear Progress")]
    public static void ClearProgress() => PlayerPrefs.DeleteAll();
}
