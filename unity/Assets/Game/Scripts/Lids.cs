using UnityEngine;

// The three people blink as the player does (Alive.cs, the original Axe game's timing). Their eyes are part of their painted skin, so a
// second picture has them shut (blender/shut.py). Each in their own time; whoever is down does not.
[RequireComponent(typeof(Person))]
public class Lids : MonoBehaviour
{
    public Texture2D shut;
    const float Close = .08f, Hold = .05f, Open = .12f;
    Person mine;
    Person person => mine ? mine : mine = GetComponent<Person>();
    MaterialPropertyBlock look;
    float timer, blink = -1;
    static readonly int Picture = Shader.PropertyToID("_MainTex");
    public bool Shut { get; private set; }

    void Awake() { timer = .5f + Random.value * 4.5f; }
    void Update() { Tick(Time.deltaTime); }

    public void Tick(float dt)
    {
        if (person.Down) { blink = -1; Set(false); return; }
        if (blink < 0)
        {
            timer -= dt;
            if (timer <= 0) blink = 0;
            return;
        }
        blink += dt;
        Set(blink > Close * .5f && blink < Close + Hold + Open * .5f);
        if (blink > Close + Hold + Open) { blink = -1; timer = 2.5f + Random.value * 4; }
    }

    // only the picture changes: what else is set for this person (how far they have faded) stays
    public void Set(bool on)
    {
        if (on == Shut) return;
        Shut = on;
        look ??= new MaterialPropertyBlock();
        person.skin.GetPropertyBlock(look);
        look.SetTexture(Picture, on ? shut : person.skin.sharedMaterial.mainTexture);
        person.skin.SetPropertyBlock(look);
    }
}
