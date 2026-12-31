using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;

// Updates the game from inside the game: looks for a newer build on GitHub, downloads it when asked, and has Android put it
// over this one. Saves, settings and the icon stay; nothing is uninstalled.
public class Updater : MonoBehaviour
{
    // the page of the newest build sends one on to its number; GitHub's api would only answer so many times an hour for everyone on one connection
    const string Builds = "https://github.com/AkumaTheDev/axe-native/releases/";

    // what the button says; empty: nothing to do
    public string Label { get; private set; } = "";
    public float Share { get; private set; }
    string link;
    long size;
    bool busy;

    static int Mine => int.TryParse(Application.version.Substring(Application.version.LastIndexOf('.') + 1), out int n) ? n : 0;

    float asked = -99;
    IEnumerator Start()
    {
        for (; ; )
        {
            if (!busy && link == null) { asked = Time.realtimeSinceStartup; yield return Check(); }
            while (link != null || busy || Time.realtimeSinceStartup - asked < 60) yield return new WaitForSecondsRealtime(.5f);
        }
    }
    // back from another app: it looks at once
    void OnApplicationPause(bool paused) { if (!paused && Time.realtimeSinceStartup - asked > 5) asked = -99; }
    void OnApplicationFocus(bool here) => OnApplicationPause(!here);

    // the number in ".../releases/tag/build-28", 0 if it is something else
    public static int Number(string to)
    {
        const string Sign = "/releases/tag/build-";
        int at = to == null ? -1 : to.IndexOf(Sign, System.StringComparison.Ordinal);
        return at >= 0 && int.TryParse(to.Substring(at + Sign.Length), out int n) ? n : 0;
    }

    public static UnityWebRequest Ask(int way)
    {
        var r = UnityWebRequest.Head(Builds + "latest");
        r.timeout = 15;
        if (way == 0) r.redirectLimit = 0;
        return r;
    }
    public static int Told(UnityWebRequest r) => Mathf.Max(Number(r.GetResponseHeader("Location")), Number(r.url));

    IEnumerator Check()
    {
        int n = 0;
        // the way it is sent, or, where that is not told, where it ended up
        for (int k = 0; k < 2 && n == 0; k++)
        {
            using var r = Ask(k);
            yield return r.SendWebRequest();
            n = Told(r);
        }
        if (n <= Mine) yield break;
        string at = Builds + "download/build-" + n + "/schizo-axe.apk";
        using var f = UnityWebRequest.Head(at);
        f.timeout = 15;
        yield return f.SendWebRequest();
        if (f.result != UnityWebRequest.Result.Success || !long.TryParse(f.GetResponseHeader("Content-Length"), out size) || size < 1 << 20) yield break;
        link = at;
        Label = $"UPDATE TO {n}  ({size >> 20} MB)";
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
        string told = null;
        for (; ; )
        {
            string state = tool.GetStatic<string>("state");
            if (state.StartsWith("failed")) { Debug.LogError("AXE update " + state); Speed.Note("install: " + state); Label = Why(state); yield break; }
            if (state != told) Speed.Note("install: " + (told = state));
            Label = state == "asking" ? "TAP UPDATE" : "INSTALLING: WAIT, THE GAME CLOSES BY ITSELF";
            yield return new WaitForSecondsRealtime(.25f);
        }
    }

    // what Android says about it, in plain words
    static string Why(string state)
    {
        string s = state.ToUpperInvariant();
        if (s.Contains("STORAGE") || s.Contains("SPACE") || s.Contains("ENOSPC")) return "PHONE IS FULL: FREE 1 GB, THEN TAP";
        if (s.Contains("ABORTED")) return "NOT INSTALLED, TAP TO TRY AGAIN";
        int at = s.IndexOf("INSTALL_FAILED_", System.StringComparison.Ordinal);
        string code = at >= 0 ? s.Substring(at + 15) : s.Length > 8 ? s.Substring(7) : "";
        int end = code.IndexOfAny(new[] { ':', '\n', '(' });
        code = (end > 0 ? code.Substring(0, end) : code).Replace('_', ' ').Trim();
        return "NOT INSTALLED: " + (code.Length > 26 ? code.Substring(0, 26) : code);
    }

    // an unusual phone: its browser does the rest
    void Browser()
    {
        Application.OpenURL(link);
        Label = "TAP TO TRY AGAIN";
    }
}
