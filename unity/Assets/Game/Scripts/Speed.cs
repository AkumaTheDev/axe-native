using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

// How smoothly it runs, written down on the phone: only where somebody has made the folder Download/axe-speed, and it never leaves the phone.
public class Speed : MonoBehaviour
{
    const string Folder = "/sdcard/Download/axe-speed";
    const float Every = 5;
    // the longest that each kind of work took since the last line (ms)
    static readonly Dictionary<string, float> longest = new Dictionary<string, float>();
    public static bool On { get; private set; }
    public static void Took(string what, double ms) { if (On && (!longest.TryGetValue(what, out float m) || ms > m)) longest[what] = (float)ms; }

    public Player player;
    public Lens lens;
    readonly List<float> frames = new List<float>(1024);
    string path;
    float since;
    int swept;

    void Start()
    {
        try { On = !Application.isEditor && Directory.Exists(Folder); } catch (Exception) { On = false; }
        enabled = On;
        if (!On) return;
        main = this;
        path = Folder + "/" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".txt";
        Write($"build {Application.version}, {SystemInfo.graphicsDeviceName}, {SystemInfo.graphicsDeviceType}, {Screen.width}x{Screen.height} at {Screen.currentResolution.refreshRateRatio.value:0} Hz, {SystemInfo.systemMemorySize} MB\n");
        swept = GC.CollectionCount(0);
        Shares.Begin();
        var t = gameObject.AddComponent<Weigh>();
        t.player = player; t.lens = lens; t.write = s => System.Threading.Tasks.Task.Run(() => Write(s));
    }

    void Update()
    {
        frames.Add(Time.unscaledDeltaTime * 1000);
        if ((since += Time.unscaledDeltaTime) < Every) return;
        since = 0;
        frames.Sort();
        float all = 0;
        int late = 0;
        foreach (float f in frames) { all += f; if (f > 20) late++; }
        var s = new StringBuilder();
        Vector3 at = player.transform.position;
        Phone(s);
        s.Append($"{Time.unscaledTime:0} s: {frames.Count / all * 1000:0.0} a second, late {late} of {frames.Count}, 99th {frames[(int)(frames.Count * .99f)]:0.0}, worst {frames[frames.Count - 1]:0.0} ms | chip {lens.Chip:0.0}, game {lens.Self:0.0}, thread {lens.Thread:0.0}, waits {lens.Waits:0.0} ms, picture {lens.Fine:0.00} | at {at.x:0} {at.y:0} {at.z:0}, hands {player.Weapon}, seat {player.seat} | swept {GC.CollectionCount(0) - swept}, {GC.GetTotalMemory(false) >> 20} MB |");
        swept = GC.CollectionCount(0);
        foreach (var p in longest) s.Append($" {p.Key} {p.Value:0.0}");
        Shares.Tell(s, frames.Count);
        if (World.Main) s.Append($" | plants {World.Main.greens.Drawn}, {World.Main.greens.Tris / 1000}k");
        s.Append('\n');
        longest.Clear();
        frames.Clear();
        string line = s.ToString();
        System.Threading.Tasks.Task.Run(() => Write(line));
    }

    // what the phone itself holds it back with: its screen's own pace, its battery saver, how hot it says it is (0 cool, 1 light, 2 moderate, 3 severe)
    string held;
    void Phone(StringBuilder s)
    {
        try
        {
            using var c = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            using var a = c.GetStatic<AndroidJavaObject>("currentActivity");
            using var w = a.Call<AndroidJavaObject>("getWindowManager");
            using var d = w.Call<AndroidJavaObject>("getDefaultDisplay");
            using var p = a.Call<AndroidJavaObject>("getSystemService", "power");
            string now = $"screen {d.Call<float>("getRefreshRate"):0} Hz, saver {(p.Call<bool>("isPowerSaveMode") ? "on" : "off")}, heat {p.Call<int>("getCurrentThermalStatus")}";
            if (now != held) s.Append($"{Time.unscaledTime:0} s: the phone: {held = now}\n");
        }
        catch (Exception) { }
    }

    static Speed main;
    public static void Note(string what) { if (main) { var m = main; string s = $"{Time.unscaledTime:0} s: {what}\n"; System.Threading.Tasks.Task.Run(() => m.Write(s)); } }
    void Write(string line) { try { File.AppendAllText(path, line); } catch (Exception) { } }
}
