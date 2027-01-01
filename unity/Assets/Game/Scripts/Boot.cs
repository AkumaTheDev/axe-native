using UnityEngine;

// The boxes in the boot of the car: nine lie in it, three rows of three under the shelf. Close behind it he slides the box in, from further
// off he throws it in, and with empty hands he takes the last one out again. What lies in it rides along.
public partial class Delivery
{
    // in the car's own metres: the boot's floor, where the rows lie (the one behind the seats first), and its lip
    public const int Berths = 9;
    const float Close = 1.25f, Throws = 3.4f;
    static readonly float[] rows = { -1.45f, -1.72f, -1.99f };
    public static Vector3 Berth(int k) => new Vector3(new[] { 0f, -.29f, .29f }[k % 3], .24f + Half / Car.Big + .004f, rows[k / 3]);
    static int Berths_(Car c) => c.sheet.berths != null && c.sheet.berths.Length > 0 ? c.sheet.berths.Length : Berths;
    static Vector3 Berth(Car c, int k) => c.sheet.berths != null && c.sheet.berths.Length > 0 ? c.sheet.berths[k] + Vector3.up * (Half / Car.Big + .004f) : Berth(k);

    Car Behind(out float off, out Vector3 own)
    {
        off = 99; own = Vector3.zero;
        var car = player.car;
        if (!car || !car.gameObject.activeInHierarchy || car.Driven || Mathf.Abs(car.Speed) > .3f || car.frame.up.y < .8f) return null;
        own = car.frame.InverseTransformPoint(M.At);
        off = (car.sheet.lip - own.z) * Car.Big;
        if (off < .1f || off > Throws || Mathf.Abs(own.x) * Car.Big > .75f + off * .25f) return null;
        // he looks at it
        return Vector3.Dot(Quaternion.Euler(0, M.Yaw, 0) * Vector3.forward, car.frame.forward) > .7f ? car : null;
    }
    int Empty(Car car)
    {
        for (int k = 0; k < Berths_(car); k++) if (!all.Exists(c => c.home == car && c.berth == k)) return k;
        return -1;
    }
    Crate Last(Car car)
    {
        Crate best = null;
        foreach (var c in all) if (c.home == car && !c.comes && c.flies >= 1 && (best == null || c.berth > best.berth)) best = c;
        return best;
    }
    // what the button does at the boot, and doing it
    public string Boots(bool now)
    {
        var car = Behind(out float off, out var own);
        if (!car) return null;
        var lid = car.Of(Car.Part.Boot);
        if (Held != null)
        {
            if (M.Carrying != Moves.Carry.Hold || setting > 0) return null;
            // his hands are full: it opens by itself
            if (lid.want < .5f) { if (off > Close + .6f) return null; if (now) car.Back(1); return car.sheet.twin ? "Open the doors" : "Open the boot"; }
            int k = Empty(car);
            if (k < 0) return null;
            if (now && lid.open > .7f)
            {
                var c = Held;
                M.Release();
                Held = null;
                player.body.load = null;
                lift = lifting = setting = 0;
                aside = c.away = Vector3.zero;
                c.home = car; c.berth = k; c.flies = 0; c.comes = false;
                c.long_ = off < Close ? .78f : .5f + off * .12f;
                c.arc = off < Close ? 0 : .16f + off * .1f;
                c.from = car.frame.InverseTransformPoint(c.t.position);
                c.turned = Quaternion.Inverse(car.frame.rotation) * c.t.rotation;
                c.body.isKinematic = true;
                c.body.detectCollisions = false;
                c.body.interpolation = RigidbodyInterpolation.None;
            }
            return car.sheet.twin ? off < Close ? "Put in the van" : "Throw in the van" : off < Close ? "Put in the boot" : "Throw in the boot";
        }
        // beside its middle he is at the lid
        if (lid.open < .7f || lid.want < .5f || off > Close || Mathf.Abs(own.x) > .42f || player.Laden) return null;
        var last = Last(car);
        if (last == null || all.Exists(c => c.home && c.comes)) return null;
        if (now) { last.comes = true; last.flies = 0; last.long_ = .5f; last.from = Berth(car, last.berth); last.t.SetParent(player.world.transform, true); }
        return "Take a box out";
    }

    // each frame: what is on its way in or out, and what lies there
    void Rides_(float dt)
    {
        for (int i = all.Count - 1; i >= 0; i--)
        {
            var c = all[i];
            if (ReferenceEquals(c.home, null)) continue;
            if (!c.home) { c.home = null; if (!c.t) all.RemoveAt(i); continue; }
            if (c.flies >= 1) continue;
            c.flies = Mathf.Min(1, c.flies + dt / c.long_);
            var f = c.home.frame;
            float Lip = c.home.sheet.lip;
            Vector3 berth = Berth(c.home, c.berth), door = new Vector3(berth.x * .8f, c.home.sheet.twin ? Mathf.Max(berth.y, .5f) : berth.y + .035f, Lip - .03f);
            if (!c.home.sheet.twin) door.x = berth.x;
            Quaternion flat = Quaternion.Inverse(c.lie);
            if (c.comes)
            {
                // drawn out to the lip, where his hands take it
                Vector3 edge = new Vector3(Mathf.Lerp(berth.x, 0, .6f), berth.y + .01f, Lip + .10f);
                c.t.SetPositionAndRotation(f.TransformPoint(Vector3.Lerp(berth, edge, Ik.Smooth(c.flies))), f.rotation * flat);
                if (c.flies < 1) continue;
                c.home = null; c.comes = false; c.moved = true;
                Free(c, Vector3.zero, Vector3.zero);
                c.clear = true;
                Physics.IgnoreCollision(c.box, Mover, false);
                Physics.SyncTransforms();
                if (Held == null) Grabs(c);
                continue;
            }
            // through the opening, then along the floor to its place
            const float In = .62f;
            Vector3 p;
            // (close to it straight up first, over the bumper, and then in)
            if (c.flies < In && c.arc == 0) { float s = c.flies / In, on = Ik.Smooth(Mathf.Clamp01((s - .42f) / .58f)); p = Vector3.Lerp(c.from, door, on); p.y = Mathf.Lerp(c.from.y, door.y + .01f, Ik.Smooth(Mathf.Min(1, s / .45f))); }
            else if (c.flies < In) { float s = c.flies / In; p = Vector3.Lerp(c.from, door, s) + Vector3.up * (c.arc / Car.Big * 4 * s * (1 - s)); }
            else { float s = (c.flies - In) / (1 - In); s = 1 - (1 - s) * (1 - s); p = Vector3.Lerp(door, berth, s); }
            c.t.SetPositionAndRotation(f.TransformPoint(p), f.rotation * Quaternion.Slerp(c.turned, flat, Mathf.Clamp01(c.flies / In)));
            if (c.flies < 1) continue;
            c.t.SetParent(f, true);
            c.moved = true;
            c.home.Sound(Car.Heard.Bump, c.t.position);
        }
    }
}
