using UnityEngine;

// In the Schizodio store: before the fitting room's mirror he tries clothes on.
public partial class Player
{
    // where one stands before the mirror, and the mirror, in the store's own metres (blender/drip.py)
    public static readonly Vector3 Stands = new Vector3(5.3f, 0, 2.1f), Mirror = new Vector3(5.3f, 1.35f, 3.1f);
    public bool Fitting
    {
        get
        {
            if (!world || Rides || trip != Trip.None || seat != Seat.None || Laden || body.Down) return false;
            var s = world.Store;
            if (!s) return false;
            Vector3 d = s.transform.InverseTransformPoint(body.moves.At) - Stands;
            return Mathf.Abs(d.y) < .8f && new Vector2(d.x, d.z).magnitude < 1.15f;
        }
    }
    public bool TryOn() { if (!Fitting || hud.Menu) return false; hud.Dress(); return true; }
    public string FitHint(out Vector3 at)
    {
        at = Vector3.zero;
        if (hud.Menu || !Fitting) return null;
        at = world.Store.transform.TransformPoint(Mirror);
        return "Try on clothes";
    }
}
