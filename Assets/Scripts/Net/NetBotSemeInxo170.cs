using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

// La skin secreta: xat, amagada fins a tindre-la, avís d'assoliment i animació (part de -canicaBot masmorra170)
public partial class NetBot
{
    // Equipada dins del joc de veritat: es veu, camina cap als dos costats, para i es mostra a PERSONALITZAR
    IEnumerator SemeInxoInGame(int index, SkinFrames frames)
    {
        bool had = PlayerPrefs.HasKey(CosmeticsDatabase.KeySkin);
        int previous = PlayerPrefs.GetInt(CosmeticsDatabase.KeySkin);
        PlayerPrefs.SetInt(CosmeticsDatabase.KeySkin, index);
        // Amb barret i estela: la skin els porta
        bool hadHat = PlayerPrefs.HasKey(CosmeticsDatabase.KeyHat), hadTrail = PlayerPrefs.HasKey(CosmeticsDatabase.KeyTrail);
        int previousHat = PlayerPrefs.GetInt(CosmeticsDatabase.KeyHat), previousTrail = PlayerPrefs.GetInt(CosmeticsDatabase.KeyTrail);
        var cosmetics = CosmeticsDatabase.Instance;
        PlayerPrefs.SetInt(CosmeticsDatabase.KeyHat, System.Array.FindIndex(cosmetics.hats, h => h.name == "Gorra de repartidor"));
        PlayerPrefs.SetInt(CosmeticsDatabase.KeyTrail, System.Array.FindIndex(cosmetics.trails, t => t.name == "Notes de música"));
        yield return LoadDungeon170(153, 1);
        string problem = null;
        if (!failed)
        {
            var player = DungeonGenerator.Instance.player;
            var body = player.GetComponent<SpriteRenderer>();
            Vector3 at = Phase0Origin() + new Vector3(-3f, -1.5f);
            MovePhase0Player(at);
            yield return new WaitForSeconds(2f);
            if (player.GetComponent<SkinAnimator>() == null) problem = "el jugador no porta l'animació";
            else if (body.sprite != frames.idle && body.sprite != frames.blink) problem = "quieta no es veu quieta: " + body.sprite.name;
            else if (player.Find("Barret") == null) problem = "no porta el barret";
            else if (player.GetComponent<TrailParticleEmitter>() == null && player.GetComponent<TrailRenderer>() == null) problem = "no porta l'estela";
            var worn = player.Find("Barret");
            Vector3 hatStill = worn != null ? worn.localPosition : Vector3.zero;
            bool hatMoved = false, hatMirrored = false, hatTurned = false;
            yield return Shot("seme-inxo-quieta");
            foreach (int way in new[] { 1, -1 })
            {
                var seen = new HashSet<Sprite>();
                for (float end = Time.time + 1.1f; Time.time < end && problem == null;)
                {
                    at += Vector3.right * (way * 4f * Time.deltaTime);
                    MovePhase0Player(at);
                    yield return null;
                    seen.Add(body.sprite);
                    if (worn != null) { hatMoved |= Vector3.Distance(worn.localPosition, hatStill) > .05f; hatMirrored |= worn.localScale.x < 0f; }
                }
                int steps = 0;
                foreach (var step in frames.walk) if (seen.Contains(step)) steps++;
                if (problem == null && steps < 6) problem = "caminant només es veuen " + steps + " passos";
                if (problem == null && body.flipX != (way < 0)) problem = "l'espill està al revés cap a " + (way < 0 ? "l'esquerra" : "la dreta");
                yield return Shot(way > 0 ? "seme-inxo-camina-dreta" : "seme-inxo-camina-esquerra");
                bool spun = false, liked = false;
                for (float end = Time.time + 2.2f; Time.time < end;)
                {
                    foreach (var s in frames.spin) spun |= body.sprite == s;
                    if (worn != null) hatTurned |= Mathf.Abs(Mathf.DeltaAngle(worn.localEulerAngles.z, 0f)) > 150f;
                    if (!liked && body.sprite == frames.like[frames.like.Length - 1]) { liked = true; yield return Shot("seme-inxo-like-" + (way > 0 ? "dreta" : "esquerra")); }
                    yield return null;
                }
                if (problem == null && (!spun || !liked)) problem = "en parar no fa volantina i like (" + spun + ", " + liked + ")";
            }
            if (problem == null && (!hatMoved || !hatMirrored || !hatTurned)) problem = "el barret no seguix el cap (mou " + hatMoved + ", espill " + hatMirrored + ", volantina " + hatTurned + ")";
            var menu = CustomizeMenuUI.Create(null);
            menu.Show();
            yield return new WaitForSecondsRealtime(1f);
            yield return Shot("seme-inxo-personalitzar");
            yield return new WaitForSecondsRealtime(2.6f);
            yield return Shot("seme-inxo-personalitzar-like");
            Destroy(menu.gameObject);
        }
        if (had) PlayerPrefs.SetInt(CosmeticsDatabase.KeySkin, previous); else PlayerPrefs.DeleteKey(CosmeticsDatabase.KeySkin);
        if (hadHat) PlayerPrefs.SetInt(CosmeticsDatabase.KeyHat, previousHat); else PlayerPrefs.DeleteKey(CosmeticsDatabase.KeyHat);
        if (hadTrail) PlayerPrefs.SetInt(CosmeticsDatabase.KeyTrail, previousTrail); else PlayerPrefs.DeleteKey(CosmeticsDatabase.KeyTrail);
        PlayerPrefs.Save();
        if (failed) yield break;
        if (problem != null) { Fail("Seme Inxo en joc: " + problem); yield break; }
        Ok("Seme Inxo en joc: quieta, passos als dos costats amb espill, volantina i like, amb barret que seguix el cap i estela");
    }

    IEnumerator SemeInxo170()
    {
        var db = CosmeticsDatabase.Instance;
        int index = -1;
        for (int i = 0; i < db.skins.Length; i++) if (db.skins[i].name == SemeInxoSkin.Name) index = i;
        if (index < 0 || db.skins[index].animation == null) { Fail("falta la skin Seme Inxo o els seus dibuixos"); yield break; }
        var frames = db.skins[index].animation;

        // L'avís del Capvespre encara pot estar en pantalla: els següents fan cua
        yield return WaitUntil170(() => FindFirstObjectByType<AchievementPopup>() == null, AchievementPopup.Duration + 4f, "acaba l'avís anterior");
        if (failed) yield break;

        var key = (string)typeof(CosmeticStore).GetMethod("OwnershipKey", BindingFlags.Static | BindingFlags.NonPublic)
            .Invoke(null, new object[] { CosmeticKind.Skins, index });
        bool had = PlayerPrefs.HasKey(key);
        int previous = PlayerPrefs.GetInt(key);
        PlayerPrefs.DeleteKey(key);
        int popups = AchievementPopup.Shown;
        string problem = null;
        if (!CosmeticStore.IsExclusive(CosmeticKind.Skins, index) || !CosmeticStore.Hidden(CosmeticKind.Skins, index)) problem = "no és secreta";
        else if (CosmeticStore.Buy(CosmeticKind.Skins, index)) problem = "es pot comprar";
        if (problem == null)
        {
            foreach (var no in new[] { "hola", "seme", "inxo seme", "", null }) if (SecretWords.SaysSemeInxo(no)) problem = "s'obri amb «" + no + "»";
            foreach (var yes in new[] { "seme inxo", "SEME INXO", "  Seme   Inxo!!", "va, sémé ínxo ja" }) if (!SecretWords.SaysSemeInxo(yes)) problem = "no s'obri amb «" + yes + "»";
        }
        if (problem == null)
        {
            SecretWords.OnOwnMessage("seme inxo");
            if (!CosmeticStore.Owned(CosmeticKind.Skins, index) || CosmeticStore.Hidden(CosmeticKind.Skins, index)) problem = "el xat no la desbloqueja";
            else if (AchievementPopup.Shown != popups + 1) problem = "no ix l'avís d'assoliment";
            SecretWords.OnOwnMessage("seme inxo");
            if (problem == null && AchievementPopup.Shown != popups + 1) problem = "l'avís es repetix";
        }
        if (problem == null)
        {
            yield return new WaitForSecondsRealtime(.9f);
            yield return Shot("seme-inxo-assoliment");
        }
        if (problem == null) yield return SemeInxoInGame(index, frames);
        if (had) PlayerPrefs.SetInt(key, previous); else PlayerPrefs.DeleteKey(key);
        PlayerPrefs.Save();
        if (failed) yield break;
        if (problem != null) { Fail("Seme Inxo: " + problem); yield break; }
        Ok("Seme Inxo: secreta, no es compra, s'obri pel xat i ix l'avís una vegada");

        // L'animació: quieta, camina a la dreta, para (volantina i like), camina a l'esquerra en espill
        var motion = new SkinMotion();
        const float dt = 1f / 60f;
        if (motion.Step(frames, dt, Vector2.zero) != frames.idle || motion.Mirrored) { Fail("quieta no ha de moure's"); yield break; }
        var walked = new HashSet<Sprite>();
        for (int i = 0; i < 60; i++) walked.Add(motion.Step(frames, dt, i % 3 == 2 ? Vector2.zero : new Vector2(.07f, 0f))); // a salts, com en xarxa
        if (motion.Current != SkinMotion.State.Walk || motion.Mirrored || walked.Count != frames.walk.Length)
        { Fail("caminant a la dreta: " + motion.Current + ", " + walked.Count + " passos"); yield break; }
        var after = new List<Sprite>();
        for (int i = 0; i < 150; i++)
        {
            var shown = motion.Step(frames, dt, Vector2.zero);
            if (after.Count == 0 || after[after.Count - 1] != shown) after.Add(shown);
        }
        int spinAt = after.IndexOf(frames.spin[0]), likeAt = after.IndexOf(frames.like[0]), idleAt = after.LastIndexOf(frames.idle);
        foreach (var f in frames.spin) if (!after.Contains(f)) { Fail("la volantina es salta dibuixos"); yield break; }
        foreach (var f in frames.like) if (!after.Contains(f)) { Fail("el like es salta dibuixos"); yield break; }
        if (spinAt < 0 || likeAt <= spinAt || idleAt <= likeAt || motion.Current != SkinMotion.State.Idle)
        { Fail("en parar ha de fer volantina, like i quedar-se quieta"); yield break; }
        for (int i = 0; i < 20; i++) motion.Step(frames, dt, new Vector2(-.07f, 0f));
        if (!motion.Mirrored) { Fail("cap a l'esquerra no es posa en espill"); yield break; }
        for (int i = 0; i < 20; i++) motion.Step(frames, dt, new Vector2(0f, .07f));
        if (!motion.Mirrored) { Fail("caminant amunt ha de mantindre cap a on mirava"); yield break; }
        motion.Reset();
        for (int i = 0; i < 8; i++) motion.Step(frames, dt, new Vector2(.07f, 0f));
        for (int i = 0; i < 12; i++) motion.Step(frames, dt, Vector2.zero);
        if (motion.Current != SkinMotion.State.Idle) { Fail("una passeta curta no ha de fer volantina"); yield break; }
        Ok("Seme Inxo: 8 passos, espill a l'esquerra, volantina i like en parar");
    }
}
