using System;
using System.Linq;
using UnityEngine;

// One of each to copy for somebody else: his body made from the player's own, a car and a tiger. They lie switched off in the game.
static partial class Build
{
    static void Crowd(Player pl, Body body)
    {
        var p = UnityEngine.Object.Instantiate(pl.gameObject);
        p.name = "Guest";
        var b = p.GetComponent<Body>();
        var g = p.AddComponent<Guest>();
        g.model = b.model; g.axe = b.axe; g.guns = b.guns; g.blobs = b.blobs; g.jet = b.jet; g.skin = b.skin;
        g.clothes = p.GetComponent<Wardrobe>(); g.clothes.guest = true;
        g.alive = b.model.GetComponent<Alive>();
        g.jet.guest = true;
        foreach (var c in p.GetComponents<Component>()) if (!(c is Transform || c is Guest || c is Wardrobe)) UnityEngine.Object.DestroyImmediate(c);
        if (p.GetComponents<Component>().Length != 3) throw new Exception("the guest still has " + string.Join(", ", p.GetComponents<Component>().Select(c => c.GetType().Name)));
        foreach (Transform t in p.transform.Cast<Transform>().ToArray())
            if (t != g.model && t != g.jet.transform && !g.guns.Contains(t) && !g.blobs.Contains(t)) { Debug.Log("AXE guest: without " + t.name); UnityEngine.Object.DestroyImmediate(t.gameObject); }
        g.spark = new GameObject("Spark", typeof(MeshFilter), typeof(MeshRenderer)).transform;
        g.spark.SetParent(p.transform, false);
        g.spark.GetComponent<MeshRenderer>().sharedMaterial = Mat("dots");
        g.hull = new GameObject("Hull", typeof(CapsuleCollider)).GetComponent<CapsuleCollider>();
        g.hull.transform.SetParent(p.transform, false);
        g.hull.isTrigger = true; g.hull.radius = .3f; g.hull.height = 1.5f;
        g.axe.gameObject.SetActive(true);
        g.axe.GetComponent<Renderer>().enabled = true;
        Layer(p, 2);
        p.SetActive(false);

        var on = new GameObject("Online", typeof(Online)).GetComponent<Online>();
        on.player = pl; on.wardrobe = pl.GetComponent<Wardrobe>(); on.guestLike = g;
        on.carsLike = pl.cars.Select(c => { var l = UnityEngine.Object.Instantiate(c); l.name = $"{c.sheet.name} to copy"; l.gameObject.SetActive(false); return l; }).ToArray();
        on.tigerLike = UnityEngine.Object.Instantiate(pl.tiger); on.tigerLike.name = "Tiger to copy"; on.tigerLike.gameObject.SetActive(false);
        Debug.Log($"AXE guest: {p.GetComponentsInChildren<Renderer>(true).Length} pieces");
    }
}
