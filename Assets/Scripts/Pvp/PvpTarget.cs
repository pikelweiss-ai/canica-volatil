using UnityEngine;

// v1.7: diana PvP. Porta un EnemyHealth perquè TOTES les armes (bales, cos a cos, explosions, mines,
// torreta...) la puguen colpejar sense tocar-les una per una. El dany el decidix l'amfitrió.
public class PvpNexusBody : MonoBehaviour
{
    public PvpTarget target; // null si és el nexe del teu equip: llavors sí que para les bales
}

public class PvpTarget : MonoBehaviour
{
    public int id; // > 0: jugador · -1 / -2: nexe blau / roig

    // v1.7.1: sense partida PvP, la diana també val al PVP lliure del mapa lliure
    public bool Targetable => PvpMatch.Instance != null ? PvpMatch.Instance.CanBeHit(id) : FreePvp.CanHit(id);

    public void Hit(int weaponDamage, ProjectileEffect effect, int pvpDamage)
    {
        if (!Targetable) return;
        if (PvpMatch.Instance == null) FreePvp.LocalHit(id, weaponDamage, pvpDamage, transform.position);
        else PvpMatch.Instance.LocalHit(id, weaponDamage, effect, pvpDamage);
    }

    public static PvpTarget Create(Transform parent, int id, float radius)
    {
        var go = new GameObject("Diana PvP");
        go.transform.SetParent(parent, false);
        var body = go.AddComponent<Rigidbody2D>(); body.bodyType = RigidbodyType2D.Kinematic;
        var hitbox = go.AddComponent<CircleCollider2D>(); hitbox.isTrigger = true;
        float scale = Mathf.Max(.01f, Mathf.Abs(parent.lossyScale.x));
        hitbox.radius = radius / scale;
        var target = go.AddComponent<PvpTarget>(); target.id = id;
        var health = go.AddComponent<EnemyHealth>();
        health.netProxy = true; health.arenaPart = true; health.pvp = target;
        health.maxHealth = health.currentHealth = 9999;
        return target;
    }
}
