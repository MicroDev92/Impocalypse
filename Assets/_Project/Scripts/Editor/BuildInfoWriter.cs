using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

/// <summary>
/// Stamps every player build with its date (Resources/build_info.txt), which the
/// main menu shows next to the version - so a playtester's screenshot says which
/// build they were on.
/// </summary>
public class BuildInfoWriter : IPreprocessBuildWithReport
{
    public int callbackOrder => 0;

    public void OnPreprocessBuild(BuildReport report)
    {
        const string path = "Assets/Resources/build_info.txt";
        File.WriteAllText(path, DateTime.Now.ToString("yyyy-MM-dd HH:mm"));
        AssetDatabase.ImportAsset(path);
    }
}
