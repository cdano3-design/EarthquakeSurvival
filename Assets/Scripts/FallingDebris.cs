using UnityEngine;

/// <summary>Chunk of ceiling/debris that falls during the earthquake.</summary>
public class FallingDebris : MonoBehaviour
{
    public float landY = 0.15f;
    public System.Action<FallingDebris> onLand;

    float v;
    Vector3 spin;

    void Start()
    {
        spin = Random.insideUnitSphere * 220f;
    }

    void Update()
    {
        v += 14f * Time.deltaTime;
        Vector3 p = transform.position;
        p.y -= v * Time.deltaTime;
        transform.Rotate(spin * Time.deltaTime);
        if (p.y <= landY)
        {
            p.y = landY;
            transform.position = p;
            if (onLand != null) onLand(this);
            Destroy(this);
            return;
        }
        transform.position = p;
    }
}
