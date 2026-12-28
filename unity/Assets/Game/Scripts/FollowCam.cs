using UnityEngine;

public class FollowCam : MonoBehaviour
{
    public Transform target;
    public Hud hud;
    public float distance = 3.4f, height = 1.15f;
    public float Yaw { get; private set; }
    float pitch = 9, shake, near = 3.4f;
    Vector3 focus;

    void Start() { Yaw = target.eulerAngles.y; focus = target.position + Vector3.up * height; }
    public void Shake(float amount) { shake = amount; }

    void LateUpdate()
    {
        Vector2 look = hud.Look;
        Yaw += look.x * .22f;
        pitch = Mathf.Clamp(pitch - look.y * .14f, -8, 48);
        focus = Vector3.Lerp(focus, target.position + Vector3.up * height, 1 - Mathf.Exp(-12 * Time.deltaTime));
        Vector3 back = Quaternion.Euler(pitch, Yaw, 0) * Vector3.back;
        float free = Physics.SphereCast(focus, .18f, back, out RaycastHit h, distance, ~(1 << 2)) ? Mathf.Max(.9f, h.distance) : distance;
        near = free < near ? free : Mathf.MoveTowards(near, free, 3 * Time.deltaTime);
        shake = Mathf.MoveTowards(shake, 0, Time.deltaTime * .25f);
        transform.position = focus + back * near + Random.insideUnitSphere * shake;
        transform.rotation = Quaternion.LookRotation(focus - transform.position);
    }
}
