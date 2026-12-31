using System.Collections.Generic;
using UnityEngine;

// Puts 00's moving body onto his own bones: every limb points the way 00's does, at his own lengths, so the soles land where
// 00 put them. His spine and neck have more joints than 00's: they share the bend.
public partial class Wear
{
    readonly Transform hips, spine, chest, upper, neck, head;
    readonly Transform[] thigh = new Transform[2], shin = new Transform[2], foot = new Transform[2], toe = new Transform[2], arm = new Transform[2], fore = new Transform[2], hand = new Transform[2];
    readonly Dictionary<Transform, Quaternion> straight = new Dictionary<Transform, Quaternion>();
    readonly Vector3 hipsFrom, overThighs;
    readonly KeyValuePair<Transform, Quaternion>[] still;
    // what 00 needs to know of his build (bridge `params`)
    public readonly float[] lengths;

    public Wear(Transform model, System.Func<Transform, Matrix4x4> rest)
    {
        Transform B(string n) => Ik.Find(model, n);
        Vector3 P(Transform t) => rest(t).GetColumn(3);
        hips = B("hips"); spine = B("spine"); chest = B("chest"); upper = B("upper_chest"); neck = B("neck"); head = B("head");
        foreach (var t in new[] { hips, spine, chest, upper, neck, head }) straight[t] = rest(t).rotation;
        // a limb's own way in the T shape becomes straight down
        void Limb(Transform t, Transform next) => straight[t] = Quaternion.FromToRotation(P(next) - P(t), Vector3.down) * rest(t).rotation;
        for (int i = 0; i < 2; i++)
        {
            string s = i == 0 ? ".L" : ".R", low = i == 0 ? ".l" : ".R";
            thigh[i] = B("upper_leg" + s); shin[i] = B("lower_leg" + s); foot[i] = B("foot" + s); toe[i] = B("toes" + s);
            arm[i] = B("upper_arm" + s); fore[i] = B("lower_arm" + s); hand[i] = B("hand" + low);
            Limb(thigh[i], shin[i]); Limb(shin[i], foot[i]);
            straight[foot[i]] = rest(foot[i]).rotation; straight[toe[i]] = rest(toe[i]).rotation;
            Limb(arm[i], fore[i]); Limb(fore[i], hand[i]); Limb(hand[i], B("middle_proximal" + s));
        }
        Binds(rest);
        float ankle = P(foot[0]).y, tall = ankle / .08f, thighs = Vector3.Distance(P(thigh[0]), P(shin[0])), shins = Vector3.Distance(P(shin[0]), P(foot[0]));
        float root = thighs + shins + ankle + (.06f + .07f) * tall, wide = Mathf.Abs(P(thigh[0]).x - P(thigh[1]).x) / 2;
        lengths = new[] { ankle, thighs, shins, wide, .096f, P(neck).y - root, Mathf.Abs(P(arm[0]).x - P(arm[1]).x) / 2, P(arm[0]).y - root,
            Vector3.Distance(P(arm[0]), P(fore[0])), Vector3.Distance(P(fore[0]), P(hand[0])), .164f, .15f, .177f };
        overThighs = P(hips) - (P(thigh[0]) + P(thigh[1])) / 2;
        hipsFrom = P(hips) - (P(thigh[0]) + P(thigh[1])) / 2 - Vector3.up * (.06f * tall);
        // fingers, eyes and anything else 00 does not move start each frame from the same place
        var all = new List<KeyValuePair<Transform, Quaternion>>();
        foreach (var t in hips.GetComponentsInChildren<Transform>())
            if (t.name.Contains("thumb") || t.name.Contains("index") || t.name.Contains("middle") || t.name.Contains("ring") || t.name.Contains("little") || t.name.Contains("pinky") || t.name.Contains("shoulder"))
                all.Add(new KeyValuePair<Transform, Quaternion>(t, t.localRotation));
        still = all.ToArray();
    }

    public Vector3 Hips => hips.position;
    public Vector3 Ankle(int side) => foot[side].position;
    public Vector3 Ball(int side) => toe[side].position;

    // 00 runs with empty hands: its fists pump up to the chin and across the chest. His right hand has an axe in it, which went
    // through his face and body. That arm keeps 00's swing forward and back but not the turn inwards, and the elbow opens only
    // a little past here, so the axe stays low, beside him and pointing ahead.
    const float Bend = 30, Give = .12f, BackMost = -25, Out = 7;
    public void Carry(Moves m, float w = 1)
    {
        Quaternion a = arm[1].rotation, b = fore[1].rotation, c = hand[1].rotation;
        Quaternion torso = m.Turn(Moves.Torso), un = Quaternion.Inverse(torso);
        Vector3 u = un * m.Turn(Moves.UpperArm[1]) * Vector3.down, f = un * m.Turn(Moves.Forearm[1]) * Vector3.down;
        Quaternion Swung(float pitch, float side) => torso * Quaternion.AngleAxis(side, Vector3.forward) * Quaternion.AngleAxis(-pitch, Vector3.right);
        float up = Mathf.Atan2(u.z, -u.y) * Mathf.Rad2Deg, low = Mathf.Atan2(f.z, -f.y) * Mathf.Rad2Deg;
        if (low < -120) low += 360;
        low = low > Bend ? Bend + (low - Bend) * Give : Mathf.Max(low, BackMost);
        arm[1].rotation = Swung(up, Mathf.Max(Out, Mathf.Asin(Mathf.Clamp(u.x, -1, 1)) * Mathf.Rad2Deg)) * straight[arm[1]];
        fore[1].rotation = Swung(low, Out) * straight[fore[1]];
        hand[1].rotation = Swung(low, Out) * straight[hand[1]];
        if (w >= 1) return;
        Quaternion x = arm[1].rotation, y = fore[1].rotation, z = hand[1].rotation;
        arm[1].rotation = Quaternion.Slerp(a, x, w); fore[1].rotation = Quaternion.Slerp(b, y, w); hand[1].rotation = Quaternion.Slerp(c, z, w);
    }

    public void Put(Moves m)
    {
        foreach (var s in still) s.Key.localRotation = s.Value;
        Quaternion pelvis = m.Turn(Moves.Pelvis), torso = m.Turn(Moves.Torso), skull = m.Turn(Moves.Head);
        void Set(Transform t, Quaternion turn) => t.rotation = turn * straight[t];
        Set(hips, pelvis);
        hips.position = m.Place(Moves.Pelvis) + pelvis * hipsFrom;
        Set(spine, Quaternion.Slerp(pelvis, torso, .5f)); Set(chest, torso); Set(upper, torso);
        Set(neck, Quaternion.Slerp(torso, skull, .5f)); Set(head, skull);
        for (int i = 0; i < 2; i++)
        {
            Set(thigh[i], m.Turn(Moves.Thigh[i])); Set(shin[i], m.Turn(Moves.Shin[i]));
            Set(foot[i], m.Turn(Moves.Foot[i])); Set(toe[i], m.Turn(Moves.Toe[i]));
            Set(arm[i], m.Turn(Moves.UpperArm[i]));
            // half of the hand's twist is the forearm's, as in a real arm
            Quaternion f = m.Turn(Moves.Forearm[i]), h = m.Turn(Moves.Hand[i]), d = Quaternion.Inverse(f) * h;
            var twist = new Quaternion(0, d.y, 0, d.w).normalized;
            Set(fore[i], f * Quaternion.Slerp(Quaternion.identity, twist, .5f));
            Set(hand[i], h);
        }
    }
}
