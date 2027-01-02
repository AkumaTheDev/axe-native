using System.Collections.Generic;
using UnityEngine;

// 00's touch controls: a stick that appears under the left thumb, look with the right; the buttons are Axe's (Keys.cs), with AIM and the bomb
// over them. Every held button still looks when it is dragged. Places, sizes and rules are engine/input/touch.ts, ui/layout/hud.view.ts and ui/hud/*.view.ts.
[DefaultExecutionOrder(-50)]
public partial class Hud : MonoBehaviour
{
    public Player player;
    public Updater updater;
    public Account account;
    public Coins coins;
    public Eggs eggs;
    public Holder holder;
    public Wardrobe wardrobe;
    // before the mirror in the store: the wardrobe opens by itself
    bool dresses;
    public void Dress() => dresses = true;
    public Shader marks;
    public Font medium, strong, mono;
    // what he can hold, in Player's order and then the tiger's paw, four to a row (blender/icons.py)
    public Texture2D weapons;
    // Axe's burger, on the round button that opens the menu, and whether it is open
    public Texture2D burger;
    public bool Menu { get; set; }
    public Vector2 Stick { get; private set; }
    // how far the look moved, in screen points
    public Vector2 Look { get; private set; }
    public bool Aim => player.GunOut && (aimLatched || Held("aim"));
    // any button of the game; those of the menus do not count
    public bool Any { get { foreach (string v in down) if (v != "update" && v != "menu" && v != "account" && v != "wallets" && v != "leave" && !v.StartsWith("closet")) return true; return false; } }

    const float Split = .45f, TapTime = .4f, TapSlop = 16, Radius = 55;
    class Finger { public string verb; public Vector2 start, last; public float at; }
    readonly Dictionary<int, Finger> fingers = new Dictionary<int, Finger>();
    readonly HashSet<string> down = new HashSet<string>(), pressed = new HashSet<string>();
    int stickId = -1, lookId = -1;
    bool aimLatched;
    Vector2 origin;
    float hitShown, heldFor;

    // hud.view.ts, in its own units
    const float Margin = 22, Bezel = 24, Gap = 16, StickSize = 120, HudMargin = 60, AmmoScale = .8f, AmmoW = 260, AmmoH = 96, ReadW = 300, ReadH = 84;
    // 00's pad, by which it sizes its margins
    const float ClusterW = 232, ClusterH = 108, Fire = 60;

    // the screen in 00's points: a browser's points are 160 to the inch, the same as Android's
    struct Frame
    {
        // pad: Axe's --ui-scale; corner: where its buttons are measured from
        public float w, h, css, left, right, top, bottom, k, hud, ui, pad;
        public Vector2 corner;
        public Frame(float pw, float ph, float dpi, Rect safe)
        {
            css = dpi > 60 ? dpi / 160 : ph / 400;
            css = Mathf.Clamp(css, ph / 900, ph / 320);
            w = pw / css; h = ph / css;
            left = safe.xMin / css; right = (pw - safe.xMax) / css; bottom = safe.yMin / css; top = (ph - safe.yMax) / css;
            ui = Mathf.Clamp(h / 820, 1, 2.4f);
            float s = Mathf.Clamp(h / 820, 1 / Mathf.Min(css, 2), 2.4f);
            hud = s >= 1 ? 1 + (s - 1) * .3f : 1 + (s - 1) * .7f;
            float want = Mathf.Max(ui, h / 520), room = h - (HudMargin + 56 + Gap) * hud - AmmoH * hud * AmmoScale;
            k = Mathf.Max(.1f, Mathf.Min(want, room / (ClusterH + Gap + Fire + Margin + Bezel + Gap), w * .48f / ClusterW));
            pad = Mathf.Clamp(Mathf.Min(w, h) / 400, .82f, 1.6f);
            corner = new Vector2(w - Mathf.Max(12, right), h - bottom);
        }
    }
    static Frame Now => new Frame(Screen.width, Screen.height, Screen.dpi, Screen.safeArea);

    public bool Held(string v) => down.Contains(v);
    public bool Pressed(string v) => pressed.Contains(v);

    // the update button, top middle, only while there is something newer
    const float OfferW = 250, OfferH = 36;
    static Rect Offer(Frame f) => new Rect(f.w / 2 - OfferW / 2, f.top + 14, OfferW, OfferH);

    // Axe's burger button, top left: 56 of a browser's points across
    const float BurgerR = 28;
    static Vector2 Burger(Frame f) => new Vector2(f.left + 24 + BurgerR, f.top + 14 + BurgerR);

    // in its menu the account's button first
    const float DoorW = 210;
    static Rect Door(Frame f) => new Rect(f.left + 24, f.top + 14 + BurgerR * 2 + 8, DoorW, OfferH);

    // his wallets, under it
    const float PurseH = 172, LeaveH = 34, NftH = 26;
    Rect Purses(Frame f) { var d = Door(f); return new Rect(d.x, d.yMax + 6, OfferW, PurseH + (holder.Known ? NftH + LeaveH : 0)); }
    Rect Leave(Frame f) { var p = Purses(f); return new Rect(p.x, p.yMax - LeaveH, p.width, LeaveH); }
    // over it: show the NFTs in another wallet
    Rect Prove(Frame f) { var l = Leave(f); return new Rect(l.x, l.y - LeaveH, l.width, holder.Known ? LeaveH : 0); }

    // what he wears: a button under the account's, and under that a row for each kind of thing, with an arrow at both ends
    const float RowH = 28;
    static readonly string[] kinds = { "Skin", "Hair", "Hat", "Eyes", "Brows", "Mouth", "Glasses", "Candle", "Top", "Legs" };
    static Rect Closet(Frame f) { var d = Door(f); return new Rect(d.x, d.yMax + 6, DoorW, OfferH); }
    static Rect Rail(Frame f) { var d = Closet(f); return new Rect(d.x, d.yMax + 6, OfferW, RowH * kinds.Length); }

    // the nearest mark whose reach covers the finger
    string Under(Vector2 p) { Frame f = Now; return Under(f, new Vector2(p.x, Screen.height - p.y) / f.css); }
    // for the checks: what lies in the middle of each button of a screen
    public static readonly string[] Verbs = { "cross", "triangle", "square", "circle", "aim", "bomb", "weapon" };
    public string Middle(int i, int w, int h, float dpi)
    {
        var f = new Frame(w, h, dpi, new Rect(0, 0, w, h));
        Vector2 at = i < cells.Length ? f.corner + cells[i].at * f.pad : Arms(f);
        return at.x > 0 && at.y > 0 && at.x < f.w && at.y < f.h ? Under(f, at) : "off the screen";
    }
    // and what in the middle of the menu's: its own button, the wallets, the wardrobe
    public string InMenu(int i, int w, int h, float dpi)
    {
        var f = new Frame(w, h, dpi, new Rect(0, 0, w, h));
        return Under(f, i == 0 ? Burger(f) : i == 1 ? Door(f).center : Closet(f).center) ?? "nothing";
    }
    string Under(Frame f, Vector2 p)
    {
        if (updater.Label != "" && Offer(f).Contains(p)) return "update";
        if (Vector2.Distance(p, Burger(f)) < BurgerR + 6) return "menu";
        if (Menu && account.Label != "" && Door(f).Contains(p)) return "account";
        if (Menu && account.Open && Purses(f).Contains(p)) return Leave(f).Contains(p) ? "leave" : Prove(f).Contains(p) ? "prove" : "wallets";
        if (Menu && !account.Open && Closet(f).Contains(p)) return "closet";
        if (Menu && wardrobe.Open && Rail(f).Contains(p))
        {
            var r = Rail(f);
            return "closet" + (p.x < r.center.x ? "-" : "+") + Mathf.Clamp((int)((p.y - r.y) / RowH), 0, kinds.Length - 1);
        }
        if (Vector2.Distance(p, Arms(f)) < (KeyR + 6) * f.pad) return "weapon";
        Vector2 q = (p - f.corner) / f.pad;
        string best = null;
        float near = float.MaxValue;
        foreach (var c in cells)
        {
            float d = Vector2.Distance(q, c.at);
            if (d < c.r + 10 && d < near) { near = d; best = c.verb; }
        }
        return best;
    }

    // nothing here is laid out by Unity, so it need not go through it all twice
    void Awake() { useGUILayout = false; }

    void Update()
    {
        pressed.Clear();
        Look = Vector2.zero;
        float point = Now.css;
        for (int i = 0; i < Input.touchCount; i++)
        {
            Touch t = Input.GetTouch(i);
            if (t.phase == TouchPhase.Began)
            {
                string verb = Under(t.position);
                if (verb == null && tapAt is Vector2 box && Vector2.Distance(t.position, box) < 44 * point) verb = "triangle";
                if (verb != null && !down.Contains(verb)) { down.Add(verb); pressed.Add(verb); }
                else if (t.position.x < Screen.width * Split && stickId < 0) { verb = "walk"; stickId = t.fingerId; origin = t.position; }
                else if (lookId < 0) { verb = "look"; lookId = t.fingerId; }
                else continue;
                fingers[t.fingerId] = new Finger { verb = verb, start = t.position, last = t.position, at = Time.unscaledTime };
            }
            if (!fingers.TryGetValue(t.fingerId, out var f)) continue;
            if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled) { Release(t.fingerId, f, t.position); continue; }
            if (f.verb == "walk") Stick = Vector2.ClampMagnitude((t.position - origin) / (Radius * point), 1);
            else Look += (t.position - f.last) / point;
            f.last = t.position;
        }
        if (Pressed("update")) updater.Tap();
        if (Pressed("menu") && (Menu = !Menu) == false) { wardrobe.Close(); account.Shut(); }
        if (Pressed("account")) { wardrobe.Close(); account.Tap(); }
        if (dresses) { dresses = false; Menu = true; account.Shut(); if (!wardrobe.Open) wardrobe.Tap(); player.cam.Front(); }
        if (Pressed("closet")) { wardrobe.Tap(); if (wardrobe.Open) player.cam.Front(); }
        // held, an arrow runs on through the row
        if (Input.touchCount == 0) heldFor = 0;
        else foreach (string v in down) if (v.Length == 8 && v.StartsWith("closet")) { heldFor += Time.unscaledDeltaTime; if (heldFor > .6f) { heldFor -= .12f; wardrobe.Turn((Wardrobe.Slot)(v[7] - '0'), v[6] == '-' ? -1 : 1); } }
        foreach (string v in pressed) if (v.Length == 8 && v.StartsWith("closet")) wardrobe.Turn((Wardrobe.Slot)(v[7] - '0'), v[6] == '-' ? -1 : 1);
        if (Pressed("leave")) account.Leave();
        if (Pressed("prove")) holder.Tap();
        if (Input.touchCount == 0 && fingers.Count > 0) { fingers.Clear(); down.Clear(); stickId = lookId = -1; Stick = Vector2.zero; }
        if (!player.GunOut || player.Down) aimLatched = false;
        hitShown = player.marker.Landed ? .28f : Mathf.Max(0, hitShown - Time.unscaledDeltaTime);
    }

    void Release(int id, Finger f, Vector2 at)
    {
        fingers.Remove(id);
        if (f.verb == "walk") { stickId = -1; Stick = Vector2.zero; return; }
        if (f.verb == "look") { lookId = -1; return; }
        // a tap on AIM keeps it aimed until the next tap
        if (f.verb == "aim" && Vector2.Distance(at, f.start) <= TapSlop * Now.css) aimLatched = Time.unscaledTime - f.at <= TapTime && !aimLatched;
        down.Remove(f.verb);
    }

    Marks m;
    void OnGUI()
    {
        if (Event.current.type != EventType.Repaint) return;
        long since = Shares.Clock;
        Paint(Now, stickId >= 0 ? new Vector2(origin.x, Screen.height - origin.y) : (Vector2?)null);
        Shares.Add("buttons", since);
    }
    // for the check pictures: any size of screen, with some buttons held
    public void Paint(int w, int h, float dpi, string[] held, Vector2? thumb, Vector2 stick)
    {
        down.Clear();
        foreach (string v in held) down.Add(v);
        Stick = stick;
        settled = true;
        Paint(new Frame(w, h, dpi, new Rect(0, 0, w, h)), thumb);
        settled = false;
        down.Clear();
        Stick = Vector2.zero;
    }

    void Paint(Frame f, Vector2? thumb)
    {
        if (m == null) m = new Marks(new Material(marks), new Material(keyShader), keyGlow, weapons, medium, strong, mono);
        bool srgb = GL.sRGBWrite;
        GL.sRGBWrite = QualitySettings.activeColorSpace == ColorSpace.Linear;
        m.Begin(Mathf.RoundToInt(f.w * f.css), Mathf.RoundToInt(f.h * f.css));
        float c = f.css;
        Pad(f);
        if (thumb is Vector2 at) StickAt(at, f.ui * c);
        if (!Job(f)) { if (player.GunOut) Ammo(f, player.body.sim); else if (player.boxes.Cash > 0) Corner(f, null, null, "$ " + player.boxes.Cash, Marks.Ink); }
        if (coins.Says) Found(f);
        if (eggs && eggs.Says) Hunt(f);
        if (!player.Down) Places(f);
        Names(f);
        if (!player.Down) Tank(f);
        if (player.GunOut && !player.Down) Cross(f, player.body.sim);
        else if (player.body.spark && !player.Down && (player.boom.phase == Boomerang.Phase.Draws || player.boom.phase == Boomerang.Phase.Throws)) Cross(f, null);
        if (updater.Label != "") Row(f, Offer(f), updater.Label, updater.Share, Held("update"));
        Bun(f);
        if (Menu)
        {
            if (account.Label != "") Row(f, Door(f), account.Label, 0, Held("account"));
            if (account.Open) Wallets(f);
            else Row(f, Closet(f), "WARDROBE", 0, Held("closet"));
            if (wardrobe.Open) Clothes(f);
        }
        m.End();
        GL.sRGBWrite = srgb;
    }

    // drawn where the thumb came down: a ring and a square nub
    void StickAt(Vector2 at, float k)
    {
        float r = StickSize * .42f, travel = r * .62f, nub = r * .28f, mid = StickSize / 2;
        m.Pane(at.x - mid * k, at.y - mid * k, StickSize, StickSize, k);
        m.Ring(mid, mid, r, Marks.Dim, 1.5f);
        m.Bar(mid + Stick.x * travel - nub, mid - Stick.y * travel - nub, nub * 2, nub * 2, Marks.Ink);
    }

    // the corner readout, over the buttons
    void Corner(Frame f, string name, string number, string under, Color tone)
    {
        float k = f.hud * AmmoScale;
        m.Pane((f.corner.x - 6 * f.pad - AmmoW * k) * f.css, (f.corner.y - 196 * f.pad - AmmoH * k) * f.css, AmmoW, AmmoH, k * f.css, -16, -10, .22f);
        if (name != null) m.Label(name, AmmoW, 11, Marks.Soft, 1);
        if (number != null) m.Text(number, AmmoW, 63, 40, tone, Marks.Face.Mono, 0, 1);
        if (under != null) m.Text(under, AmmoW, 84, 13, Marks.Soft, Marks.Face.Mono, 0, 1);
    }
    void Ammo(Frame f, GunSim g) => Corner(f, g.reload > 0 ? "Reloading" : "Magazine", g.mag.ToString(), "/ " + g.spec.mag, g.reload > 0 ? Marks.Faint : Marks.Ink);
    // the coins he has found, top right: how many, and where they are
    void Found(Frame f)
    {
        float k = f.hud * AmmoScale;
        m.Pane((f.w - f.right - (Margin + Bezel) * f.k - AmmoW * k) * f.css, (f.top + 14) * f.css, AmmoW, AmmoH, k * f.css);
        m.Label("Schizodio", AmmoW, 11, Marks.Soft, 1);
        if (coins.Counts) m.Text(coins.Number, AmmoW, 52, 34, Marks.Ink, Marks.Face.Mono, 0, 1);
        m.Label(coins.Under, AmmoW, coins.Counts ? 80 : 40, Marks.Soft, 1);
    }
    // the egg hunt, under it: how warm it is here, and how many are left
    void Hunt(Frame f)
    {
        float k = f.hud * AmmoScale;
        m.Pane((f.w - f.right - (Margin + Bezel) * f.k - AmmoW * k) * f.css, (f.top + 14 + (coins.Says ? AmmoH * k + 6 : 0)) * f.css, AmmoW, AmmoH, k * f.css);
        m.Label(eggs.Title, AmmoW, 11, Marks.Soft, 1);
        m.Text(eggs.Big, AmmoW, 48, 30, Marks.Ink, Marks.Face.Strong, 0, 1);
        if (eggs.Share > 0) m.Meter(AmmoW - 120, 60, 120, 5, eggs.Share, 5, Marks.Ink);
        m.Label(eggs.Under, AmmoW, 84, Marks.Soft, 1);
    }
    // a box in his hands: how far to go and what it pays; put down there: what he got
    bool Job(Frame f)
    {
        var b = player.boxes;
        if (b.Since < 4) Corner(f, "Delivered", "+$" + b.Paid, "$ " + b.Cash, Marks.Ink);
        else if (b.Hauling(out var title, out var number, out var under, out _)) Corner(f, title, number, under, Marks.Ink);
        else if (player.Laden && b.On) Corner(f, "Delivery", Mathf.RoundToInt(b.Away) + " m", "$ " + b.Pay, Marks.Ink);
        else return false;
        return true;
    }

    // over the box his button is for, what it does; and the way to the place, kept inside the screen
    Vector2? tapAt;
    void Places(Frame f)
    {
        var lens = player.cam.GetComponent<Camera>();
        var b = player.boxes;
        float k = f.ui * f.css;
        bool On(Vector3 at, out float x, out float y)
        {
            Vector3 v = lens.WorldToViewportPoint(at);
            x = v.x; y = 1 - v.y;
            return v.z > 0;
        }
        string does = b.Hint(out var over) ?? player.CarHint(out over) ?? player.TigerHint(out over) ?? player.FitHint(out over);
        // (the button of the lights may be tapped itself)
        string push = does == null ? player.PushHint(out over) : null;
        does ??= push;
        tapAt = push != null && On(over - Vector3.up * .3f, out float tx, out float ty) ? new Vector2(tx * Screen.width, (1 - ty) * Screen.height) : (Vector2?)null;
        if (does != null && On(over, out float bx, out float by))
        {
            m.Pane(bx * f.w * f.css, by * f.h * f.css, 1, 1, k);
            m.Label(does, 0, 2, Marks.Ink, 0);
            Shows(bx * f.w * f.css, by * f.h * f.css - 25 * k, k);
        }
        bool hauls = b.Hauling(out _, out _, out _, out var goal);
        if (!hauls) goal = b.Spot + Vector3.up * 1.9f;
        float away = new Vector2(goal.x - player.transform.position.x, goal.z - player.transform.position.z).magnitude;
        if ((hauls || b.On) && away > (hauls ? Delivery.BayNear + 1 : 4)) Way(goal, Mathf.RoundToInt(away) + " m");
        // somebody else's van with boxes in it
        if (Online.Main && Online.Main.Prey(out var prey, out int worth)) Way(prey, "$ " + worth);
        void Way(Vector3 to, string says)
        {
            bool ahead = On(to, out float x, out float y);
            if (!ahead) { x = 1 - x; y = 1; }
            float side = 46 * f.ui / f.w, high = 46 * f.ui / f.h;
            if (!ahead && x > side && x < 1 - side) x = x < .5f ? side : 1 - side;
            x = Mathf.Clamp(x, side, 1 - side); y = Mathf.Clamp(y, high, .5f);
            m.Pane(x * f.w * f.css, y * f.h * f.css, 1, 1, k);
            m.Line(0, -7, 7, 0, 1.8f, Marks.Ink); m.Line(7, 0, 0, 7, 1.8f, Marks.Ink); m.Line(0, 7, -7, 0, 1.8f, Marks.Ink); m.Line(-7, 0, 0, -7, 1.8f, Marks.Ink);
            m.Text(says, 0, 24, 11, Marks.Ink, Marks.Face.MonoStrong, 0, 0);
        }
        m.Flat();
    }

    // flight.view.ts: the jetpack's tank, only while he flies or some of it is gone
    void Tank(Frame f)
    {
        if (player.Rides) return;
        var fly = player.body.flight;
        float fuel = Mathf.Clamp01(1 - fly.spent);
        bool flying = fly.thrust;
        if (!flying && fuel > .996f) return;
        bool low = fuel <= .1f;
        Color tone = flying || low ? Marks.Ink : Marks.Faint;
        m.Pane((f.left + HudMargin * f.hud) * f.css, (f.h - f.bottom - (HudMargin + ReadH + 8 + ReadH) * f.hud) * f.css, ReadW, ReadH, f.hud * f.css, 16, -10, .22f);
        m.Label(low ? "Thrust — low" : flying ? "Thrust" : "Refuelling", 0, 11, Marks.Soft);
        m.Meter(0, 27, ReadW, 14, fuel, 10, tone);
        m.Text(Mathf.RoundToInt(fuel * 100) + "%", 0, 67, 22, tone, Marks.Face.MonoStrong);
    }

    // in the way 00 draws a row that is waiting for you: a dark rail and a thin line round it
    void Row(Frame f, Rect o, string says, float share, bool held)
    {
        float w = o.width;
        m.Pane(o.x * f.css, o.y * f.css, o.width, o.height, f.css);
        m.Bar(0, 0, w, OfferH, Marks.Fade(Marks.Rail, held ? .95f : .82f));
        m.Bar(0, OfferH - 3, w * Mathf.Clamp01(share), 3, Marks.Ink);
        float t = held ? 2 : 1;
        m.Bar(0, 0, w, t, Marks.Ink); m.Bar(0, OfferH - t, w, t, Marks.Ink); m.Bar(0, t, t, OfferH - 2 * t, Marks.Ink); m.Bar(w - t, t, t, OfferH - 2 * t, Marks.Ink);
        // long messages are set smaller
        float size = Mathf.Min(11, 11 * 23f / says.Length * w / OfferW);
        m.Text(says, w / 2, OfferH / 2, size, Marks.Ink, Marks.Face.Strong, .16f, 0, true);
    }

    // Axe's menu button (#menu-toggle of its app.css): a round of thin glass with the burger on it, blue while it is held or open
    void Bun(Frame f)
    {
        Vector2 at = Burger(f);
        m.Flat();
        float c = f.css, x = at.x * c, y = at.y * c, r = BurgerR * c;
        bool on = Menu || Held("menu");
        Color blue = new Color(0, .706f, 1);
        // (a little darker below than there: here no blurred glass lies under it)
        m.Disc(x, y + 2 * c, r + 1.5f * c, new Color(0, 0, 0, .12f));
        m.Disc(x, y, r, new Color(.03f, .05f, .07f, .30f));
        m.Disc(x, y, r, on ? new Color(0, .55f, 1, .18f) : new Color(1, 1, 1, .06f));
        if (on) for (int i = 1; i <= 5; i++) m.Ring(x, y, r + i * 1.6f * c, Marks.Fade(blue, .20f * (1 - i / 6f)), 1.7f * c);
        m.Ring(x, y, r - .5f * c, on ? Marks.Fade(blue, .6f) : new Color(1, 1, 1, .22f), c);
        m.Icon(burger, new Rect(0, 0, 1, 1), x, y, 30 * c, on ? new Color(.376f, .812f, 1) : new Color(.933f, .965f, 1));
    }

    // what he has on the two chains, and the way out
    void Wallets(Frame f)
    {
        Rect o = Purses(f);
        float w = o.width, h = o.height, end = h - LeaveH;
        m.Pane(o.x * f.css, o.y * f.css, w, h, f.css);
        m.Bar(0, 0, w, h, Marks.Fade(Marks.Rail, .9f));
        m.Bar(0, 0, w, 1, Marks.Ink); m.Bar(0, h - 1, w, 1, Marks.Ink); m.Bar(0, 1, 1, h - 2, Marks.Ink); m.Bar(w - 1, 1, 1, h - 2, Marks.Ink);
        void Coin(string name, string much, float y)
        {
            m.Label(name, 14, y, Marks.Soft);
            m.Text(much, w - 14, y + 1, Mathf.Min(18, 18 * 11f / much.Length), Marks.Ink, Marks.Face.MonoStrong, 0, 1);
        }
        void Where(string chain, string address, float y)
        {
            m.Text(chain, 14, y, 10, Marks.Dim);
            m.Text(Purse.Short(address), w - 14, y, 10, Marks.Dim, Marks.Face.Mono, 0, 1);
        }
        Coin("Axe", account.Axe, 28);
        Coin("Schizodio", account.Schizodio, 58);
        m.Bar(14, 75, w - 28, 1, Marks.Fade(Marks.Dim, .4f));
        Where("Solana wallet", account.Me.solana, 98);
        Where("Starknet wallet", account.Me.starknet, 119);
        if (holder.Known)
        {
            m.Text("Schizodio NFTs", 14, 119 + NftH - 5, 10, Marks.Dim);
            m.Text(holder.Any ? holder.Nfts.ToString() : "none shown yet", w - 14, 119 + NftH - 5, 10, holder.Nfts > 0 ? Marks.Ink : Marks.Dim, Marks.Face.Mono, 0, 1);
            m.Bar(0, end - LeaveH, w, 1, Marks.Fade(Marks.Dim, .6f));
            if (Held("prove")) m.Bar(1, end - LeaveH, w - 2, LeaveH - 1, Marks.Fade(Marks.Ink, .15f));
            m.Text(holder.Says, w / 2, end - LeaveH / 2, 10, Marks.Ink, Marks.Face.Strong, .16f, 0, true);
        }
        m.Bar(0, end, w, 1, Marks.Fade(Marks.Dim, .6f));
        if (Held("leave")) m.Bar(1, end, w - 2, LeaveH - 1, Marks.Fade(Marks.Ink, .15f));
        m.Text(account.Leaving, w / 2, end + LeaveH / 2, 10, Marks.Ink, Marks.Face.Strong, .16f, 0, true);
    }

    void Clothes(Frame f)
    {
        Rect o = Rail(f);
        float w = o.width, h = o.height;
        m.Pane(o.x * f.css, o.y * f.css, w, h, f.css);
        m.Bar(0, 0, w, h, Marks.Fade(Marks.Rail, .9f));
        m.Bar(0, 0, w, 1, Marks.Ink); m.Bar(0, h - 1, w, 1, Marks.Ink); m.Bar(0, 1, 1, h - 2, Marks.Ink); m.Bar(w - 1, 1, 1, h - 2, Marks.Ink);
        for (int i = 0; i < kinds.Length; i++)
        {
            float y = RowH * i, mid = y + RowH / 2;
            if (i > 0) m.Bar(1, y, w - 2, 1, Marks.Fade(Marks.Dim, .3f));
            for (int s = -1; s <= 1; s += 2)
            {
                bool held = Held("closet" + (s < 0 ? "-" : "+") + i);
                if (held) m.Bar(s < 0 ? 1 : w / 2, y + 1, w / 2 - 1, RowH - 1, Marks.Fade(Marks.Ink, .15f));
                float x = s < 0 ? 16 : w - 16;
                m.Line(x - 3 * s, mid - 6, x + 3 * s, mid, 2, Marks.Ink); m.Line(x + 3 * s, mid, x - 3 * s, mid + 6, 2, Marks.Ink);
            }
            m.Text(kinds[i], 32, mid, 10, Marks.Dim, Marks.Face.Medium, 0, -1, true);
            string says = wardrobe.Worn((Wardrobe.Slot)i).says;
            m.Text(says, w - 32, mid, Mathf.Min(11, 11 * 20f / says.Length), Marks.Ink, Marks.Face.Strong, 0, 1, true);
        }
    }

    // crosshair.view.ts: the brackets stand exactly as wide as the next ball may stray, with a mark when one lands
    void Cross(Frame f, GunSim g)
    {
        float k = Mathf.Max(1, Mathf.Round(f.hud * f.css)), cx = Mathf.Round(f.w * f.css / 2), cy = Mathf.Round(f.h * f.css / 2);
        m.Pane(cx, cy, 1, 1, k);
        float s = Mathf.Min(60, Mathf.Round((g == null ? 8 : 6 + g.Spread(player.body.flight.across.magnitude) * 700) / 2) * 2);
        for (int pass = 0; pass < 2; pass++)
        {
            float p = pass == 0 ? 1 : 0, t = 1 + 2 * p, arm = 5 + p;
            Color c = pass == 0 ? Marks.Fade(Marks.Night, .6f) : Marks.Ink;
            m.Bar(-1 - p, -1 - p, 2 + 2 * p, 2 + 2 * p, c);
            foreach (int sx in new[] { -1, 1 })
                foreach (int sy in new[] { -1, 1 })
                {
                    float x = sx * s, y = sy * s;
                    m.Bar(sx > 0 ? x - p : x - arm, y - t / 2, arm + p, t, c);
                    m.Bar(x - t / 2, sy > 0 ? y - p : y - arm, t, arm + p, c);
                    if (hitShown > 0) m.Line(sx * (7 - p), sy * (7 - p), sx * (14 + p), sy * (14 + p), 2 + 2 * p, Marks.Fade(c, hitShown / .28f));
                }
        }
        m.Flat();
    }
}
