using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// What each part of the picture costs the phone's graphics chip: once for every build it leaves out one thing after the other for a moment
// and writes down how long the chip took without it. Only where Speed.cs writes at all; nothing leaves the phone.
public class Trial : MonoBehaviour
{
    public Player player;
    public Lens lens;
    public Action<string> write;
    const float Settle = .8f, Reads = 1.7f;
    string says;
    readonly FrameTiming[] took = new FrameTiming[1];
    readonly List<float> chip = new List<float>(), game = new List<float>();

    IEnumerator Start()
    {
        yield return new WaitForSecondsRealtime(14);
        // on his own feet and not in the middle of something
        while (player.Aboard || player.Rides || player.body.Down || player.body.flight.across.magnitude > .2f) yield return new WaitForSecondsRealtime(1);
        var cam = lens.eye;
        var film = cam.GetComponent<Film>();
        var sun = film.sun.GetComponent<Light>();
        var soft = sun.shadows;
        Renderer[] Of(IEnumerable<Component> from) => from.Where(c => c).SelectMany(c => c.GetComponentsInChildren<Renderer>()).Where(r => r.enabled).ToArray();
        Renderer[] sites = Of(FindObjectsByType<Site>(FindObjectsSortMode.None)), people = Of(FindObjectsByType<Person>(FindObjectsSortMode.None)), him = Of(new Component[] { player.body }),
            rides = Of(new Component[] { player.car, player.tiger }), trees = Of(FindObjectsByType<ChopTree>(FindObjectsSortMode.None)),
            floor = FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Where(r => r.name == "Ground").ToArray();
        void Show(Renderer[] l, bool on) { foreach (var r in l) if (r) r.enabled = on; }
        int mask = cam.cullingMask, lights = QualitySettings.pixelLightCount;
        float far = QualitySettings.shadowDistance;
        var all = new (string, Action<bool>)[]
        {
            ("as it is", _ => { }),
            ("edges not smoothed", x => Lens.Samples = x ? 1 : Lens.Best),
            ("edges four times", x => Lens.Samples = x ? 4 : Lens.Best),
            ("no shadows", x => sun.shadows = x ? LightShadows.None : soft),
            ("one cascade", x => QualitySettings.shadowCascades = x ? 1 : 2),
            ("as it is", _ => { }),
            ("no grass", x => Greens.Hides = x ? n => n.StartsWith("grass") || n.StartsWith("clump") || n.StartsWith("dry") : null),
            ("no ferns", x => Greens.Hides = x ? n => n.StartsWith("fern") : null),
            ("no cannabis", x => Greens.Hides = x ? n => n.StartsWith("weed") : null),
            ("no mushrooms", x => Greens.Hides = x ? n => n.StartsWith("shroom") : null),
            ("no young firs", x => Greens.Hides = x ? n => n.StartsWith("fir") : null),
            ("no rocks", x => Greens.Hides = x ? n => n.StartsWith("rock") || n.StartsWith("dead") : null),
            ("as it is", _ => { }),
            ("no shade of the trees", x => { foreach (var r in trees) if (r) r.shadowCastingMode = x ? UnityEngine.Rendering.ShadowCastingMode.Off : UnityEngine.Rendering.ShadowCastingMode.On; }),
            ("no trees", x => { Show(trees, !x); Greens.Hides = x ? n => n.StartsWith("tree") || n.StartsWith("picture") : null; }),
            ("no ground", x => Show(floor, !x)),
            ("no buildings", x => Show(sites, !x)),
            ("no car, no tiger", x => Show(rides, !x)),
            ("no film", x => film.enabled = !x),
            ("no buttons", x => player.hud.enabled = !x),
            ("as it is", _ => { }),
            ("a third of the points", x => Lens.Hold = x ? .58f : 1),
            ("nothing drawn", x => cam.cullingMask = x ? 0 : mask),
        };
        // (at every point of the screen: with little to do the chip runs slower, and everything seemed to cost the same)
        Lens.Hold = 1;
        try
        {
            for (int k = 0; k < all.Length; k++)
            {
                says = $"MEASURING, PLEASE STAND STILL   {k + 1} / {all.Length}";
                var (name, set) = all[k];
                set(true);
                yield return new WaitForSecondsRealtime(Settle);
                chip.Clear(); game.Clear();
                float until = Time.realtimeSinceStartup + Reads;
                while (Time.realtimeSinceStartup < until)
                {
                    FrameTimingManager.CaptureFrameTimings();
                    if (FrameTimingManager.GetLatestTimings(1, took) > 0) { chip.Add((float)took[0].gpuFrameTime); game.Add((float)took[0].cpuMainThreadFrameTime); }
                    yield return null;
                }
                set(false);
                chip.Sort(); game.Sort();
                if (chip.Count > 0) write($"trial {name}: chip {chip[chip.Count / 2]:0.0} ms, game {game[game.Count / 2]:0.0} ms, {chip.Count / Reads:0} a second, at {player.transform.position.x:0} {player.transform.position.z:0}\n");
            }
            PlayerPrefs.SetString("trial", Application.version);
            PlayerPrefs.Save();
        }
        finally { Lens.Hold = 0; Lens.Samples = Lens.Best; Greens.Hides = null; }
        says = "DONE, THANK YOU";
        yield return new WaitForSecondsRealtime(2);
        Destroy(this);
    }

    GUIStyle style;
    void OnGUI()
    {
        if (says == null) return;
        style ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = Screen.height / 28 };
        GUI.Label(new Rect(0, Screen.height * .02f, Screen.width, Screen.height * .08f), says, style);
    }
}
