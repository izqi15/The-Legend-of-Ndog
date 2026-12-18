#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.SceneManagement;

// Runtime meshes use Shader.Find. Keep actual shader references in the built scene.
public sealed class ChapterBuild : IProcessSceneWithReport
{
    public int callbackOrder => 0;
    public void OnProcessScene(Scene scene, BuildReport report)
    {
        if (report == null || scene.path != "Assets/Prototype.unity") return;
        foreach (var root in scene.GetRootGameObjects())
        {
            var setup = root.GetComponent<PrototypeSetup>();
            if (setup == null) continue;
            setup.buildShaders = new Shader[] {
                Require("Universal Render Pipeline/Lit"),
                Require("Universal Render Pipeline/Unlit"),
                Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Require("Universal Render Pipeline/Unlit")
            };
            return;
        }
        throw new BuildFailedException("Cannot find PrototypeSetup in Assets/Prototype.unity");
    }

    private static Shader Require(string id)
    {
        var shader = Shader.Find(id);
        if (shader == null) throw new BuildFailedException("Missing URP shader " + id);
        return shader;
    }
}
#endif
