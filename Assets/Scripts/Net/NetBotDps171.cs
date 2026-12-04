using System.Collections;
using System.Linq;
using UnityEngine;

// Taula de mal per segon de totes les armes en PvP (v1.7.1):  -canicaBot dps170 -batchmode  (surt pel log)
public partial class NetBot
{
    IEnumerator Dps170()
    {
        yield return null;
        var catalog = Resources.Load<NetContentCatalog>("NetContent");
        Log("DPS arma | mal PvP/impacte | bales | cooldown s | escala | DPS nominal | s per a matar (100)");
        foreach (var w in catalog.weapons.Where(w => w != null).OrderBy(w => w.weaponName))
        {
            int hit = PvpMatch.WeaponPvpDamage(w.name, w.name == "ArcLlum" ? PvpMatch.ArcFullCharge : w.damage); // l'Arc, a càrrega total
            if (hit == 0) hit = PvpMatch.ScaleDamage(w.damage);
            float scale = PvpMatch.WeaponTimeScale(w.name);
            float cooldown = Mathf.Max(.05f, w.cooldown) * scale;
            int pellets = Mathf.Max(1, w.pellets);
            float dps = hit * pellets / cooldown;
            Log($"DPS {w.weaponName,-18} | {hit,3} | x{pellets} | {w.cooldown:0.00} | x{scale:0.0} | {dps,6:0.0} | {(dps > 0 ? 100f / dps : 0f):0.0} · {w.special} melee={w.melee} dany={w.damage}");
        }
        Pass();
    }
}
