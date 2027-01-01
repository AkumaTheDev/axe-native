using UnityEngine;

// How large the picture of the world is worked out on the phone. The buttons and the writing always have every point of the screen; the
// world under them gives up a few when the graphics chip cannot make its sixty pictures a second, and takes them back as soon as it can.
[DefaultExecutionOrder(30)]
public class Lens : MonoBehaviour
{
    // of the screen's height, the finest first
    public static readonly float[] Steps = { 1, .9f, .82f, .74f, .66f, .6f };
    const int First = 2;
    // of the 16.7 ms a picture has, what the chip may take before it is too much, and what it must be under to be given more
    public const float Much = 14.6f, Room = 12.2f;
    public Shader shader;
    public Camera eye;
    public int At { get; private set; } = First;
    public float Fine => Hold > 0 ? Hold : Steps[At];
    // a fineness it is held at, and how often each point at an edge is looked at
    public static float Hold;
    // (twice: four times took 25 ms more on a Mali-G615, measured on 31 December, and is hardly told from it)
    public const int Best = 2;
    public static int Samples = Best;
    // what the chip took for a picture of late, and what the game itself took (ms)
    public float Chip { get; private set; }
    public float Self { get; private set; }
    // the thread that hands the chip its work, and how long the game waited for the screen; and the last picture by itself (Weigh.cs)
    public float Thread { get; private set; }
    public float Waits { get; private set; }
    public (float chip, float thread) Last { get; private set; }
    RenderTexture whole;
    Material sharp;
    readonly FrameTiming[] took = new FrameTiming[1];
    float sum, own, hands, waited, since, refused;
    int count, refusedAt = -1;

    void Start()
    {
        eye = GetComponent<Camera>();
        sharp = new Material(shader);
        // the second eye sees nothing itself: it lays the picture on the screen, before the buttons are drawn
        var o = new GameObject("Screen", typeof(Camera), typeof(Shows));
        var c = o.GetComponent<Camera>();
        c.cullingMask = 0;
        c.clearFlags = CameraClearFlags.Nothing;
        c.depth = eye.depth + 10;
        c.allowHDR = c.allowMSAA = false;
        c.useOcclusionCulling = false;
        o.GetComponent<Shows>().from = this;
        Size();
    }

    void OnDestroy() { if (whole) whole.Release(); Greens.Lines = 1; }

    void Size()
    {
        int h = Mathf.RoundToInt(Screen.height * Fine / 8) * 8, w = Mathf.RoundToInt((float)Screen.width / Screen.height * h / 8) * 8;
        if (whole && whole.width == w && whole.height == h && whole.antiAliasing == Samples) return;
        var was = whole;
        eye.targetTexture = whole = Sheet(w, h);
        Greens.Lines = Mathf.Clamp(h / 1200f, .5f, 1);
        if (was) { was.Release(); Destroy(was); }
    }
    public static RenderTexture Sheet(int w, int h) => new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = Samples, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, name = "world" };

    void Update()
    {
        Size();
        FrameTimingManager.CaptureFrameTimings();
        if (FrameTimingManager.GetLatestTimings(1, took) == 0) return;
        sum += (float)took[0].gpuFrameTime;
        own += (float)took[0].cpuMainThreadFrameTime;
        hands += (float)took[0].cpuRenderThreadFrameTime;
        waited += (float)took[0].cpuMainThreadPresentWaitTime;
        Last = ((float)took[0].gpuFrameTime, (float)took[0].cpuRenderThreadFrameTime);
        count++;
        if ((since += Time.unscaledDeltaTime) < 1 || count < 12) return;
        Chip = sum / count; Self = own / count; Thread = hands / count; Waits = waited / count;
        sum = own = hands = waited = since = 0; count = 0;
        int to = Next(At, Chip, refusedAt, Time.unscaledTime - refused < 45);
        if (to > At) { refusedAt = At; refused = Time.unscaledTime; }
        At = to;
    }

    // one step coarser, one finer, or as it is. What was too much a moment ago is not tried again at once
    public static int Next(int at, float chip, int not, bool lately)
    {
        // (some phones do not say how long the chip took)
        if (chip <= 0) return at;
        if (chip > Much) return Mathf.Min(at + 1, Steps.Length - 1);
        if (at == 0 || lately && at - 1 <= not) return at;
        float more = Steps[at - 1] / Steps[at];
        return chip * more * more < Room ? at - 1 : at;
    }

    public void Lay() => Lay(sharp, whole);
    // over whatever is being drawn on
    public static void Lay(Material mat, Texture from)
    {
        mat.mainTexture = from;
        GL.PushMatrix();
        GL.LoadOrtho();
        mat.SetPass(0);
        GL.Begin(GL.QUADS);
        GL.TexCoord2(0, 0); GL.Vertex3(0, 0, 0);
        GL.TexCoord2(0, 1); GL.Vertex3(0, 1, 0);
        GL.TexCoord2(1, 1); GL.Vertex3(1, 1, 0);
        GL.TexCoord2(1, 0); GL.Vertex3(1, 0, 0);
        GL.End();
        GL.PopMatrix();
    }
}
