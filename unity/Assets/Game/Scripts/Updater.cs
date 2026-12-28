using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;

// Updates the game from inside the game: looks for a newer build on GitHub, downloads it when asked, and has Android put it
// over this one. Saves, settings and the icon stay; nothing is uninstalled.
public class Updater : MonoBehaviour
{
    const string Latest = "https://api.github.com/repos/AkumaTheDev/axe-native/releases/latest";
    [System.Serializable] class Asset { public string name, browser_download_url; public long size; }
    [System.Serializable] class Release { public string tag_name; public Asset[] assets; }

    // what the button says; empty: nothing to do
    public string Label { get; private set; } = "";
    public float Share { get; private set; }
    string link;
    long size;
    bool busy;

    static int Mine => int.TryParse(Application.version.Substring(Application.version.LastIndexOf('.') + 1), out int n) ? n : 0;

    IEnumerator Start()
    {
        for (; ; )
        {
            if (!busy && link == null) yield return Check();
            yield return new WaitForSecondsRealtime(120);
        }
    }

    IEnumerator Check()
    {
        using var r = UnityWebRequest.Get(Latest);
        r.timeout = 15;
        yield return r.SendWebRequest();
        if (r.result != UnityWebRequest.Result.Success) yield break;
        var now = JsonUtility.FromJson<Release>(r.downloadHandler.text);
        if (now?.tag_name == null || !now.tag_name.StartsWith("build-") || !int.TryParse(now.tag_name.Substring(6), out int n) || n <= Mine) yield break;
        foreach (var a in now.assets)
            if (a.name.EndsWith(".apk")) { link = a.browser_download_url; size = a.size; Label = $"UPDATE TO {n}  ({size >> 20} MB)"; }
    }

    public void Tap()
    {
        if (link == null || busy) return;
        StartCoroutine(Get());
    }

    IEnumerator Get()
    {
        busy = true;
        string file = Path.Combine(Application.temporaryCachePath, "update.apk");
        if (!File.Exists(file) || new FileInfo(file).Length != size)
        {
            using var r = new UnityWebRequest(link, UnityWebRequest.kHttpVerbGET) { downloadHandler = new DownloadHandlerFile(file) { removeFileOnAbort = true } };
            var go = r.SendWebRequest();
            while (!go.isDone) { Share = r.downloadProgress; Label = $"DOWNLOADING  {Mathf.Max(0, Share) * 100:0}%"; yield return null; }
            if (r.result != UnityWebRequest.Result.Success || new FileInfo(file).Length != size)
            {
                Label = "NO CONNECTION, TAP TO TRY AGAIN";
                Share = 0;
                busy = false;
                yield break;
            }
        }
        Share = 0;
        yield return Install(file);
        busy = false;
    }

    // Android's own installer (AxeInstall.java) puts it over this build
    IEnumerator Install(string file)
    {
        if (Application.platform != RuntimePlatform.Android) yield break;
        AndroidJavaClass tool = null;
        AndroidJavaObject act = null;
        bool may = false, broken = false;
        try
        {
            act = new AndroidJavaClass("com.unity3d.player.UnityPlayer").GetStatic<AndroidJavaObject>("currentActivity");
            tool = new AndroidJavaClass("io.schizod.axe.AxeInstall");
            may = tool.CallStatic<bool>("allowed", act);
            tool.CallStatic(may ? "start" : "askToAllow", may ? new object[] { act, file } : new object[] { act });
        }
        catch (System.Exception e) { Debug.LogException(e); broken = true; }
        if (broken) { Browser(); yield break; }
        if (!may) { Label = "ALLOW IT IN SETTINGS, THEN TAP AGAIN"; yield break; }
        for (; ; )
        {
            string state = tool.GetStatic<string>("state");
            if (state.StartsWith("failed")) { Debug.LogError("AXE update " + state); Label = "NOT INSTALLED, TAP TO TRY AGAIN"; yield break; }
            Label = state == "asking" ? "TAP UPDATE" : "INSTALLING, THEN OPEN THE GAME AGAIN";
            yield return new WaitForSecondsRealtime(.25f);
        }
    }

    // an unusual phone: its browser does the rest
    void Browser()
    {
        Application.OpenURL(link);
        Label = "TAP TO TRY AGAIN";
    }
}
