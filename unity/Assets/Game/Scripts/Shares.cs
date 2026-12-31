using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using UnityEngine.LowLevel;
using UnityEngine.PlayerLoop;

// Which part of the game takes how long in a picture, on the phone itself: only while Speed.cs writes. It looks at the clock between the
// large steps Unity goes through for every picture, and between those pieces of our own that ask for it.
public static class Shares
{
    static readonly double Tick = 1000.0 / Stopwatch.Frequency;
    static readonly Dictionary<string, long> took = new Dictionary<string, long>();
    static bool on;
    static long at;
    static string now;

    // from here on the time is this one's
    static void Next(string what)
    {
        long t = Stopwatch.GetTimestamp();
        if (now != null) { took.TryGetValue(now, out long had); took[now] = had + t - at; }
        now = what; at = t;
    }
    public static long Clock => on ? Stopwatch.GetTimestamp() : 0;
    // (within a step: it is told besides)
    public static void Add(string what, long since) { if (!on) return; took.TryGetValue(what, out long had); took[what] = had + Stopwatch.GetTimestamp() - since; }

    struct Mark { }
    public static void Begin()
    {
        if (on) return;
        on = true;
        var loop = UnityEngine.LowLevel.PlayerLoop.GetCurrentPlayerLoop();
        for (int i = 0; i < loop.subSystemList.Length; i++)
        {
            ref var step = ref loop.subSystemList[i];
            string name = step.type == typeof(Initialization) || step.type == typeof(EarlyUpdate) ? "early" : step.type == typeof(FixedUpdate) ? "steps" : step.type == typeof(PreUpdate) ? "early" : step.type == typeof(Update) ? "update"
                : step.type == typeof(PreLateUpdate) ? "late" : step.type == typeof(PostLateUpdate) ? "draw" : "rest";
            var all = new List<PlayerLoopSystem>(step.subSystemList ?? new PlayerLoopSystem[0]);
            all.Insert(0, new PlayerLoopSystem { type = typeof(Mark), updateDelegate = () => Next(name) });
            step.subSystemList = all.ToArray();
        }
        UnityEngine.LowLevel.PlayerLoop.SetPlayerLoop(loop);
    }

    // so many ms in each picture since the last time
    public static void Tell(StringBuilder into, int pictures)
    {
        if (!on || pictures < 1) return;
        into.Append(" | each");
        foreach (var p in took) into.Append($" {p.Key} {p.Value * Tick / pictures:0.0}");
        took.Clear();
    }
}
