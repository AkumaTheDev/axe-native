using System.Collections.Generic;
using UnityEngine;

// A speed camera that works, as a real Gatso does: it looks after those who have passed it, and who is too fast where the white marks begin
// is flashed twice from behind, half a second apart. Anybody's car: this phone's and the others'.
public class Gatso : MonoBehaviour
{
    // what one may drive here, and from where it flashes: a tenth and two more, as the police have theirs set (miles an hour)
    public int limit = 30;
    public float From => limit * 1.1f + 2;
    public const float Mark = 7, Apart = .5f, Lasts = .07f;
    public Vector3 way;
    public float wide;
    public Material snap;
    public int Flashes { get; private set; }
    public float Caught { get; private set; }
    readonly Dictionary<Car, float> seen = new Dictionary<Car, float>();
    float since = 99;
    static Transform star;
    static Light lamp;
    static Gatso lit;
    static Mesh quad;

    // roads and cars are a third larger than life, so a mile is as well
    public static float Mph(Vector3 going, Vector3 way) => Vector3.Dot(going, way) / Car.Big * 2.23694f;

    void Update()
    {
        if (Player.Main) foreach (var c in Player.Main.cars) Look(c);
        if (Online.Main) foreach (var o in Online.Main.others.Values) foreach (var c in o.cars) Look(c);
        Show(Time.deltaTime);
    }
    void OnDisable() { if (lit == this) Dark(); }

    public void Look(Car c)
    {
        if (!c || !c.gameObject.activeInHierarchy) return;
        Vector3 d = c.At - transform.position;
        if (d.sqrMagnitude > 60 * 60) { if (seen.Count > 0) seen.Remove(c); return; }
        float along = Vector3.Dot(d, way), right = Vector3.Dot(d, Vector3.Cross(Vector3.up, way));
        bool had = seen.TryGetValue(c, out float was);
        seen[c] = along;
        // (one that was put there did not drive past)
        if (!had || was >= Mark || along < Mark || along - was > 8 || right < 0 || right > wide || Mathf.Abs(d.y) > 5) return;
        float mph = Mph(c.Going, way);
        if (mph < From || since < 1) return;
        Caught = mph;
        since = 0;
        Flash();
    }
    public void Show(float dt)
    {
        if (since > 2) return;
        float was = since;
        since += dt;
        if (was < Apart && since >= Apart) Flash();
        else if (lit == this && (since > Lasts && since < Apart || since > Apart + Lasts)) Dark();
    }

    void Flash()
    {
        Flashes++;
        if (!star)
        {
            if (!quad)
            {
                quad = new Mesh { name = "snap" };
                quad.vertices = new[] { new Vector3(-1, -1), new Vector3(1, -1), new Vector3(-1, 1), new Vector3(1, 1) };
                quad.uv = new[] { Vector2.zero, Vector2.right, Vector2.up, Vector2.one };
                quad.triangles = new[] { 0, 1, 2, 2, 1, 3 };
            }
            star = new GameObject("Snap", typeof(MeshFilter), typeof(MeshRenderer)).transform;
            star.GetComponent<MeshFilter>().sharedMesh = quad;
            var r = star.GetComponent<MeshRenderer>();
            r.sharedMaterial = snap;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lamp = new GameObject("Snap light", typeof(Light)).GetComponent<Light>();
            lamp.transform.SetParent(star, false);
            lamp.type = LightType.Point;
            lamp.color = new Color(.90f, .95f, 1);
            lamp.range = 34; lamp.intensity = 4;
            lamp.shadows = LightShadows.None;
        }
        // before the window of its yellow house
        Vector3 at = transform.TransformPoint(new Vector3(0, 2.98f, .44f));
        star.position = at;
        var eye = Camera.main;
        star.rotation = eye ? Quaternion.LookRotation(at - eye.transform.position) : transform.rotation;
        star.localScale = Vector3.one * 1.5f;
        star.gameObject.SetActive(true);
        lit = this;
    }
    static void Dark() { lit = null; if (star) star.gameObject.SetActive(false); }
}
