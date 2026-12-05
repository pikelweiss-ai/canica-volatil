using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Novetats de cada versió. S'obrin amb el botó NOVETATS del menú principal.
// Per a una versió nova: afig un bloc a dalt de tot de Entries (el més nou primer) i canvia GameVersion.
public static class Changelog
{
    public class Entry { public string version; public string title; public string[] lines; }

    public static readonly Entry[] Entries =
    {
        new Entry
        {
            version = "Alpha v1.7.1", title = "1 contra 1 i battle royale millor",
            lines = new[]
            {
                "MODE NOU: 1 CONTRA 1",
                "Duel al millor de 3 rondes. Abans de la ronda 1 hi ha una PREPARACIÓ dins de la partida, amb un menú com el del Creatiu: l'amfitrió tria les armes (de 1 a 4) i si hi ha loot a terra, i l'altre jugador en pot suggerir. També contra un bot. Versió primerenca.",
                "BATTLE ROYALE",
                "La zona torna a ser un sol cercle cap al centre, però es tanca més de pressa (180 s). Les llegendàries tornen a com eren a la 1.7: UNA al mig del mapa i la resta de cofres d'altres qualitats. Al morir, els amulets cauen al terra. L'escut de mirall para els colps dels rivals. La 2a i la 3a posició també donen monedes.",
                "AMULETS",
                "Quan un amulet fa efecte, ara t'ho diu amb text, icona i so. La descripció avisa si és SEMPRE o QUAN PASSA. Un jugador mort ja no els pot tirar. El Llibre prohibit funciona. La Ploma de fènix es nota en reviure i es gasta (desapareix de la ranura). En línia, quan els amulets canvien el mal d'un colp d'un client (Pedra afiladora, Cor de dragó, Llibre prohibit...), el client veu un número daurat amb el mal real. El panell «Amulets de l'equip» ja no tapa el marcador de la sala. Al mapa lliure, el panell Creatiu té una pestanya AMULETS: clica per posar-te'l o llevar-te'l (3 ranures), també en línia si l'amfitrió et dona el Creatiu. PVP LLIURE: en una sala del mapa lliure, l'amfitrió pot activar al panell Creatiu el botó PVP perquè els jugadors es facen mal entre ells (un cor cada 20 punts de mal del PvP), sense rondes ni puntuació.",
                "ARMES I TORRETA",
                "Llançaflames, Minigun i Sniper es diferencien més en PvP. L'SMG fa 4 de mal per impacte i el Llançamines 15 per explosió en PvP (abans anaven massa forts). Sniper fa 50 i l'Arc de llum carregat 40 (a la masmorra 7), però en PvP van un 40 % més lents (recàrrega i càrrega). Minigun 3 per bala, Llançaflames 2 per impacte (el mateix DPS), Ballesta de cristall 7 per bala i més lenta (també a la masmorra) i Vareta màgica 5. L'escut dels rivals es veu com una barra groga davall la vida. El Rebotador fa el doble si la bola ha rebotat. El Llançaflames té més combustible (450). La torreta té menys abast i dura 25 s en PvP, la pots trencar i no dispara al seu amo.",
                "COFRES VERDS",
                "Ara hi ha cofres VERDS per al loot verd (AK-47, Espasa de vidre i Shurikens). Ixen a la masmorra entre els cofres comuns, es poden posar a l'editor de mapes i al Creatiu, i el cofre comú ja només dona armes comunes. La Moneda de la sort puja una qualitat (comú, verd, rar, èpic, llegendari). L'AK-47 dispara un poc més lenta. Als mapes de PvP, uns quants cofres grisos ara són verds. L'aim de les armes es talla a la primera paret (com al Brawl Stars) i ja no es veu al darrere.",
                "VIDA EN PVP",
                "Quan reps mal, la teua barra de vida parpelleja en roig i es sacseja un poc.",
                "TORRETA EN PVP",
                "El canó de la torreta gira cap al rival més prop dins de l'abast, i tots els jugadors ho veuen. La torreta dispara a qualsevol rival dins de l'abast, es moga o no.",
                "RETOCS DE PVP",
                "La zona del battle royale es tanca ben centrada en tots els mapes. A AJUSTOS > OPCIONS pots regular quant parpelleja i es sacseja la barra de vida quan et peguen (per defecte, la meitat que abans). La vida ja no ix per damunt del menú de pausa. S'han tret obstacles que molestaven en alguns mapes (cactus, caixes, pedres, carretons i setos).",
                "IDIOMES",
                "Tot el joc està traduït al castellà, l'anglés i l'hebreu: menús, armes, enemics, mapes, blocs, editor i novetats. L'hebreu encara l'ha de revisar un parlant natiu.",
                "MAPES NOUS",
                "Nous mapes de battle royale, 1 contra 1, nexe i bandera. Al lobby, MAPA CREAT et deixa triar un dels teus mapes del Creador.",
                "BARRETS",
                "Barret nou: la Kippà, de vellut blau amb vora de plata i estrelles (qualitat rara).",
                "ARREGLOS",
                "Els fantasmes en fase no es poden colpejar. El menú d'Escape ja no es queda invisible després de morir i reviure. Si una botiga no et pot vendre, t'ho diu. Els bosses no es repetixen fins que han eixit tots els possibles de cada tema. El Professor Infernal només fa mal als pupitres marcats. La pantalla de mort té dany rebut, vida recuperada i cures consumides. La Vareta curativa cura tots els companys del tret i no ix en solitari. Si ixes d'una partida PvP deixes el botí. El títol de la finestra diu «Canica Volàtil Alpha v1.7.1»."
            }
        },
        new Entry
        {
            version = "Alpha v1.7", title = "PvP, menú nou i més",
            lines = new[]
            {
                "MODES PVP",
                "Battle royale, destruir el nexe i atrapa la bandera, amb 100 de vida, bots, botigues i 10 mapes per mode.",
                "Tries on veus la teua vida, i els potenciadors actius ixen amb la icona i una barra de temps.",
                "ONLINE",
                "Es pot entrar a una partida començada si l'amfitrió ho autoritza. Entres mort i apareixes en netejar la sala; cada jugador nou deixa un cofre al pis següent.",
                "MASMORRA",
                "La clau del boss està dins d'un cofre. Les emboscades tanquen les portes en entrar-hi. Els amulets es poden tirar i un company els pot arreplegar.",
                "ARMES I CURES",
                "El Disc de cometa ara és el Rebotador. La Vareta màgica persegueix els enemics, i als modes PvP els rivals que veu. El Matcha i el Lean són només dels modes PvP.",
                "COSMÈTICS",
                "Barrets, esteles i caniques amb aura noves. Hi ha skins secretes per a qui les descobrisca...",
                "ENEMICS I COMBAT",
                "La torreta té 5 cors i ja no caduca. Els fantasmes travessen parets. L'Escut-guerrer és més gran i les bales poden trencar els escuts.",
                "CREADOR, MENÚ I IDIOMES",
                "Creador refet. Menú principal i icona nous. Castellà, anglés i hebreu (en proves).",
                "ALTRES",
                "Els dibuixos grans ja no es veuen enormes a terra i les ombres no cauen al buit."
            }
        },
        new Entry
        {
            version = "Alpha v1.6.1", title = "Online i mapes creats",
            lines = new[]
            {
                "ONLINE",
                "La connexió pot provar primer una ruta directa amb UPnP i usar el túnel com a alternativa.",
                "MAPES PROPIS",
                "L'amfitrió pot obrir una sala amb un mapa guardat i compartir-lo amb els altres jugadors.",
                "AMULETS",
                "Prem X en la tria per a conservar els amulets que ja portes.",
                "COMBAT I CONTROLS",
                "Millores de sincronització de mines, escut, controls Android i altres correccions de joc."
            }
        },
        new Entry
        {
            version = "Alpha v1.6.0", title = "Creador de mapes",
            lines = new[]
            {
                "CREADOR DE MAPES",
                "Dibuixa mapes amb el catàleg complet de blocs: pinta, esborra, ompli, rectangle, línia, rota i volteja les peces, amb tres capes i desfer/refer.",
                "Kits Castell, Casa i Supermercat, copiar/enganxar i NETEJAR ZONA, que esborra tot el que hi haja dins d'una zona.",
                "Col·loca punt inicial, enemics, cofres, mercader i portal final; es veuen amb els marcadors J, E, C, F i M. La guia és al botó AJUDA (F1).",
                "Prova el mapa a la masmorra real i torna a l'editor amb el botó de la porta. El selector té JUGAR MAPA GUARDAT, amb paperera.",
                "Comparteix-lo com a fitxer (amb selector de carpetes) o codi CVM1. La partida online amb mapes creats queda prevista per a la v1.7."
            }
        },
        new Entry
        {
            version = "Alpha v1.5.0", title = "Huit bosses, claus i amulets",
            lines = new[]
            {
                "MASMORRA",
                "Huit bosses nous amb dos fases i atacs propis. Els microbosses apareixen des del pis 2, també a la Neu.",
                "Busca la clau en una altra sala i du-la fins a la porta marcada al radar.",
                "AMULETS I BOTIGA",
                "Setze amulets, tres ranures i una tria al final de cada pis. El mercader també en ven a la sala Botiga.",
                "La tenda de Personalitzar ven caniques, barrets i esteles amb les monedes que tens guardades.",
                "ALMANAC I SELECTOR",
                "Previsualitzacions animades, filtres i fitxes per als amulets i els 626 blocs. La targeta Creador mostra Pròximament.",
                "ONLINE",
                "El Talp mostra l’ombra i el Mímic continua disfressat de cofre fins que es desperta. Protocol 24."
            }
        },
        new Entry
        {
            version = "Alpha v1.4.2", title = "Teranyines que frenen",
            lines = new[]
            {
                "BARRETS",
                "Barret nou: la Kippà, de vellut blau amb vora de plata i estrelles (qualitat rara).",
                "ARREGLOS",
                "Les teranyines dels racons de les sales ara frenen molt qui les xafa i es poden trencar a colps o amb trets.",
            }
        },
        new Entry
        {
            version = "Alpha v1.4.1", title = "Més enemics, botiga i Almanac",
            lines = new[]
            {
                "ENEMICS",
                "Sis enemics nous: Salamandra, Llimac àcid, Escorpí, Llop de neu (en manada), Bombardier i Torreta antiga.",
                "Quatre microbosses amb barra de vida: Escarabat Daurat, Ull Flotant, Granota Gegant i Mag de Cendra (des del pis 3).",
                "BOTIGA",
                "A la sala de tresor, un mercader amb taulell i una màquina expenedora. Gasta les monedes de la partida (E per a obrir).",
                "PERSONALITZAR I ALMANAC",
                "Pantalla Personalitzar nova: pista per a veure l'estela en moviment i quadrícula de canigues, barrets i esteles.",
                "Almanac nou al menú: totes les armes i els enemics que vas trobant.",
                "ARMES",
                "SMG: -10 % de cadència, -10 % d'abast i V un 10 % més oberta. Projector de polsos: +10 % de cadència.",
                "Martell orbital: recarrega un 15 % més lent que abans. Ganxo d'abordatge: ara és èpic i amplia el camp de vista un 20 %.",
                "Arc de llum: mateixa càmera que el Làser. Bàcul de torreta: carrega també guardat, amb barra a la hotbar i l'aim acaba on cau.",
                "Llançamines: 3 càrregues que es recuperen en 1,5 s. Vareta curativa: només ix en cooperatiu, i recarrega més lenta.",
                "ARREGLOS I OPCIONS",
                "La mira queda sempre davall de la canica, el barret i l'arma. Els noms llargs de la hotbar ja no tapen l'arma.",
                "Opció «Seguiment suau de càmera». Sales amb cofre ixen marrons al mapa. Tirs fantasma del Talp arreglats.",
                "Gel: ara és més rar, des del pis 3 i amb rajoles de gel. Mode Creatiu: botó per a treure cofres i la roda ja no canvia l'arma.",
                "MASMORRES MÉS GUAPES",
                "Cada tema té terra, parets i objectes propis: flors i troncs al bosc, cactus al desert, ametistes i bolets que brillen a la cova de cristall...",
                "Escut de mirall: un sol escut més gran, barra d'energia de 5 s i 3 de mal per segon a qui entra a l'àrea. Rei de Gel: invoca subdits de gel i les seues boles et ralentixen, amb tres patrons nous. Els bosses ja no s'encallen als blocs.",
                "Reina Aranya: sense dash; llança teranyines que et frenen molt i es poden trencar a colps. Terra i parets amb estil alternatiu a cada partida, teranyines als racons i nenúfars només sobre l'aigua.",
                "Bosses: +20 de vida i deixen cures en lloc d'un cofre. Shuriken passa a qualitat verda. A l'Almanac, les verdes van entre les grises i les blaves, i el Creatiu ja no hi apunta res.",
            }
        },
        new Entry
        {
            version = "Alpha v1.4.0", title = "Menú nou i masmorres més variades",
            lines = new[]
            {
                "MENÚ",
                "Fons del portal, logo i botons nous. L'historial s'obri amb NOVETATS.",
                "MASMORRES",
                "Sales amb formes noves, rutes alternatives, emboscades i sales secretes.",
                "Arenes amb tres onades, cobertura i un cofre rar o millor.",
                "Foscor, gel i flames segons la sala. Les portes s'animen en acostar-t'hi.",
                "COMBAT",
                "Sis enemics nous: Mímic, Sanador, Escut-guerrer, Talp, Franctirador i Banshee.",
                "Sons nous per als enemics. El Llançaflames es queda a la barra quan es buida.",
            }
        },
        new Entry
        {
            version = "Alpha v1.3.2", title = "Sprites propis i menú amb novetats",
            lines = new[]
            {
                "MENÚ",
                "El menú principal mostra les novetats al costat dels botons.",
                "ARMES",
                "La torreta té cúpula i un canó que gira cap a l'enemic.",
                "Les mines tenen sprite propi i una llum que parpelleja quan s'armen.",
                "El Ganxo d'abordatge llança un harpó que arriba fins a l'objectiu.",
                "La Vareta curativa dispara una bola verda amb una creu, diferent de la Vareta normal.",
                "BARRETS",
                "Barret nou: la Kippà, de vellut blau amb vora de plata i estrelles (qualitat rara).",
                "ARREGLOS",
                "Barret de Cuiner: ja no falta un píxel a la vora.",
            }
        },
        new Entry
        {
            version = "Alpha v1.3.1", title = "Sis armes noves, bosses nous i cofres que milloren",
            lines = new[]
            {
                "ARMES NOVES",
                "Bàcul de torreta (rar): deixa una torreta que dispara sola durant 9 s.",
                "Llançamines (rar): deixa fins a 3 mines que exploten quan s'hi acosta un enemic.",
                "Arc de llum (èpic): mantín el clic per carregar; més càrrega, més mal, i travessa enemics.",
                "Escut de mirall (èpic): mantín el clic per parar i reflectir les bales; també copeja.",
                "Vareta curativa (rar): en cooperatiu, cura el company ferit que apuntes.",
                "Ganxo d'abordatge (comú): estira un enemic cap a tu, o et llança cap a una paret.",
                "MASMORRA",
                "Enemics nous: Gàrgola (tira en ventall), Cranc (resistent) i Fantasma de gel (es teletransporta).",
                "Bosses nous: Reina Aranya (Bosc i Cripta) i Rei de Gel (Neu).",
                "Els cofres milloren amb els pisos: al pis 1 no hi ha armes èpiques ni llegendàries.",
                "En cooperatiu, la sala inicial té un cofre comú per a cada jugador.",
                "ESTÈTICA",
                "Barrets nous: Mag, Cuiner, Orelles de gat, Cowboy i Antenes. El barret de Pirata és nou.",
                "Esteles noves: Cors, Flamarada, Floc de neu, Diamants, Fulles i Estrelles de colors.",
                "OPCIONS",
                "Nova pestanya OPCIONS als Ajustos: cura intel·ligent (sí/no), números de dany, aim amb rebots i tremolor de càmera.",
                "ONLINE",
                "Protocol 16: cal la v1.3.1 per a jugar amb altres jugadors.",
            }
        },
        new Entry
        {
            version = "Alpha v1.3.0", title = "Cooldown de sempre i més personalitat a les armes",
            lines = new[]
            {
                "COOLDOWN",
                "Torna el cooldown de sempre: les armes guardades NO es recuperen, només les de cos a cos (i l'escalfament de la Minigun).",
                "Canviar d'arma ja no fa esperar.",
                "ARMES",
                "Ballesta de cristall: alenteix un 20 % durant 1,5 s.",
                "Disc de cometa: no allunya la càmera, l'aim ensenya tots els rebots (com el Rico) i cada rebot allarga el recorregut un 15 %.",
                "Espasa de vidre: ara és de qualitat verda; si colpeges, +15 % de velocitat durant 1 s (es renova, no s'acumula).",
                "Làser: torna a travessar tots els enemics, amb menys zoom i menys cadència.",
                "Llançaflames: un 10 % menys de cadència.",
                "Llança de tempesta: el rang i el colp són una línia recta, no una V.",
                "Minigun: menys abast, un poc menys de cadència i no pots tornar a disparar fins que l'escalfament torna al principi.",
                "Projector de polsos: un poc més d'abast, sense tocar la càmera.",
                "Sniper: un poc menys de zoom.",
                "Vareta màgica: un 15 % menys de cadència.",
                "Martell orbital: 5 de dany.",
                "ONLINE",
                "Protocol 15: cal la v1.3.0 per a jugar amb altres jugadors.",
            }
        },
        new Entry
        {
            version = "Alpha v1.2.1", title = "Balanç, arreglos i cares noves",
            lines = new[]
            {
                "ARMES",
                "Sniper: 8 de dany, recarrega més lent i la càmera s'allunya menys.",
                "Làser: 3 de dany i només travessa 2 enemics.",
                "Vareta d'espores: ja no és teledirigida; tira 3 boles més ràpides.",
                "Espasa de vidre: 4 de dany, colp en V més estret i l'aim ensenya la V.",
                "Llança de tempesta: menys abast, dash més curt i només pega a 3 enemics.",
                "Ballesta de cristall: dispara més ràpid. Vareta: ja no allunya la càmera.",
                "Disc de cometa: arriba més lluny i fa +1 de dany a cada rebot.",
                "Projector de polsos: 3 de dany i cada salt de la cadena fa 2.",
                "Martell orbital: pega per damunt de les parets.",
                "Cooldown: les armes guardades també es recuperen, però canviar d'arma fa esperar un poc.",
                "BARRETS",
                "Barret nou: la Kippà, de vellut blau amb vora de plata i estrelles (qualitat rara).",
                "ARREGLOS",
                "Les armes cos a cos ja trenquen caixes i barrils.",
                "Les caixes ja no es posen una damunt de l'altra.",
                "Els enemics et veuen i et disparen per damunt de l'aigua.",
                "Els ítems d'un cofre cauen al voltant de qui l'obri, també en cooperatiu.",
                "Una sala s'activa també si algú està als raconets.",
                "El cofre del boss no apareix damunt d'un jugador.",
                "Dues cures iguals s'ajunten en arrossegar-ne una damunt de l'altra.",
                "Clic dret: cura intel·ligent, tria sola la cura que millor encaixa amb la vida que et falta.",
                "Les armes amb trets limitats (Llançaflames) només es trenquen a la masmorra.",
                "MÉS",
                "Lava i àcid amb bombolles i crosta, connectats.",
                "El xat mostra una \"_\" parpellejant quan escrius.",
                "Aquest panell de novetats: botó NOVETATS del menú principal.",
                "ONLINE",
                "Protocol 14: cal la v1.2.1 per a jugar amb altres jugadors.",
                "La llista de sales s'obri a INTERNET i el formulari avisa si una sala pública només serà per a la teua wifi.",
            }
        },
        new Entry
        {
            version = "Alpha v1.2.0", title = "Resum, rècords i skins",
            lines = new[]
            {
                "Resum de partida en morir: temps, enemics, bosses, monedes, sales, cofres i arma favorita.",
                "Rècords locals, separats en solitari i cooperatiu.",
                "28 skins, amb el Llop, el Cíclop i la Postal.",
                "Botons TORNAR A JUGAR i MENÚ PRINCIPAL; l'amfitrió decideix en cooperatiu.",
            }
        },
    };

    const string SeenKey = "Changelog_Seen";

    // Hi ha novetats que l'usuari encara no ha obert d'aquesta versió?
    public static bool HasNew
    {
        get { try { return PlayerPrefs.GetString(SeenKey, "") != GameVersion.Package; } catch { return false; } }
    }

    static void MarkSeen()
    {
        if (RunStats.DontSave) return;
        try { PlayerPrefs.SetString(SeenKey, GameVersion.Package); PlayerPrefs.Save(); } catch { }
    }

    static GameObject open;

    public static void Open()
    {
        if (open != null) return;
        MarkSeen();
        open = UIKit.Canvas("Novetats", 120);
        var ui = open.AddComponent<ChangelogUI>();
        var shade = UIKit.Box(open.transform, Vector2.zero, Vector2.zero, new Color(0f, 0f, 0f, .82f), "Fons");
        shade.anchorMin = Vector2.zero; shade.anchorMax = Vector2.one; shade.offsetMin = shade.offsetMax = Vector2.zero;
        var panel = UIKit.Box(open.transform, Vector2.zero, new Vector2(1280, 800), UIKit.Panel, "Panell");
        UIKit.Text(panel, "NOVETATS", new Vector2(0, 355), new Vector2(900, 60), 40, TextAlignmentOptions.Center, UIKit.Gold);

        var content = UIKit.ScrollList(panel, new Vector2(0, -10), new Vector2(1200, 620), out var scroll, 2);
        foreach (var e in Entries)
        {
            var head = UIKit.ListRow(content, 58, UIKit.PanelLight);
            UIKit.Text(head, e.version + "  ·  " + e.title, Vector2.zero, new Vector2(1120, 54), 28, TextAlignmentOptions.MidlineLeft, UIKit.Gold);
            foreach (var line in e.lines)
            {
                bool section = line == line.ToUpperInvariant() && line.Length < 20; // "ARMES", "ARREGLOS"...
                var row = UIKit.ListRow(content, section ? 42 : 36, section ? UIKit.Row : UIKit.RowAlt);
                UIKit.Text(row, section ? line : "·  " + line, Vector2.zero, new Vector2(1120, section ? 40 : 34), section ? 22 : 21,
                    TextAlignmentOptions.MidlineLeft, section ? UIKit.Green : UIKit.TextColor);
            }
            UIKit.ListRow(content, 14, new Color(0, 0, 0, 0));
        }

        UIKit.Button(panel, "TANCAR", new Vector2(0, -368), new Vector2(300, 56), Close, UIKit.Style.Primary, 24);
    }

    public static void Close()
    {
        if (open != null) Object.Destroy(open);
        open = null;
    }
}

public class ChangelogUI : MonoBehaviour
{
    void Update() { if (Input.GetKeyDown(KeyCode.Escape)) Changelog.Close(); }
}
