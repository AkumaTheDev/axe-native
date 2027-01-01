using System;
using System.Linq;
using UnityEngine;

// Checks of standing on the car and of the boxes in its boot.
public static partial class Build
{
    static void Atop(int steps, float stick = 0, bool sprint = false, Func<int, bool> jump = null, Action<int> each = null)
    {
        for (int i = 0; i < steps; i++) { Play(1, stick, sprint, jump != null && jump(i), false, _ => car_.Feel(him.moves)); each?.Invoke(i); }
    }
    static float Over_() => car_.Top(him.moves.At, out float y) ? him.moves.At.y - y : -99;

    static void Booted()
    {
        if (!Ready()) return;
        var mode = Physics.simulationMode;
        Begin();
        Weapon(false);
        Vector3 home = car_.At;
        float yaw = car_.Yaw;
        Stand(home.x - 4, home.z - 6, 0);
        car_.Place(home, yaw);
        Roll(120);
        Physics.simulationMode = SimulationMode.Script;
        Vector3 rest = car_.At;

        // from the ground he jumps on the bonnet and walks over the whole car
        foreach (var (name, x, z, turn) in new[] { ("front", .1f, 3.35f, 180f), ("side", 1.75f, 1.45f, -90f), ("back", .15f, -3.4f, 0f) })
        {
            Vector3 from = By(x, 0, z);
            Stand(from.x, from.z, yaw + turn);
            Atop(40);
            bool on = false; float high = 0; int took = 0;
            // (up to it, then a tap on the jump and the stick held on towards it)
            Atop(260, 1, false, i => !on && i % 60 >= 38 && i % 60 < 44, i => { if (!on && !him.flight.Airborne && !him.moves.Holds && Mathf.Abs(Over_()) < .12f) { on = true; took = i; high = him.moves.At.y - rest.y; } if (i == 46 || i == 58 || i == 75) Shot($"60-on-{name}-{i}", By(x + (name == "side" ? .4f : 3.2f), 1.5f, z + (name == "side" ? 3.2f : 0)), By(x * .5f, .7f, z * .6f), 46); });
            Debug.Log($"AXE atop: from the {name} he is on the car {on}, after {took} steps, {high:0.00} over its middle");
            Need(on, $"he does not get on the car from the {name}");
        }
        // over it from front to back: his shoes on the metal everywhere, and nothing throws him off
        {
            Vector3 p = By(.25f, 0, 1.75f);
            car_.Top(p, out float y);
            Stand(p.x, p.z, yaw + 180);
            car_.Feel(him.moves);
            him.moves.Place(new Vector3(p.x, y + .05f, p.z), yaw + 180);
            Atop(30);
            Need(Mathf.Abs(Over_()) < .04f, $"put on the bonnet he stands {Over_():0.00} m off it");
            Shot("61-bonnet", By(2.6f, 1.5f, 3.4f), By(0, .8f, 1.2f), 44);
            float worst = 0, top = 0; int off = 0, over = 0;
            Atop(260, .55f, false, null, i =>
            {
                float gap = Over_();
                if (gap < -50) { off++; return; }
                over++;
                if (!him.flight.Airborne) worst = Mathf.Max(worst, Mathf.Abs(gap));
                top = Mathf.Max(top, him.moves.At.y);
                if (i == 50 || i == 100 || i == 150) Shot($"61-walk-{i}", By(3.3f, 1.7f, .6f), By(0, .9f, .1f), 50);
            });
            car_.Top(By(0, 0, -.5f), out float roof);
            Debug.Log($"AXE atop: over the car {over} steps, at most {worst * 1000:0} mm off its skin, highest {top - rest.y:0.00} (roof {roof - rest.y:0.00})");
            Need(top > roof - .06f, "he does not get up the windscreen on to the roof");
            Need(worst < .12f, $"walking over the car he is {worst * 1000:0} mm off it");
        }
        // it rolls off with him: he goes along
        {
            Vector3 p = By(0, 0, -.4f);
            car_.Top(p, out float y);
            car_.Feel(him.moves);
            him.moves.Place(new Vector3(p.x, y + .05f, p.z), yaw);
            Atop(30);
            Vector3 stood = car_.frame.InverseTransformPoint(him.moves.At), began = car_.At;
            Shot("62-roof", By(3.2f, 1.9f, 2.2f), By(0, 1.1f, -.2f), 44);
            float lifts = 0;
            for (int i = 0; i < 90; i++) { car_.transform.position += car_.transform.forward * .03f; car_.GetComponent<Rigidbody>().position = car_.transform.position; Physics.SyncTransforms(); Atop(1); lifts = Mathf.Max(lifts, Mathf.Abs(Over_())); }
            Vector3 now = car_.frame.InverseTransformPoint(him.moves.At);
            Debug.Log($"AXE atop: the car went {Vector3.Distance(began, car_.At):0.00} m with him, he slid {(now - stood).magnitude * Car.Big:0.00} m on it, {Over_():0.000} over it at the end, {lifts:0.000} at most, in the air {him.flight.Airborne}");
            Need((now - stood).magnitude < .15f && Mathf.Abs(Over_()) < .08f, "he does not go with the car he stands on");
            car_.Place(home, yaw);
            Roll(60);
            Physics.simulationMode = SimulationMode.Script;
        }

        // ---- the boot
        var d = who.boxes;
        Delivery.Crate New(Vector3 at)
        {
            var o = UnityEngine.Object.Instantiate(d.carton, at, Quaternion.Euler(0, yaw + 20, 0), World.Main.transform);
            o.name = "Box"; o.SetActive(true);
            var c = new Delivery.Crate { t = o.transform, body = o.GetComponent<Rigidbody>(), box = o.GetComponent<BoxCollider>() };
            d.all.Add(c);
            return c;
        }
        void Live_(int steps, Action<int> each = null) { for (int i = 0; i < steps; i++) { car_.Drive(0, 0, true); car_.Tick(Tick); Turn(1); car_.Show(Tick); each?.Invoke(i); } }
        bool Takes(Vector3 at, float turn, out Delivery.Crate c)
        {
            Stand(at.x, at.z, turn);
            Vector3 f = Quaternion.Euler(0, turn, 0) * Vector3.forward * .5f;
            c = New(new Vector3(at.x + f.x, him.moves.At.y + Delivery.Half + .02f, at.z + f.z));
            Live_(40);
            d.Use();
            Live_(110);
            return d.Held == c && him.moves.Carrying == Moves.Carry.Hold;
        }
        foreach (var l in car_.lids) Need(l.enabled, "the shut boot is not solid");
        int stowed = 0;
        for (int k = 0; k < 4; k++)
        {
            float far = k < 2 ? .75f : 2.3f;
            Vector3 at = By(k % 2 == 0 ? 0 : .15f, 0, -2.24f - far / Car.Big);
            if (!Takes(at, yaw, out var c)) { Need(false, $"he has no box in his hands at the boot ({him.moves.Carrying})"); continue; }
            if (k == 0) { Need(d.Boots(false) == "Open the boot", $"with a box at the shut boot his button says {d.Boots(false)}"); d.Use(); Live_(90); Need(car_.Of(Car.Part.Boot).open > .9f && d.Held == c, "the boot does not open to him"); }
            Shot($"63-before-{k}", By(3.0f, 1.5f, -4.2f), By(0, .5f, -2.1f), 46, 1200, 760);
            string says = d.Boots(false);
            Need(says == (k < 2 ? "Put in the boot" : "Throw in the boot"), $"{far} m behind the open boot his button says {says}");
            d.Use();
            float clash = 0; int kk = k;
            Live_(80, i =>
            {
                foreach (var h in car_.hull) if (h.enabled && Physics.ComputePenetration(c.box, c.t.position, c.t.rotation, h, h.transform.position, h.transform.rotation, out _, out float deep)) clash = Mathf.Max(clash, deep);
                if (i == (kk < 2 ? 14 : 18)) Shot($"63-in-{kk}", By(3.0f, 1.5f, -4.2f), By(0, .5f, -2.1f), 46, 1200, 760);
            });
            bool lies = c.home == car_ && c.flies >= 1;
            stowed += lies ? 1 : 0;
            Debug.Log($"AXE boot: box {k} from {far} m lies in it {lies}, at {car_.frame.InverseTransformPoint(c.t.position)}, {clash * 1000:0} mm into the car at most");
            Need(lies, "the box does not lie in the boot");
            Need(clash < .012f, $"on its way in the box goes {clash * 1000:0} mm into the car");
            Need(d.Held == null && !him.moves.Laden, "his hands are not empty after it");
        }
        Shot("64-boot", By(.5f, 1.5f, -4.0f), By(0, .4f, -1.9f), 40, 1200, 900);
        Shot("64-boot-near", By(0, .75f, -3.0f), By(0, .36f, -1.8f), 50, 1200, 900);
        // shut, it drives: they lie where they lay
        {
            car_.Move(Car.Part.Boot, 0);
            Live_(120);
            Need(car_.lids.All(l => l.enabled) && !car_.Open(Car.Part.Boot), "the boot does not shut over them");
            var mine = d.all.Where(c => c.home == car_).ToArray();
            var lay = mine.Select(c => car_.frame.InverseTransformPoint(c.t.position)).ToArray();
            Stand(home.x - 4, home.z - 6, 0);
            car_.Driven = true; car_.motor.Start(true);
            Roll(200, .8f);
            float slid = mine.Select((c, i) => Vector3.Distance(lay[i], car_.frame.InverseTransformPoint(c.t.position))).DefaultIfEmpty(0).Max();
            Debug.Log($"AXE boot: {mine.Length} boxes, driven {Vector3.Distance(car_.At, home):0} m they moved {slid * 1000:0} mm");
            Need(mine.Length == stowed && slid < .01f, $"the boxes move {slid * 1000:0} mm about in the boot");
            Need(Vector3.Distance(car_.At, home) > 3, "the car did not drive with the boxes");
            car_.Driven = false; car_.motor.Start(false);
            car_.Place(home, yaw);
            Roll(60);
            Physics.simulationMode = SimulationMode.Script;
        }
        // and one out again
        {
            car_.Move(Car.Part.Boot, 1);
            Vector3 at = By(0, 0, -2.24f - .6f / Car.Big);
            Stand(at.x, at.z, yaw);
            Live_(100);
            Need(d.Boots(false) == "Take a box out", $"at the open boot with empty hands his button says {d.Boots(false)}");
            d.Use();
            Live_(150);
            Debug.Log($"AXE boot: out again he holds it {d.Held != null} ({him.moves.Carrying}), {d.all.Count(c => c.home)} left in it");
            Need(d.Held != null && him.moves.Carrying == Moves.Carry.Hold, "he does not get the box out of the boot");
            Shot("65-out", By(3.0f, 1.5f, -4.2f), By(0, .5f, -2.3f), 46, 1200, 760);
            d.Drop();
        }
        foreach (var c in d.all.Where(c => c.slot < 0).ToArray()) { UnityEngine.Object.DestroyImmediate(c.t.gameObject); d.all.Remove(c); }
        car_.Move(Car.Part.Boot, 0);
        for (int i = 0; i < 200; i++) car_.Show(Tick);
        car_.gameObject.SetActive(false); car_.Feel(him.moves); car_.gameObject.SetActive(true);
        car_.Place(home, yaw);
        Stand(0, 0, 0);
        Physics.simulationMode = mode;
    }
}
