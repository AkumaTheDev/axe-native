using UnityEngine;

// dead's get-up shapes (packages/body/src/getup.ts), carried over number for number by machine: from the front to the knees, from
// the back or a side to sitting, then up to standing.
public static class DollClips
{
    public class Key { public float p, core, arms, legs, handL, handR, handFwd, handWide, root, rootUp, rootFwd, chestUp, chestFwd, upright; public int grip; public Doll.Pose pose; }
    public class Step { public float from, to, atFrom, atTo; }
    public class Clip { public int ticks; public bool feet; public Step lead, trail; public Key[] keys; }
    static Step S(float a, float b, float c, float d) => new Step { from = a, to = b, atFrom = c, atTo = d };
    static Doll.Pose P(Quaternion sl, Quaternion sr, float el, float er, Quaternion hl, Quaternion hr, Quaternion spine, Quaternion neck, float kl, float kr, float al, float ar) =>
        new Doll.Pose { shoulder = new[] { sl, sr }, elbow = new[] { el, er }, hip = new[] { hl, hr }, spine = spine, neck = neck, knee = new[] { kl, kr }, ankle = new[] { al, ar } };
    static Key K(float p, int grip, Doll.Pose pose, float core, float arms, float legs, float handL, float handR, float handFwd, float handWide, float root, float rootUp, float rootFwd, float chestUp, float chestFwd, float upright) =>
        new Key { p = p, grip = grip, pose = pose, core = core, arms = arms, legs = legs, handL = handL, handR = handR, handFwd = handFwd, handWide = handWide, root = root, rootUp = rootUp, rootFwd = rootFwd, chestUp = chestUp, chestFwd = chestFwd, upright = upright };

    public static readonly Clip ProneToKnees = new Clip { ticks = 62, feet = true, lead = S(.62f, .9f, 0, .42f), trail = null, keys = new[] {
        K(0, 0, P(Doll.Swing(.55f, -.75f), Doll.Swing(.55f, .75f), 1.9f, 1.9f, Doll.Swing(.05f, -.05f), Doll.Swing(.05f, .05f), Doll.Spine(-.1f), Doll.Spine(.15f), -.15f, -.15f, -.5f, -.5f),
            .5f, .7f, .35f, .5f, .5f, 1.36f, .34f, .3f, .16f, .86f, .1f, .42f, 0),
        K(.3f, 3, P(Doll.Swing(.7f, -.8f), Doll.Swing(.7f, .8f), 2.2f, 2.2f, Doll.Swing(.05f, -.05f), Doll.Swing(.05f, .05f), Doll.Spine(-.2f), Doll.Spine(.3f), -.2f, -.2f, -.6f, -.6f),
            .75f, 1, .45f, 1, 1, 1.33f, .34f, .5f, .2f, .84f, .16f, .4f, 0),
        K(.62f, 35, P(Doll.Swing(1.1f, -.6f), Doll.Swing(1.1f, .6f), .55f, .55f, Doll.Swing(.5f, -.05f), Doll.Swing(.5f, .05f), Doll.Spine(.15f), Doll.Spine(.25f), -.35f, -.35f, .35f, .35f),
            1, 1, .7f, 1, 1, 1.3f, .32f, .85f, .46f, .7f, .3f, .3f, .05f),
        K(1, 15, P(Doll.Swing(1.35f, -.4f), Doll.Swing(1.35f, .4f), .35f, .35f, Doll.Swing(1.5f, -.12f), Doll.Swing(1.1f, .1f), Doll.Spine(.3f), Doll.Spine(.1f), -1.75f, -1.5f, -.3f, -.3f),
            1, 1, .9f, 1, 1, 1.24f, .3f, 1, .44f, .5f, .26f, .26f, .15f) } };
    public static readonly Clip SupineToSeated = new Clip { ticks = 66, feet = false, lead = S(.3f, .66f, .72f, .34f), trail = S(.4f, .76f, .72f, .3f), keys = new[] {
        K(0, 0, P(Doll.Swing(.1f, -.15f), Doll.Swing(.1f, .15f), .25f, .25f, Doll.Swing(.05f, -.05f), Doll.Swing(.05f, .05f), Doll.Spine(0), Doll.Spine(-.3f), -.1f, -.1f, -.2f, -.2f),
            .5f, .4f, .4f, 0, 0, .5f, .3f, .3f, .13f, 0, .04f, -.14f, 0),
        K(.36f, 0, P(Doll.Swing(.9f, -.25f), Doll.Swing(.9f, .25f), .5f, .5f, Doll.Swing(1, -.08f), Doll.Swing(1, .08f), Doll.Spine(.25f), Doll.Spine(-.15f), -1.3f, -1.3f, .2f, .2f),
            .8f, .7f, .85f, 0, 0, .5f, .3f, .6f, .15f, .02f, .26f, -.05f, .1f),
        K(.72f, 16, P(Doll.Swing(1.1f, -.3f), Doll.Swing(1.1f, .3f), .75f, .75f, Doll.Swing(1.55f, -.1f), Doll.Swing(1.55f, .1f), Doll.Spine(.4f), Doll.Spine(0), -1.65f, -1.65f, .35f, .35f),
            1, .85f, 1, 0, 0, .5f, .3f, .9f, .17f, .04f, .5f, .06f, .4f),
        K(1, 48, P(Doll.Swing(.8f, -.35f), Doll.Swing(.8f, .35f), .9f, .9f, Doll.Swing(1.6f, -.12f), Doll.Swing(1.6f, .12f), Doll.Spine(.3f), Doll.Spine(.05f), -1.8f, -1.8f, .4f, .4f),
            1, .85f, 1, 0, 0, .5f, .3f, 1, .19f, .05f, .55f, .1f, .6f) } };
    public static readonly Clip SideToSeated = new Clip { ticks = 62, feet = false, lead = S(.35f, .7f, .7f, .34f), trail = S(.45f, .8f, .7f, .3f), keys = new[] {
        K(0, 1, P(Doll.Swing(.5f, -.95f), Doll.Swing(.25f, .4f), 1.9f, .5f, Doll.Swing(.5f, -.1f), Doll.Swing(.45f, .08f), Doll.Spine(.05f, .15f, -.25f), Doll.Spine(.05f, .25f), -.95f, -.8f, -.25f, -.25f),
            .55f, .75f, .5f, .6f, 0, .34f, .42f, .35f, .14f, 0, .08f, -.1f, 0),
        K(.4f, 1, P(Doll.Swing(.45f, -1.05f), Doll.Swing(.7f, .35f), 1.2f, .7f, Doll.Swing(.95f, -.12f), Doll.Swing(.9f, .1f), Doll.Spine(.2f, .28f, -.15f), Doll.Spine(0, .2f), -1.3f, -1.2f, .1f, .1f),
            .85f, 1, .8f, 1, 0, .3f, .44f, .7f, .19f, .02f, .3f, 0, .25f),
        K(.75f, 17, P(Doll.Swing(.6f, -.95f), Doll.Swing(.85f, .3f), .5f, .8f, Doll.Swing(1.4f, -.12f), Doll.Swing(1.35f, .1f), Doll.Spine(.3f, .15f, -.05f), Doll.Spine(.05f, .1f), -1.65f, -1.6f, .3f, .3f),
            1, .95f, 1, .7f, 0, .28f, .42f, .95f, .19f, .04f, .46f, .06f, .5f),
        K(1, 48, P(Doll.Swing(.8f, -.35f), Doll.Swing(.8f, .35f), .9f, .9f, Doll.Swing(1.6f, -.12f), Doll.Swing(1.6f, .12f), Doll.Spine(.3f), Doll.Spine(.05f), -1.8f, -1.8f, .4f, .4f),
            1, .85f, 1, .2f, 0, .3f, .35f, 1, .19f, .05f, .55f, .1f, .6f) } };
    public static readonly Clip KneesToStand = new Clip { ticks = 52, feet = false, lead = S(.06f, .36f, -.45f, .04f), trail = S(.44f, .7f, -.5f, -.08f), keys = new[] {
        K(0, 15, P(Doll.Swing(1.35f, -.4f), Doll.Swing(1.35f, .4f), .35f, .35f, Doll.Swing(1.5f, -.12f), Doll.Swing(1.1f, .1f), Doll.Spine(.3f), Doll.Spine(.1f), -1.75f, -1.5f, -.3f, -.3f),
            1, 1, .9f, 1, 1, .62f, .3f, 1, .44f, 0, .26f, .26f, .15f),
        K(.38f, 27, P(Doll.Swing(1.05f, -.32f), Doll.Swing(1.05f, .32f), .6f, .6f, Doll.Swing(1.55f, -.12f), Doll.Swing(.9f, .1f), Doll.Spine(.38f), Doll.Spine(0), -1.5f, -1.9f, .35f, -.2f),
            1, .95f, 1, .85f, .85f, .56f, .3f, 1, .5f, .05f, .3f, .24f, .4f),
        K(.7f, 48, P(Doll.Swing(.55f, -.25f), Doll.Swing(.55f, .25f), .6f, .6f, Doll.Swing(1.2f, -.08f), Doll.Swing(.8f, .08f), Doll.Spine(.32f), Doll.Spine(0), -1.2f, -1.05f, .3f, .25f),
            1, .8f, 1, .2f, .2f, .46f, .3f, .95f, .7f, .02f, .3f, .12f, .8f),
        K(.84f, 48, P(Doll.Swing(.3f, -.18f), Doll.Swing(.3f, .18f), .45f, .45f, Doll.Swing(.5f, -.05f), Doll.Swing(.45f, .05f), Doll.Spine(.12f), Doll.Spine(0), -.55f, -.5f, .1f, .1f),
            1, .8f, 1, 0, 0, .4f, .3f, .92f, .84f, 0, .28f, .04f, .95f),
        K(1, 48, P(Doll.Swing(.12f, -.1f), Doll.Swing(.12f, .1f), .28f, .28f, Doll.Swing(.12f, -.03f), Doll.Swing(.12f, .03f), Doll.Spine(.04f), Doll.Spine(0), -.22f, -.22f, .05f, .05f),
            1, .85f, 1, 0, 0, .35f, .3f, .85f, .94f, 0, .28f, 0, 1) } };
    public static readonly Clip SeatedToStand = new Clip { ticks = 52, feet = true, lead = null, trail = null, keys = new[] {
        K(0, 48, P(Doll.Swing(.8f, -.35f), Doll.Swing(.8f, .35f), .9f, .9f, Doll.Swing(1.6f, -.12f), Doll.Swing(1.6f, .12f), Doll.Spine(.3f), Doll.Spine(.05f), -1.8f, -1.8f, .4f, .4f),
            1, .8f, 1, 0, 0, .5f, .3f, 1, .2f, -.34f, .52f, .1f, .55f),
        K(.35f, 48, P(Doll.Swing(1, -.25f), Doll.Swing(1, .25f), .5f, .5f, Doll.Swing(1.7f, -.1f), Doll.Swing(1.7f, .1f), Doll.Spine(.45f), Doll.Spine(-.1f), -1.85f, -1.85f, .45f, .45f),
            1, .8f, 1, 0, 0, .45f, .3f, 1, .24f, -.16f, .44f, .3f, .3f),
        K(.62f, 48, P(Doll.Swing(.75f, -.22f), Doll.Swing(.75f, .22f), .6f, .6f, Doll.Swing(1.35f, -.08f), Doll.Swing(1.3f, .08f), Doll.Spine(.4f), Doll.Spine(0), -1.5f, -1.45f, .35f, .35f),
            1, .8f, 1, 0, 0, .4f, .3f, 1, .48f, -.04f, .36f, .16f, .7f),
        K(.8f, 48, P(Doll.Swing(.35f, -.2f), Doll.Swing(.35f, .2f), .45f, .45f, Doll.Swing(.6f, -.05f), Doll.Swing(.55f, .05f), Doll.Spine(.16f), Doll.Spine(0), -.65f, -.6f, .12f, .12f),
            1, .8f, 1, 0, 0, .35f, .3f, .92f, .78f, 0, .3f, .04f, .95f),
        K(1, 48, P(Doll.Swing(.12f, -.1f), Doll.Swing(.12f, .1f), .28f, .28f, Doll.Swing(.12f, -.03f), Doll.Swing(.12f, .03f), Doll.Spine(.04f), Doll.Spine(0), -.22f, -.22f, .05f, .05f),
            1, .85f, 1, 0, 0, .35f, .3f, .85f, .94f, 0, .28f, 0, 1) } };
}
