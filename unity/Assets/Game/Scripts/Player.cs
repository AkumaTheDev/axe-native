using UnityEngine;

public class Player : MonoBehaviour
{
    public Animator anim;
    public Transform axeHead;
    public ParticleSystem chips;
    public Hud hud;
    public FollowCam cam;
    public float walkSpeed = 1.2f, runSpeed = 3.4f, edge = 27;
    public const float HitTime = 13f / 30f, SwingLength = 33f / 30f;
    CharacterController body;
    AudioSource sound;
    AudioClip chop, whoosh;
    float speed, swing = -1, fall;
    bool struck;
    ChopTree target;

    void Start()
    {
        Application.targetFrameRate = 60;
        body = GetComponent<CharacterController>();
        sound = gameObject.AddComponent<AudioSource>();
        chop = Noise(.16f, 34, 190);
        whoosh = Noise(.22f, 14, 0);
    }

    static AudioClip Noise(float length, float decay, float tone)
    {
        const int rate = 22050;
        var d = new float[(int)(rate * length)];
        float low = 0;
        for (int i = 0; i < d.Length; i++)
        {
            float t = i / (float)rate;
            low += (Random.value * 2 - 1 - low) * (tone > 0 ? .35f : .12f);
            d[i] = tone > 0 ? (low * .8f + Mathf.Sin(t * tone * 6.283f) * .6f) * Mathf.Exp(-t * decay)
                            : low * Mathf.Sin(t / length * 3.1416f) * .5f;
        }
        var c = AudioClip.Create("fx", d.Length, 1, rate, false);
        c.SetData(d, 0);
        return c;
    }

    void Update()
    {
        if (swing < 0 && hud.Chop) Begin();
        if (swing >= 0) Swinging();
        Vector2 stick = swing >= 0 ? Vector2.zero : hud.Stick;
        Vector3 dir = Quaternion.Euler(0, cam.Yaw, 0) * new Vector3(stick.x, 0, stick.y);
        float want = stick.magnitude < .1f ? 0 : stick.magnitude < .65f ? walkSpeed : runSpeed;
        speed = Mathf.MoveTowards(speed, want, Time.deltaTime * 9);
        if (want > 0)
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(dir), 620 * Time.deltaTime);
        fall = body.isGrounded ? -1 : fall - 9.8f * Time.deltaTime;
        body.Move((transform.forward * speed + Vector3.up * fall) * Time.deltaTime);
        Vector3 p = transform.position, flat = new Vector3(p.x, 0, p.z);
        if (flat.magnitude > edge)
        {
            flat = flat.normalized * edge;
            body.Move(new Vector3(flat.x - p.x, 0, flat.z - p.z));
        }
        anim.SetFloat("speed", speed);
    }

    void Begin()
    {
        swing = 0;
        struck = false;
        speed = 0;
        target = ChopTree.Nearest(transform.position, transform.forward, 1.75f);
        anim.CrossFadeInFixedTime("Swing", .06f, 0, 0);
        sound.PlayOneShot(whoosh, .5f);
    }

    void Swinging()
    {
        swing += Time.deltaTime;
        if (target && !struck)
        {
            Vector3 to = target.transform.position - transform.position;
            to.y = 0;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(to), 500 * Time.deltaTime);
        }
        if (!struck && swing >= HitTime)
        {
            struck = true;
            if (target)
            {
                sound.PlayOneShot(chop);
                chips.transform.position = axeHead.position;
                chips.transform.rotation = Quaternion.LookRotation(transform.position - target.transform.position + Vector3.up * .8f);
                chips.Emit(22);
                cam.Shake(.05f);
                if (target.Hit(transform.position)) hud.wood++;
            }
        }
        if (swing >= SwingLength) swing = -1;
    }
}
