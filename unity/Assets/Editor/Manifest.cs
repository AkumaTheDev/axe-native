using System.IO;
using UnityEditor.Android;

// The game may update itself (Updater.cs): Android wants that said in the app's manifest.
public class Manifest : IPostGenerateGradleAndroidProject
{
    public int callbackOrder => 1;
    public void OnPostGenerateGradleAndroidProject(string path)
    {
        string file = Path.Combine(path, "src/main/AndroidManifest.xml"), s = File.ReadAllText(file), add = "";
        foreach (string p in new[] { "INTERNET", "REQUEST_INSTALL_PACKAGES", "UPDATE_PACKAGES_WITHOUT_USER_ACTION" })
            if (!s.Contains("android.permission." + p + "\"")) add += "  <uses-permission android:name=\"android.permission." + p + "\" />\n";
        int at = s.LastIndexOf("</manifest>");
        if (at < 0) throw new System.Exception("no manifest end in " + file);
        File.WriteAllText(file, s.Substring(0, at) + add + s.Substring(at));
        UnityEngine.Debug.Log("AXE manifest allows updating");
    }
}
