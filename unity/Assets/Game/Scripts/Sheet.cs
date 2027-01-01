using UnityEngine;

// What one kind of vehicle is: how heavy, how strong, how it is sprung and braked, its gears. Everything that drives, sounds or is drawn asks
// this, never the vehicle's name; a new vehicle is a model and a sheet. As written here it is the Audi; the lengths are the vehicle's own metres.
[System.Serializable]
public class Sheet
{
    public string name = "rs5";
    [Header("the body")]
    public float mass = 2370;
    // its length, width and height, as far as they make it hard to turn, and its balance point
    public Vector3 bulk = new Vector3(4.7f, 1.9f, 1.1f);
    public Vector3 balance = new Vector3(0, .02f, .06f);
    // between the axles, and between the wheels of one
    public float axles = 2.9f, track = 1.64f;
    public float drag = .92f, presses = .55f;
    [Header("wheels and springs")]
    public float round = .3522f;
    // how far a wheel goes up and down from where it stands
    public float up = .085f, down = .10f;
    // springs by how often it would nod on them in a second
    public float nods = 1.75f, damp = .30f, rebound = .48f, roll = 5500;
    public float turns = 38;
    // how much of the engine goes to the front
    public float ahead = .40f;
    [Header("brakes")]
    public float brakes = 20500;
    public float hand = 5200;
    // how well its rubber holds, by the Audi's
    public float grip = 1;
    [Header("the engine")]
    public float idle = 780;
    public float red = 8250, launch = 3400;
    public float newton = 640, weight = .17f;
    // how much of that it gives, along its revs from idling to the red
    public AnimationCurve pulls;
    // the wheel turns once for this many of the engine's, gear by gear; the first is reverse
    public float[] gears = { -3.99f, 5, 3.2f, 2.14f, 1.72f, 1.31f, 1, .82f, .64f };
    public float final = 3.95f, change = .11f;
    // when it changes up with no gas, and down with none and with all of it
    public float upAt = 2350, downAt = 1250, kickAt = 4300;
    // fire in the pipes
    public bool bangs = true;
    [Header("who sits in it")]
    // its number: what the others are told of it by (0 to 15)
    public int kind;
    public int seats = 4;
    // how far from where they are in the Audi: the handle of the front door, where he steps beside the seat, and the seat (the left side's)
    public Vector3 handle, steps, sits;
    // the steering wheel: which way it faces, and how round it is where he holds it
    public Vector3 faces = new Vector3(0, -.371f, .929f);
    public float rim = .172f;
    // a side window goes down this far, and in towards the middle
    public Vector2 pane = new Vector2(.1745f, .4f);
    // brake lights that are the tail lights, burning brighter
    public bool oneLamp;
    [Header("its shape")]
    // half its width and length
    public Vector2 half = new Vector2(.9f, 2.42f);
    // its top as he climbs on it: from the middle outwards, from behind forwards (CarTop.cs); none: the Audi's
    public float[] topOut, top;
    public float topBack;
    // the load space behind: its floor, its lip, how high it is, and half its width; two doors that open together
    public float floor = .24f, lip = -2.24f, roof = .6f, side = .5f;
    public bool twin, walkIn;
    // where the boxes in it lie, in the order they are put in
    public Vector3[] berths;
}
