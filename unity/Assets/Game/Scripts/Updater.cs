using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;

// Updates the game from inside the game: looks for a newer build on GitHub, downloads it when asked, and has Android put it
// over this one. Saves, settings and the icon stay; nothing is uninstalled.
public class Updater : MonoBehaviour
{
    const string Latest = "https://api.github.com/repos/AkumaTheDev/axe-native/releases/latest", Mark = "axe.INSTALL";
    [System.Serializable] class Asset { public string name, browser_download_url; public long size; }
    [System.Serializable] class Release { public string tag_name; public Asset[] assets; }

    // what the button says; empty: nothing to do
    public string Label { get; private set; } = "";
    public float Share { get; private set; }
    string link;
    long size;
    bool busy, asked;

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
        Label = "INSTALLING";
        yield return null;
        try { if (!Install(file)) Label = "ALLOW IT IN SETTINGS, THEN TAP AGAIN"; }
        catch (System.Exception e)
        {
            // an unusual phone: its browser does the rest
            Debug.LogException(e);
            Application.OpenURL(link);
            Label = "TAP TO TRY AGAIN";
        }
        yield return new WaitForSecondsRealtime(3);
        busy = false;
    }

    // Android's own installer, straight from the game; false: the player must first allow this app to install
    bool Install(string file)
    {
        if (Application.platform != RuntimePlatform.Android) return true;
        using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
        using var act = player.GetStatic<AndroidJavaObject>("currentActivity");
        using var pm = act.Call<AndroidJavaObject>("getPackageManager");
        string me = Application.identifier;
        if (!pm.Call<bool>("canRequestPackageInstalls"))
        {
            using var uri = new AndroidJavaClass("android.net.Uri").CallStatic<AndroidJavaObject>("parse", "package:" + me);
            using var ask = new AndroidJavaObject("android.content.Intent", "android.settings.MANAGE_UNKNOWN_APP_SOURCES", uri);
            act.Call("startActivity", ask);
            return false;
        }
        int sdk = new AndroidJavaClass("android.os.Build$VERSION").GetStatic<int>("SDK_INT");
        using var tool = pm.Call<AndroidJavaObject>("getPackageInstaller");
        using var how = new AndroidJavaObject("android.content.pm.PackageInstaller$SessionParams", 1);
        how.Call("setAppPackageName", me);
        // an app may update itself without asking again, from Android 12 on
        if (sdk >= 31) how.Call("setRequireUserAction", 2);
        int id = tool.Call<int>("createSession", how);
        using var session = tool.Call<AndroidJavaObject>("openSession", id);
        using (var to = session.Call<AndroidJavaObject>("openWrite", "axe", 0L, new FileInfo(file).Length))
        using (var from = new FileStream(file, FileMode.Open, FileAccess.Read))
        {
            var part = new byte[1 << 20];
            for (int n; (n = from.Read(part, 0, part.Length)) > 0;)
            {
                var bit = new sbyte[n];
                System.Buffer.BlockCopy(part, 0, bit, 0, n);
                to.Call("write", bit);
            }
            session.Call("fsync", to);
            to.Call("close");
        }
        using var type = act.Call<AndroidJavaObject>("getClass");
        using var back = new AndroidJavaObject("android.content.Intent", act, type);
        back.Call<AndroidJavaObject>("setAction", Mark).Dispose();
        using var pend = new AndroidJavaClass("android.app.PendingIntent").CallStatic<AndroidJavaObject>("getActivity", act, id, back, 0x08000000 | (sdk >= 31 ? 0x02000000 : 0));
        using var sender = pend.Call<AndroidJavaObject>("getIntentSender");
        asked = true;
        session.Call("commit", sender);
        return true;
    }

    // Android answers by sending the game a note: either "ask the player", with the question to show, or how it went
    void OnApplicationFocus(bool on) { if (on) Answer(); }
    void Update() { if (asked && Time.frameCount % 20 == 0) Answer(); }
    void Answer()
    {
        if (!asked || Application.platform != RuntimePlatform.Android) return;
        try
        {
            using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            using var act = player.GetStatic<AndroidJavaObject>("currentActivity");
            using var note = act.Call<AndroidJavaObject>("getIntent");
            if (note == null || note.Call<string>("getAction") != Mark) return;
            int status = note.Call<int>("getIntExtra", "android.content.pm.extra.STATUS", -99);
            if (status == -99) return;
            note.Call<AndroidJavaObject>("setAction", "axe.DONE").Dispose();
            if (status == -1)
            {
                using var show = note.Call<AndroidJavaObject>("getParcelableExtra", "android.intent.extra.INTENT");
                act.Call("startActivity", show);
                return;
            }
            asked = false;
            if (status != 0) Label = "NOT INSTALLED, TAP TO TRY AGAIN";
        }
        catch (System.Exception e) { asked = false; Debug.LogException(e); }
    }
}
