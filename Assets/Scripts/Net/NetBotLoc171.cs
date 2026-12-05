using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// v1.7.1: recorregut de les pantalles del joc per a trobar textos sense traduir.
//   <exe> -canicaBot locwalk171 -canicaLang 1|2|3 -canicaLocLog <fitxer>      (cada text sense traducció s'apunta al fitxer)
// Només obri pantalles i clica pestanyes: no toca cap ajust (els ajustos es guarden en PlayerPrefs, que són els de l'usuari).
public partial class NetBot
{
    IEnumerator LocClick(string label, float wait = .6f)
    {
        var go = GameObject.Find("Boto " + label);
        if (go == null || !go.activeInHierarchy) { Log("LOC: sense botó «" + label + "»"); yield break; }
        go.GetComponent<Button>().onClick.Invoke();
        yield return new WaitForSecondsRealtime(wait);
    }

    IEnumerator LocWalk171()
    {
        yield return WaitFor(() => Scene == "MainMenu", 30, "menú principal");
        yield return new WaitForSecondsRealtime(1.5f);
        if (failed) yield break;
        Log("LOC: idioma " + Loc.Current + ", " + Loc.Entries + " frases a la taula");
        string tag = "loc-" + (int)Loc.Current + "-";

        yield return LocClick("MULTIJUGADOR", 1.2f);
        yield return Shot(tag + "sales");
        yield return LocClick("INTERNET · PÚBLIQUES"); yield return LocClick("XARXA LOCAL · LAN");
        yield return Shot(tag + "sales-lan");
        yield return LocClick("< TORNAR");

        yield return LocClick("PERSONALITZAR", 1f);
        foreach (var tab in new[] { "CANIQUES", "BARRETS", "ESTELES", "TENDA", "ARMARI" }) yield return LocClick(tab, .5f);
        yield return Shot(tag + "personalitzar");
        yield return LocClick("TORNAR");

        yield return LocClick("ALMANAC", 1f);
        foreach (var tab in new[] { "ARMES", "ENEMICS", "BOSSES", "AMULETS", "BLOCS" })
        {
            yield return LocClick(tab, .7f);
            var card = FindObjectsByType<Button>(FindObjectsSortMode.None).FirstOrDefault(b => b.name.StartsWith("Carta ") && b.gameObject.activeInHierarchy);
            if (card != null) { card.onClick.Invoke(); yield return new WaitForSecondsRealtime(.4f); }
            if (tab == "ARMES") yield return Shot(tag + "almanac");
        }
        foreach (var filter in new[] { "Família", "Tema", "Qualitat" }) { yield return LocClick(filter, .4f); }
        yield return LocClick("TANCAR");

        yield return LocClick("AJUSTOS", 1f);
        foreach (var page in new[] { "PARTIDA", "SO", "PANTALLA", "INTERFÍCIE", "OPCIONS" })
        {
            yield return LocClick(page, .5f);
            if (page == "OPCIONS") yield return Shot(tag + "ajustos");
        }
        yield return LocClick("FET");

        yield return LocClick("CONTROLS", 1f);
        yield return Shot(tag + "controls");
        yield return LocClick("Fet");

        yield return LocClick("NOVETATS", 1f);
        yield return Shot(tag + "novetats");
        yield return LocClick("TANCAR"); yield return LocClick("TORNAR");

        yield return LocClick("JUGAR", 1f);
        yield return Shot(tag + "triar-partida");
        yield return LocClick("JUGAR MAPA GUARDAT", .8f);
        yield return LocClick("TORNAR");
        yield return LocClick("IMPORTAR CODI I JUGAR", .8f);
        yield return LocClick("TORNAR");

        // Editor de mapes
        SceneManager.LoadScene("Creador");
        yield return new WaitForSecondsRealtime(2.5f);
        yield return Shot(tag + "editor");
        foreach (var tool in new[] { "AJUDA", "OBRIR" }) yield return LocClick(tool, .8f);
        yield return Shot(tag + "editor-ajuda");

        // Masmorra: menú de pausa, almanac i botiga
        RunState.Reset(); RunState.Active = true; RunState.Seed = 171;
        SceneManager.LoadScene("Dungeon");
        yield return WaitFor(() => Scene == "Dungeon" && DungeonGenerator.Instance != null, 30, "masmorra");
        yield return new WaitForSecondsRealtime(2.5f);
        yield return Shot(tag + "masmorra");
        var menu = GameObject.Find("Menu");
        if (menu != null && menu.TryGetComponent<Button>(out var pause)) { pause.onClick.Invoke(); yield return new WaitForSecondsRealtime(.8f); yield return Shot(tag + "pausa"); pause.onClick.Invoke(); }
        Log("LOC: recorregut acabat, " + Loc.MissingCount + " textos sense traducció apuntats");
        Pass();
    }
}
