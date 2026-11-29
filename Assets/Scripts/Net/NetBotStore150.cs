using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.SceneManagement;

public partial class NetBot
{
    IEnumerator Store150()
    {
        yield return WaitFor(() => Scene == "MainMenu", 12, "menú de personalització");
        if (failed) yield break;
        var seen = new Dictionary<string, int>();
        const int missing = int.MinValue;
        void Save(string key) { if (!seen.ContainsKey(key)) seen[key] = PlayerPrefs.GetInt(key, missing); }
        var ownerKey = typeof(CosmeticStore).GetMethod("OwnershipKey", BindingFlags.NonPublic | BindingFlags.Static);
        string OwnerKey(CosmeticKind kind, int index) => (string)ownerKey.Invoke(null, new object[] { kind, index });
        Save("MonedesTotals");
        Save("Cosmetics_Store_v1");
        try
        {
            PlayerPrefs.SetInt("Cosmetics_Store_v1", 0);
            foreach (var kind in new[] { CosmeticKind.Skins, CosmeticKind.Hats, CosmeticKind.Trails })
            {
                Save(CosmeticStore.Key(kind));
                int index = kind == CosmeticKind.Trails ? 3 : 2; // l'estela 2 («Foc») està retirada
                Save(OwnerKey(kind, index));
                PlayerPrefs.DeleteKey(OwnerKey(kind, index));
                PlayerPrefs.SetInt(CosmeticStore.Key(kind), index);
            }
            foreach (var kind in new[] { CosmeticKind.Skins, CosmeticKind.Hats, CosmeticKind.Trails })
                if (!CosmeticStore.Owned(kind, kind == CosmeticKind.Trails ? 3 : 2) || CosmeticStore.Equipped(kind) != (kind == CosmeticKind.Trails ? 3 : 2))
                { Fail("la tenda ha perdut la tria antiga de " + kind); yield break; }
            Ok("conserva les claus i tries antigues de canica, barret i estela");

            const CosmeticKind skins = CosmeticKind.Skins;
            int SkinIndex(string name) => Enumerable.Range(0, CosmeticStore.Count(skins))
                .Where(i => CosmeticStore.Name(skins, i) == name).DefaultIfEmpty(-1).First();
            var qualities = new[]
            {
                (ChestRarity.Comu, 0, new[] { "Original" }),
                (ChestRarity.PocComu, 25, new[] { "Bombolla", "Glaçó", "Ninja" }),
                (ChestRarity.Rar, 55, new[] { "Coure", "Caramel", "Llima" }),
                (ChestRarity.Epic, 120, new[] { "Robot", "Aurora", "Cosmos", "Canica d'or", "Canica de vidre" }),
                (ChestRarity.Llegendari, 260, new[] { MarbleAuras.Frost, MarbleAuras.Ember, MarbleAuras.Eclipse }),
            };
            foreach (var (quality, price, names) in qualities)
                foreach (string name in names)
                {
                    int index = SkinIndex(name);
                    if (index < 0 || CosmeticStore.Quality(skins, index) != quality || CosmeticStore.Price(skins, index) != price)
                    { Fail("qualitat o preu incorrecte: " + name); yield break; }
                }

            foreach (string name in new[] { MarbleAuras.Frost, MarbleAuras.Ember, MarbleAuras.Eclipse })
            {
                var skin = CosmeticsDatabase.Instance.skins[SkinIndex(name)];
                var frames = skin.auraFrames;
                if (!Expect(frames != null && frames.Length == MarbleAuras.FrameCount &&
                            MarbleAuras.Frame(frames, 0f) != MarbleAuras.Frame(frames, .6f) &&
                            MarbleAuras.Frame(frames, 0f) == MarbleAuras.Frame(frames, MarbleAuras.CycleSeconds),
                    name + ": aura animada en bucle")) yield break;
            }

            int capvespre = SkinIndex("Capvespre");
            if (capvespre < 0)
            { Fail("falta Capvespre"); yield break; }
            string exclusiveKey = OwnerKey(skins, capvespre);
            Save(exclusiveKey);
            PlayerPrefs.DeleteKey(exclusiveKey);
            PlayerPrefs.SetInt("MonedesTotals", 1000);
            if (!CosmeticStore.IsExclusive(skins, capvespre) || CosmeticStore.Owned(skins, capvespre) ||
                CosmeticStore.Buy(skins, capvespre) || CosmeticStore.Use(skins, capvespre) || CoinBank.Total != 1000)
            { Fail("Capvespre només es pot equipar si ja la tens"); yield break; }
            PlayerPrefs.SetInt(exclusiveKey, 1);
            if (!CosmeticStore.Owned(skins, capvespre) || !CosmeticStore.Use(skins, capvespre))
            { Fail("s'ha perdut l'accés a una Capvespre ja desbloquejada"); yield break; }
            PlayerPrefs.DeleteKey(exclusiveKey);
            Ok("qualitats i preus de les caniques i bloqueig de Capvespre");

            foreach (var kind in new[] { CosmeticKind.Skins, CosmeticKind.Hats, CosmeticKind.Trails })
            {
                int index = Enumerable.Range(0, CosmeticStore.Count(kind))
                    .Last(i => CosmeticStore.Price(kind, i) > 0 && !CosmeticStore.IsExclusive(kind, i));
                var key = OwnerKey(kind, index);
                Save(key);
                PlayerPrefs.DeleteKey(key);
                int price = CosmeticStore.Price(kind, index);
                PlayerPrefs.SetInt("MonedesTotals", price - 1);
                if (CosmeticStore.Buy(kind, index) || CosmeticStore.Use(kind, index))
                { Fail("es pot comprar o equipar sense prou monedes: " + kind); yield break; }
                PlayerPrefs.SetInt("MonedesTotals", price + 12);
                if (!CosmeticStore.Buy(kind, index) || CoinBank.Total != 12 || !CosmeticStore.Owned(kind, index) ||
                    PlayerPrefs.GetInt(key) != 1 || CosmeticStore.Buy(kind, index) || !CosmeticStore.Use(kind, index) ||
                    CosmeticStore.Equipped(kind) != index)
                { Fail("compra, guardat o equipament incorrecte: " + kind); yield break; }
                Ok("compra i equipament: " + kind + " (" + price + ")");
            }

            var ui = CustomizeMenuUI.Create(null);
            ui.Show();
            string[] categoryNames = { "CANIQUES", "BARRETS", "ESTELES", "COLORS", "EXPRESSIONS" };
            var tabs = ui.GetComponentsInChildren<TMPro.TMP_Text>()
                .Select(label => label.text)
                .Where(categoryNames.Contains);
            if (!tabs.SequenceEqual(categoryNames.Take(3)))
            { Fail("Personalitzar ha de mostrar caniques, barrets i esteles"); yield break; }
            Ok("Personalitzar mostra les tres categories");
            var field = typeof(CustomizeMenuUI).GetField("store", BindingFlags.Instance | BindingFlags.NonPublic);
            field.SetValue(ui, true);
            typeof(CustomizeMenuUI).GetMethod("Refresh", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(ui, null);
            yield return Shot("fase4-tenda");

            var special = ui.GetComponentsInChildren<UnityEngine.UI.Button>().Single(button =>
                button.GetComponentInChildren<TMPro.TMP_Text>()?.text == "ESPECIAL");
            special.onClick.Invoke();
            yield return null;
            var filterLabels = ui.GetComponentsInChildren<TMPro.TMP_Text>().Where(label =>
                label.text == "ESPECIAL" || label.text == "LLEGENDARI").ToArray();
            if (filterLabels.Length != 2 || filterLabels.Any(label =>
                label.GetPreferredValues(label.text).x > label.rectTransform.rect.width))
            { Fail("els noms de les qualitats es tallen"); yield break; }
            var specialCards = ui.GetComponentsInChildren<UnityEngine.UI.Button>()
                .Where(button => button.name.StartsWith("Carta ")).ToArray();
            if (specialCards.Length != 3 || specialCards.Any(button =>
                button.GetComponent<UnityEngine.UI.Image>().color != ItemGraphics.RarityColor(ChestRarity.PocComu)))
            { Fail("el filtre Especial ha de mostrar només les tres caniques amb vora verda"); yield break; }
            yield return Shot("fase4-caniques-especials");
            var all = ui.GetComponentsInChildren<UnityEngine.UI.Button>().Single(button =>
                button.GetComponentInChildren<TMPro.TMP_Text>()?.text == "TOTS");
            all.onClick.Invoke();
            yield return null;
            int secret = SkinIndex(SemeInxoSkin.Name);
            var cards = ui.GetComponentsInChildren<UnityEngine.UI.Button>().Select(button => button.name).ToHashSet();
            foreach (int hidden in new[] { capvespre, secret })
                if (hidden < 0 || (CosmeticStore.Hidden(skins, hidden) && cards.Contains("Carta " + hidden)))
                { Fail("una exclusiva sense guanyar ix a la tenda"); yield break; }
            Ok("les exclusives sense guanyar no ixen a la tenda");
            yield return Shot("fase4-tenda-sense-exclusives");
            Destroy(ui.gameObject);

            var avatar = new NetPlayer { id = 2, name = "Bot", skin = 3, hat = 4, trail = 5, ready = true, ping = 17 };
            using (var stream = new MemoryStream())
            {
                using var output = new BinaryWriter(stream);
                avatar.Write(output);
                stream.Position = 0;
                using var input = new BinaryReader(stream);
                var copy = NetPlayer.Read(input);
                if (copy.skin != 3 || copy.hat != 4 || copy.trail != 5 || !copy.ready || copy.ping != 17)
                { Fail("els cosmètics s’han perdut al protocol"); yield break; }
            }

            RunState.Reset(); RunState.Active = true; RunState.Seed = 154;
            SceneManager.LoadScene("Dungeon");
            yield return WaitFor(() => DungeonGenerator.Instance != null, 12, "sala Botiga del pis");
            if (failed) yield break;
            var dungeon = DungeonGenerator.Instance;
            var room = dungeon.Rooms.SingleOrDefault(r => r.type == DungeonGenerator.RoomType.Shop);
            var merchant = Shop.Find(Shop.MerchantKind);
            var vending = Shop.Find(Shop.VendingKind);
            if (room == null || merchant == null || vending == null ||
                !room.rect.Contains((Vector2Int)dungeon.ground.WorldToCell(merchant.transform.position)) ||
                !room.rect.Contains((Vector2Int)dungeon.ground.WorldToCell(vending.transform.position)))
            { Fail("la sala Botiga no conté mercader i màquina"); yield break; }
            var slot = merchant.slots.FirstOrDefault(article => article.amulet != Amulet.None);
            if (slot == null || vending.slots.Any(article => article.heal == null))
            { Fail("estoc incorrecte a la Botiga"); yield break; }
            MovePhase0Player(dungeon.ground.GetCellCenterWorld((Vector3Int)room.Center));
            CoinCounter.instance.currentCoins = RunState.Coins = 500;
            merchant.Buy(System.Array.IndexOf(merchant.slots, slot));
            if (!RunAmulets.Local.Has(slot.amulet) || RunState.Coins != 500 - slot.price)
            { Fail("comprar l'amulet no el posa a la ranura o no cobra"); yield break; }
            Ok("la sala Botiga té estoc complet i ven amulets");
            yield return Shot("fase4-sala-botiga");
        }
        finally
        {
            foreach (var entry in seen)
                if (entry.Value == missing) PlayerPrefs.DeleteKey(entry.Key);
                else PlayerPrefs.SetInt(entry.Key, entry.Value);
            PlayerPrefs.Save();
        }
        Pass();
    }
}

