using UnityEngine;

// v1.7: les parts d'un barret que pengen (les trenes) es balancegen: en caminar es queden arrere
// i en parar fan un parell de vaivens, com un pèndol amb un moll.
public struct SwaySpring
{
    public const float DegreesPerSpeed = 5f, MaxAngle = 22f, Stiffness = 90f, Damping = 7f;
    public float angle, speed;

    // velocityX: unitats per segon cap a la dreta
    public float Step(float velocityX, float dt)
    {
        dt = Mathf.Min(dt, 1f / 30f);
        if (dt <= 0f) return angle;
        // En un pèndol, un angle positiu porta la punta cap a la dreta; si camines a la dreta, la punta va arrere
        float wanted = Mathf.Clamp(-velocityX * DegreesPerSpeed, -MaxAngle, MaxAngle);
        speed += (wanted - angle) * Stiffness * dt;
        speed *= Mathf.Exp(-Damping * dt);
        angle = Mathf.Clamp(angle + speed * dt, -MaxAngle * 1.4f, MaxAngle * 1.4f);
        return angle;
    }
}

public class HatSway : MonoBehaviour
{
    SpriteRenderer hat;
    SpriteRenderer[] parts;
    Transform owner;
    float lastX, velocity;
    SwaySpring spring;
    public float Angle => spring.angle;

    public static void Attach(SpriteRenderer hat, Transform owner, CosmeticsDatabase.Hat definition)
    {
        var sway = hat.gameObject.AddComponent<HatSway>();
        sway.hat = hat; sway.owner = owner; sway.lastX = owner.position.x;
        var full = definition.sprite.rect.size;
        sway.parts = new SpriteRenderer[definition.danglers.Length];
        for (int i = 0; i < definition.danglers.Length; i++)
        {
            var dangler = definition.danglers[i];
            var go = new GameObject("Penjoll del barret");
            go.transform.SetParent(hat.transform, false);
            // El punt per on penja, en les unitats del barret (el seu centre és el 0,0)
            go.transform.localPosition = new Vector3((dangler.pivot.x - full.x * .5f) / 16f, (full.y * .5f - dangler.pivot.y) / 16f, 0f);
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = dangler.sprite;
            renderer.sortingLayerID = hat.sortingLayerID;
            renderer.sharedMaterial = hat.sharedMaterial;
            sway.parts[i] = renderer;
        }
    }

    void LateUpdate()
    {
        if (Time.deltaTime <= 0f) return;
        float x = owner.position.x;
        float raw = Mathf.Clamp((x - lastX) / Time.deltaTime, -9f, 9f); // un teletransport no les fa volar
        lastX = x;
        velocity = Mathf.Lerp(velocity, raw, 1f - Mathf.Exp(-14f * Time.deltaTime));
        float angle = spring.Step(velocity, Time.deltaTime);
        float side = hat.transform.localScale.x < 0f ? -1f : 1f; // en espill el gir es veuria al revés
        for (int i = 0; i < parts.Length; i++)
        {
            parts[i].transform.localRotation = Quaternion.Euler(0f, 0f, side * angle * (i == 0 ? 1f : .86f)); // no van del tot iguals
            parts[i].sortingOrder = hat.sortingOrder;
            parts[i].enabled = hat.enabled;
        }
    }
}
