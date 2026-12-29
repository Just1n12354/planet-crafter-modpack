using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;
using SpaceCraft;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace JustinHelfer
{
    [BepInPlugin("justin.planetcrafter.helfer", "Justin Helfer", "1.7.1")]
    [BepInDependency(AutoStoreId, BepInDependency.DependencyFlags.SoftDependency)]
    [BepInDependency(NaheKistenId, BepInDependency.DependencyFlags.SoftDependency)]
    public class Plugin : BaseUnityPlugin
    {
        static Plugin self;
        const string AutoStoreId = "akarnokd.theplanetcraftermods.cheatautostore";
        const string NaheKistenId = "akarnokd.theplanetcraftermods.cheatcraftfromnearbycontainers";

        readonly Dictionary<string, int> inDerNaehe = new Dictionary<string, int>();
        ConfigEntry<string> keepList;
        ConfigFile keepDatei;
        ConfigEntry<bool> naheAn;
        ConfigEntry<int> naheWeite;

        ConfigEntry<Key> keyHolen, keyPin, keyLeeren, keySuchen, keyAnzeige, keyHilfe;
        ConfigEntry<int> panelOben;
        ConfigEntry<bool> beaconAn, infoAn;

        class Fund { public Vector3 pos; public string text; }

        readonly Dictionary<string, int> mengen = new Dictionary<string, int>();
        List<Fund> funde = new List<Fund>();
        bool anzeigeAus;
        float gespielt;
        bool hilfeAn;
        bool modHilfe;
        ConfigEntry<string> sprache;
        ConfigEntry<int> holWeite;
        bool englisch { get { return sprache.Value == "en"; } }
        static string T(string de, string en) { return self.englisch ? en : de; }
        EventSystem gesperrt;

        // Fertig berechnete Anzeige: einmal pro Sekunde gebaut, beim Zeichnen nur noch ausgegeben.
        class Zeile { public Sprite bild; public string name, anzahl, kisten, aus; public Color farbe; }
        class Karte { public Sprite bild; public string titel, status, vorrat; public Color statusFarbe; public float hoehe; public List<Zeile> zeilen = new List<Zeile>(); }
        readonly List<Karte> karten = new List<Karte>();
        static readonly Color Grau = new Color(0.6f, 0.7f, 0.8f), Orange = new Color(1f, 0.75f, 0.3f);
        readonly HashSet<string> warFertig = new HashSet<string>();
        ConfigEntry<bool> gesamtAn;

        class Beacon { public Vector3 pos; public int planet; public float seit; }

        readonly List<string> pins = new List<string>();
        Beacon beacon;
        string spielstand;
        readonly Dictionary<string, int> imRucksack = new Dictionary<string, int>();
        readonly Dictionary<string, int> inKisten = new Dictionary<string, int>();
        float naechsteZaehlung;
        string meldung = "";
        float meldungBis;
        bool holtGerade;

        static readonly System.Reflection.FieldInfo hoverGruppe =
            AccessTools.Field(typeof(EventHoverShowGroup), "_associatedGroup");

        void Awake()
        {
            self = this;
            useGUILayout = false;
            keyHolen = Config.Bind("Tasten", "MaterialHolen", Key.H, "Maus auf einen Bauplan, Taste: fehlendes Material aus allen Kisten holen");
            keyPin = Config.Bind("Tasten", "Pinnen", Key.P, "Maus auf einen Bauplan, Taste: Materialliste anheften oder loesen");
            keyLeeren = Config.Bind("Tasten", "AllesLoesen", Key.O, "Alle angehefteten Listen und den Todes-Beacon entfernen");
            panelOben = Config.Bind("Anzeige", "AbstandOben", 220, "Abstand der Materialliste vom oberen Rand (bei 1080p)");
            beaconAn = Config.Bind("Beacon", "An", true, "Todesort als Marker anzeigen");
            keySuchen = Config.Bind("Tasten", "KistenMarkieren", Key.B, "Gedrueckt halten: Kisten mit fehlendem Material markieren");
            keyAnzeige = Config.Bind("Tasten", "AnzeigeAusblenden", Key.I, "Alle Anzeigen dieses Mods aus- und einblenden");
            infoAn = Config.Bind("Anzeige", "Infozeile", true, "Uhrzeit, Spielzeit und Inventarplaetze anzeigen");
            keyHilfe = Config.Bind("Tasten", "Hilfe", Key.J, "Tastenuebersicht ein- und ausblenden");
            gesamtAn = Config.Bind("Anzeige", "Gesamtliste", true, "Ab zwei Listen: alles fehlende Material zusammengezaehlt");
            holWeite = Config.Bind("Holen", "Reichweite", 40, "H holt nur aus Kisten bis zu dieser Entfernung in Metern. 0 = ganzer Planet. / Range for H in metres, 0 = whole planet.");
            sprache = Config.Bind("Anzeige", "Sprache", Application.systemLanguage == SystemLanguage.German ? "de" : "en", "de oder en / de or en");
            Harmony.CreateAndPatchAll(typeof(Plugin));
            try { Verbinden(); }
            catch (Exception e) { Logger.LogWarning("Verbindung zu den anderen Mods fehlgeschlagen: " + e); }
            Logger.LogInfo("Justin Helfer geladen");
        }

        // ---------- Zusammenspiel mit den akarnokd-Mods ----------

        void Verbinden()
        {
            BepInEx.PluginInfo info;
            if (BepInEx.Bootstrap.Chainloader.PluginInfos.TryGetValue(NaheKistenId, out info))
            {
                info.Instance.Config.TryGetEntry("General", "Enabled", out naheAn);
                info.Instance.Config.TryGetEntry("General", "Range", out naheWeite);
            }
            if (BepInEx.Bootstrap.Chainloader.PluginInfos.TryGetValue(AutoStoreId, out info)
                && info.Instance.Config.TryGetEntry("General", "KeepList", out keepList))
            {
                keepDatei = info.Instance.Config;
                var schritt = AccessTools.EnumeratorMoveNext(AccessTools.Method(info.Instance.GetType(), "WaitForInventories"));
                new Harmony("justin.planetcrafter.helfer.autostore").Patch(schritt,
                    prefix: new HarmonyMethod(typeof(Plugin), "VorEinraeumen"),
                    postfix: new HarmonyMethod(typeof(Plugin), "NachEinraeumen"));
                Logger.LogInfo("Auto Store: Material angehefteter Listen bleibt im Inventar");
            }
        }

        // Nur fuer die Dauer eines Schritts: die Einstellung von Auto Store wird nie gespeichert.
        static void SetzeOhneSpeichern(string wert)
        {
            bool alt = self.keepDatei.SaveOnConfigSet;
            self.keepDatei.SaveOnConfigSet = false;
            self.keepList.Value = wert;
            self.keepDatei.SaveOnConfigSet = alt;
        }

        static void VorEinraeumen(out string __state)
        {
            __state = null;
            if (self.pins.Count == 0) return;
            var behalten = new Dictionary<string, int>();
            foreach (var teil in self.keepList.Value.Split(','))
            {
                var t = teil.Split(':');
                int n;
                if (t.Length == 2 && int.TryParse(t[1], out n)) behalten[t[0].Trim()] = n;
            }
            foreach (var id in self.pins)
            {
                var g = GroupsHandler.GetGroupViaId(id);
                if (g == null) continue;
                foreach (var z in Zutaten(g).GroupBy(z => z.GetId()))
                    behalten[z.Key] = Math.Max(Anzahl(behalten, z.Key), z.Count() * self.Menge(id));
            }
            __state = self.keepList.Value;
            SetzeOhneSpeichern(string.Join(",", behalten.Select(b => b.Key + ":" + b.Value).ToArray()));
        }

        static void NachEinraeumen(string __state)
        {
            if (__state != null) SetzeOhneSpeichern(__state);
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(DyingConsequencesHandler), "HandleDyingConsequences")]
        static void BeimTod(PlayerMainController playerMainController)
        {
            try { self.Gestorben(playerMainController); }
            catch (Exception e) { self.Logger.LogError(e); }
        }

        void Gestorben(PlayerMainController wer)
        {
            if (!beaconAn.Value || wer != Spieler()) return;
            SpielstandPruefen();
            beacon = new Beacon { pos = wer.transform.position, planet = Planet(), seit = Time.unscaledTime };
            Speichern();
            Melden(T("Todesort markiert", "Death location marked"));
        }

        static PlayerMainController Spieler()
        {
            var pm = Managers.GetManager<PlayersManager>();
            return pm == null ? null : pm.GetActivePlayerController();
        }

        static int Planet()
        {
            var pl = Managers.GetManager<PlanetLoader>();
            if (pl == null) return 0;
            var d = pl.GetCurrentPlanetData();
            return d == null ? 0 : d.GetPlanetHash();
        }

        static Inventory Rucksack()
        {
            var p = Spieler();
            if (p == null || p.GetPlayerBackpack() == null) return null;
            return p.GetPlayerBackpack().GetInventory();
        }

        // ---------- Zustand je Spielstand ----------

        string Datei() { return Path.Combine(Paths.ConfigPath, "JustinHelfer_" + spielstand + ".txt"); }

        void SpielstandPruefen()
        {
            var s = Managers.GetManager<SavedDataHandler>();
            string name = s == null ? null : s.GetCurrentSaveFileName();
            if (string.IsNullOrEmpty(name)) name = "unbekannt";
            foreach (char c in Path.GetInvalidFileNameChars()) name = name.Replace(c, '_');
            if (name == spielstand) return;
            spielstand = name;
            pins.Clear();
            mengen.Clear();
            warFertig.Clear();
            beacon = null;
            gespielt = 0;
            if (!File.Exists(Datei())) return;
            var inv = System.Globalization.CultureInfo.InvariantCulture;
            foreach (var zeile in File.ReadAllLines(Datei()))
            {
                var t = zeile.Split(';');
                try
                {
                    if (t[0] == "pin")
                    {
                        pins.Add(t[1]);
                        if (t.Length > 2) mengen[t[1]] = Mathf.Clamp(int.Parse(t[2], inv), 1, 10);
                    }
                    else if (t[0] == "beacon")
                        beacon = new Beacon
                        {
                            planet = int.Parse(t[1], inv),
                            pos = new Vector3(float.Parse(t[2], inv), float.Parse(t[3], inv), float.Parse(t[4], inv))
                        };
                }
                catch (Exception e) { Logger.LogWarning("Zeile ignoriert: " + zeile + " (" + e.Message + ")"); }
            }
        }

        void Speichern()
        {
            var inv = System.Globalization.CultureInfo.InvariantCulture;
            var z = pins.Select(p => "pin;" + p + ";" + Menge(p)).ToList();
            if (beacon != null)
                z.Add(string.Join(";", new[] { "beacon", beacon.planet.ToString(inv),
                    beacon.pos.x.ToString(inv), beacon.pos.y.ToString(inv), beacon.pos.z.ToString(inv) }));
            try { File.WriteAllLines(Datei(), z.ToArray()); }
            catch (Exception e) { Logger.LogWarning("Speichern fehlgeschlagen: " + e.Message); }
        }

        // ---------- Tasten ----------

        void Update()
        {
            PauseMenue();
            var p = Spieler();
            if (p == null) { spielstand = null; pins.Clear(); mengen.Clear(); funde.Clear(); karten.Clear(); Schliessen(); beacon = null; holtGerade = false; StopAllCoroutines(); return; }
            SpielstandPruefen();
            gespielt += Time.unscaledDeltaTime;

            if (Time.unscaledTime >= naechsteZaehlung)
            {
                naechsteZaehlung = Time.unscaledTime + 1f;
                Zaehlen();
                KartenBauen();
                if (funde.Count > 0) KistenSuchen();
            }

            if (beacon != null && beacon.planet == Planet()
                && Time.unscaledTime - beacon.seit > 20f
                && Vector3.Distance(p.transform.position, beacon.pos) < 4f)
            {
                beacon = null;
                Speichern();
                Melden(T("Todesort erreicht, Beacon entfernt", "Death location reached, marker removed"));
            }

            var kb = Keyboard.current;
            if (kb == null || Tippt()) return;

            if (Gedrueckt(kb, keyPin.Value))
            {
                var g = UnterMaus();
                if (g != null)
                {
                    if (kb.shiftKey.isPressed) Mehr(g);
                    else Pinnen(g);
                }
            }
            if (Gedrueckt(kb, keyHolen.Value))
            {
                var g = UnterMaus();
                if (g != null && !holtGerade) StartCoroutine(Holen(g));
            }
            if (Gedrueckt(kb, keyLeeren.Value) && (pins.Count > 0 || beacon != null))
            {
                pins.Clear();
                mengen.Clear();
                funde.Clear();
                beacon = null;
                Speichern();
                Melden(T("Listen und Beacon entfernt", "Lists and marker removed"));
            }
            if (Gedrueckt(kb, keyAnzeige.Value))
            {
                anzeigeAus = !anzeigeAus;
                if (anzeigeAus) funde.Clear();
            }
            if (Gedrueckt(kb, keyHilfe.Value)) hilfeAn = !hilfeAn;
            if (Gedrueckt(kb, keySuchen.Value))
            {
                KistenSuchen();
                if (funde.Count == 0) Melden(pins.Count == 0 ? T("Zuerst mit P etwas anheften", "Pin something with P first") : T("Keine Kiste mit fehlendem Material", "No chest with missing materials"));
            }
            if (keySuchen.Value != Key.None && !kb[keySuchen.Value].isPressed) funde.Clear();
        }

        // ---------- ModHilfe im Esc-Menue ----------

        // Koordinaten wie beim Zeichnen: Hoehe 1080.
        static Rect KnopfHilfe(float breite) { return new Rect((breite - 440) / 2f, 24, 440, 80); }
        static Rect Tafel(float breite) { return new Rect((breite - 980) / 2f, 110, 980, 860); }
        static Rect KnopfSprache(Rect t) { return new Rect(t.x + 30, t.yMax - 70, 200, 48); }
        static Rect KnopfZu(Rect t) { return new Rect(t.xMax - 230, t.yMax - 70, 200, 48); }

        static bool ImPauseMenue()
        {
            var w = Managers.GetManager<WindowsHandler>();
            return w != null && w.GetHasUiOpen() && w.GetOpenedUi() == DataConfig.UiType.Pause;
        }

        void Schliessen()
        {
            modHilfe = false;
            if (gesperrt != null) gesperrt.enabled = true;
            gesperrt = null;
        }

        void PauseMenue()
        {
            if (!ImPauseMenue()) { if (modHilfe || gesperrt != null) Schliessen(); return; }
            var maus = Mouse.current;
            if (maus == null || !maus.leftButton.wasReleasedThisFrame) return;
            float m = Screen.height / 1080f;
            var roh = maus.position.ReadValue();
            var punkt = new Vector2(roh.x / m, (Screen.height - roh.y) / m);
            if (!modHilfe)
            {
                if (!KnopfHilfe(Screen.width / m).Contains(punkt)) return;
                modHilfe = true;
                // Sonst klickt man durch die Tafel hindurch auf die Knoepfe des Spiels.
                gesperrt = EventSystem.current;
                if (gesperrt != null) gesperrt.enabled = false;
                return;
            }
            var t = Tafel(Screen.width / m);
            if (KnopfSprache(t).Contains(punkt))
            {
                sprache.Value = englisch ? "de" : "en";
                naechsteZaehlung = 0;
            }
            else if (KnopfZu(t).Contains(punkt)) Schliessen();
        }

        void Knopf(Rect r, string text)
        {
            var alt = GUI.color;
            GUI.color = new Color(0.1f, 0.35f, 0.55f, 0.97f);
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = alt;
            Text(r, text, Color.white, 22, TextAnchor.MiddleCenter);
        }

        void ModHilfeZeichnen(float breite)
        {
            if (!ImPauseMenue()) return;
            if (!modHilfe)
            {
                // Gross und orange mit weissem Rand, damit man ihn im Menue nicht uebersieht.
                var k = KnopfHilfe(breite);
                var alt = GUI.color;
                GUI.color = Color.white;
                GUI.DrawTexture(new Rect(k.x - 4, k.y - 4, k.width + 8, k.height + 8), Texture2D.whiteTexture);
                GUI.color = new Color(0.95f, 0.45f, 0.05f, 1f);
                GUI.DrawTexture(k, Texture2D.whiteTexture);
                GUI.color = alt;
                Text(k, T("ModHilfe - hier klicken", "Mod help - click here"), Color.white, 34, TextAnchor.MiddleCenter);
                return;
            }
            var t = Tafel(breite);
            Kasten(t, 0.97f);
            Text(new Rect(t.x + 30, t.y + 16, 900, 44), "Justin Helfer " + Info.Metadata.Version, Color.white, 30, TextAnchor.MiddleLeft);
            Text(new Rect(t.x + 30, t.y + 60, 920, 30), englisch
                ? "Quality of life only: no free items, no speed, no teleport."
                : "Nur Komfort: keine Gratis-Items, kein Tempo, kein Teleport.", Grau, 18, TextAnchor.MiddleLeft);

            string aus = keyAnzeige.Value.ToString(), pin = keyPin.Value.ToString();
            var zeilen = englisch ? new[,]
            {
                { pin, "Point at a blueprint: pin its materials to the screen, press again to unpin (max. 4)" },
                { "Shift+" + pin, "Pinned blueprint: build it 2x, 3x ... up to 10x" },
                { keyHolen.Value.ToString(), "Point at a blueprint: fetch missing materials from chests " + (holWeite.Value > 0 ? "within " + holWeite.Value + " m" : "on this planet") },
                { keySuchen.Value.ToString(), "Hold: mark the chests that contain missing materials" },
                { keyHilfe.Value.ToString(), "Short key overview while playing" },
                { aus, "Hide or show everything from this mod" },
                { keyLeeren.Value.ToString(), "Remove all pinned lists and the death marker" },
                { "Death", "A red marker shows where you died. It disappears when you get there" },
                { "1/3", "In your backpack / needed.  K = amount in all chests" },
                { "Stock", "How many times backpack plus chests are enough. \"from:\" = how to make a missing part" }
            } : new[,]
            {
                { pin, "Maus auf Bauplan: Material anheften, nochmal drücken löst es (höchstens 4)" },
                { "Shift+" + pin, "Angehefteter Bauplan: 2x, 3x ... bis 10x bauen" },
                { keyHolen.Value.ToString(), "Maus auf Bauplan: fehlendes Material aus Kisten " + (holWeite.Value > 0 ? "bis " + holWeite.Value + " m" : "dieses Planeten") + " holen" },
                { keySuchen.Value.ToString(), "Gedrückt halten: Kisten mit fehlendem Material markieren" },
                { keyHilfe.Value.ToString(), "Kurze Tastenübersicht im Spiel" },
                { aus, "Alle Anzeigen dieses Mods aus- und einblenden" },
                { keyLeeren.Value.ToString(), "Alle Listen und den Todesmarker entfernen" },
                { "Tod", "Ein roter Marker zeigt, wo du gestorben bist. Er verschwindet, wenn du dort bist" },
                { "1/3", "Im Inventar / gebraucht.  K = Anzahl in allen Kisten" },
                { "Vorrat", "So oft reichen Inventar und Kisten. \"aus:\" = so stellst du ein fehlendes Teil her" }
            };
            for (int i = 0; i < zeilen.GetLength(0); i++)
            {
                float y = t.y + 108 + i * 66;
                Text(new Rect(t.x + 30, y, 130, 56), zeilen[i, 0], Color.cyan, 24, TextAnchor.MiddleLeft);
                stil.wordWrap = true;
                Text(new Rect(t.x + 170, y, 780, 56), zeilen[i, 1], Color.white, 20, TextAnchor.MiddleLeft);
                stil.wordWrap = false;
            }
            Knopf(KnopfSprache(t), englisch ? "Deutsch" : "English");
            Knopf(KnopfZu(t), englisch ? "Close" : "Schliessen");
        }

        static bool Gedrueckt(Keyboard kb, Key k) { return k != Key.None && kb[k].wasPressedThisFrame; }

        static bool Tippt()
        {
            var es = EventSystem.current;
            if (es == null || es.currentSelectedGameObject == null) return false;
            var f = es.currentSelectedGameObject.GetComponent<TMPro.TMP_InputField>();
            return f != null && f.isFocused;
        }

        static Group UnterMaus()
        {
            var es = EventSystem.current;
            var maus = Mouse.current;
            if (es == null || maus == null) return null;
            var treffer = new List<RaycastResult>();
            es.RaycastAll(new PointerEventData(es) { position = maus.position.ReadValue() }, treffer);
            // Nicht nur den obersten Treffer: die Info-Blase des Spiels kann darueber liegen.
            foreach (var t in treffer)
            {
                var h = t.gameObject.GetComponentInParent<EventHoverShowGroup>();
                if (h != null) return (Group)hoverGruppe.GetValue(h);
            }
            return null;
        }

        static List<Group> Zutaten(Group g)
        {
            var r = g.GetRecipe();
            var l = r == null ? null : r.GetIngredientsGroupInRecipe();
            return l == null ? new List<Group>() : l.Cast<Group>().ToList();
        }

        int Menge(string id)
        {
            int n;
            return mengen.TryGetValue(id, out n) ? n : 1;
        }

        void Mehr(Group g)
        {
            string id = g.GetId();
            if (!pins.Contains(id)) { Pinnen(g); return; }
            mengen[id] = Menge(id) >= 10 ? 1 : Menge(id) + 1;
            Melden(Menge(id) + "x " + Readable.GetGroupName(g));
            Speichern();
            naechsteZaehlung = 0;
        }

        void Pinnen(Group g)
        {
            if (pins.Remove(g.GetId())) { mengen.Remove(g.GetId()); warFertig.Remove(g.GetId()); Melden(T("Geloest: ", "Unpinned: ") + Readable.GetGroupName(g)); }
            else
            {
                if (Zutaten(g).Count == 0) { Melden(T("Hat kein Rezept", "No recipe")); return; }
                if (pins.Count >= 4) { mengen.Remove(pins[0]); warFertig.Remove(pins[0]); pins.RemoveAt(0); }
                pins.Add(g.GetId());
                Melden(T("Angeheftet: ", "Pinned: ") + Readable.GetGroupName(g));
            }
            Speichern();
            naechsteZaehlung = 0;
        }

        // ---------- Kisten ----------

        static IEnumerable<WorldObject> Kisten()
        {
            int planet = Planet();
            return WorldObjectsHandler.Instance.GetConstructedWorldObjects()
                .Where(w => w.GetGroup() != null && w.GetGroup().GetId().StartsWith("Container")
                    && w.GetPlanetHash() == planet && w.GetLinkedInventoryId() != 0);
        }

        static void Addiere(Dictionary<string, int> d, Inventory inv)
        {
            foreach (var w in inv.GetInsideWorldObjects())
            {
                string id = w.GetGroup().GetId();
                int n;
                d.TryGetValue(id, out n);
                d[id] = n + 1;
            }
        }

        static int Anzahl(Dictionary<string, int> d, string id)
        {
            int n;
            return d.TryGetValue(id, out n) ? n : 0;
        }

        void Zaehlen()
        {
            imRucksack.Clear();
            inKisten.Clear();
            inDerNaehe.Clear();
            if (pins.Count == 0) return;
            var r = Rucksack();
            if (r != null) Addiere(imRucksack, r);
            if (WorldObjectsHandler.Instance == null || InventoriesHandler.Instance == null) return;
            var p = Spieler();
            bool nah = naheAn != null && naheAn.Value && naheWeite != null && p != null;
            foreach (var k in Kisten())
            {
                // Als Gast im Koop sind fremde Inventare evtl. nicht geladen; dann wird nichts gezaehlt.
                var inv = InventoriesHandler.Instance.GetInventoryById(k.GetLinkedInventoryId());
                if (inv == null) continue;
                Addiere(inKisten, inv);
                if (nah && Vector3.Distance(p.transform.position, k.GetPosition()) <= naheWeite.Value) Addiere(inDerNaehe, inv);
            }
        }

        // Was fuer alle angehefteten Listen zusammen noch nicht im Rucksack ist.
        Dictionary<string, int> Fehlend()
        {
            var brauche = new Dictionary<string, int>();
            foreach (var id in pins)
            {
                var g = GroupsHandler.GetGroupViaId(id);
                if (g == null) continue;
                foreach (var z in Zutaten(g))
                    brauche[z.GetId()] = Anzahl(brauche, z.GetId()) + Menge(id);
            }
            var r = Rucksack();
            var habe = new Dictionary<string, int>();
            if (r != null) Addiere(habe, r);
            return brauche.Where(b => b.Value > Anzahl(habe, b.Key))
                .ToDictionary(b => b.Key, b => b.Value - Anzahl(habe, b.Key));
        }

        void KistenSuchen()
        {
            funde = new List<Fund>();
            var p = Spieler();
            if (p == null || anzeigeAus || pins.Count == 0 || WorldObjectsHandler.Instance == null) return;
            var fehlt = Fehlend();
            foreach (var k in Kisten().OrderBy(k => Vector3.Distance(p.transform.position, k.GetPosition())))
            {
                var inv = InventoriesHandler.Instance.GetInventoryById(k.GetLinkedInventoryId());
                if (inv == null) continue;
                var drin = new Dictionary<string, int>();
                Addiere(drin, inv);
                var teile = drin.Where(d => fehlt.ContainsKey(d.Key))
                    .Select(d => d.Value + "x " + Readable.GetGroupName(GroupsHandler.GetGroupViaId(d.Key))).ToArray();
                if (teile.Length == 0) continue;
                funde.Add(new Fund { pos = k.GetPosition(), text = string.Join(", ", teile) });
                if (funde.Count >= 8) break;
            }
        }

        void KartenBauen()
        {
            karten.Clear();
            var gesamt = new Dictionary<string, int>();
            var gruppen = new Dictionary<string, Group>();
            foreach (var id in pins)
            {
                var g = GroupsHandler.GetGroupViaId(id);
                if (g == null) continue;
                int mal = Menge(id);
                var zutaten = Zutaten(g).GroupBy(z => z.GetId()).ToList();
                bool fertig = true, reicht = true;
                int moeglich = int.MaxValue;
                var k = new Karte { bild = g.GetImage(), titel = (mal > 1 ? mal + "x " : "") + Readable.GetGroupName(g) };
                k.hoehe = 52 + 8;
                foreach (var z in zutaten)
                {
                    var teil = z.First();
                    int brauche = z.Count() * mal;
                    int habe = Anzahl(imRucksack, z.Key), lager = Anzahl(inKisten, z.Key);
                    fertig &= habe >= brauche;
                    reicht &= habe + Anzahl(inDerNaehe, z.Key) >= brauche;
                    moeglich = Math.Min(moeglich, (habe + lager) / z.Count());
                    gesamt[z.Key] = Anzahl(gesamt, z.Key) + brauche;
                    gruppen[z.Key] = teil;
                    var zeile = new Zeile
                    {
                        bild = teil.GetImage(), name = Readable.GetGroupName(teil),
                        anzahl = Math.Min(habe, brauche) + "/" + brauche, kisten = "K " + lager,
                        farbe = habe >= brauche ? Color.green : Color.white
                    };
                    int rest = brauche - habe - lager;
                    var unter = rest > 0 ? Zutaten(teil) : null;
                    if (unter != null && unter.Count > 0)
                        zeile.aus = T("aus: ", "from: ") + string.Join(", ", unter.GroupBy(t => t.GetId())
                            .Select(t => (t.Count() * rest) + "x " + Readable.GetGroupName(t.First())).ToArray());
                    k.hoehe += zeile.aus == null ? 34 : 54;
                    k.zeilen.Add(zeile);
                }
                k.status = fertig ? T("Alles da - herstellen", "Ready to craft") : reicht ? T("Reicht mit Kisten in der Nähe", "Enough with nearby chests") : T("Material fehlt", "Materials missing");
                k.statusFarbe = fertig ? Color.green : reicht ? Color.cyan : Orange;
                k.vorrat = T("Vorrat: ", "Stock: ") + (moeglich == int.MaxValue ? 0 : moeglich) + "x";
                karten.Add(k);
                if (!fertig) warFertig.Remove(id);
                else if (warFertig.Add(id) && !holtGerade) Melden(T("Alles beisammen: ", "All materials ready: ") + k.titel);
            }
            if (!gesamtAn.Value || karten.Count < 2) return;
            var summe = new Karte { titel = T("Insgesamt noch holen", "Still to collect"), hoehe = 30 + 6 };
            foreach (var f in gesamt)
            {
                int n = f.Value - Anzahl(imRucksack, f.Key);
                if (n <= 0) continue;
                // Orange: auch die Kisten haben nicht genug.
                summe.zeilen.Add(new Zeile
                {
                    bild = gruppen[f.Key].GetImage(), name = Readable.GetGroupName(gruppen[f.Key]),
                    anzahl = n + "x", farbe = Anzahl(inKisten, f.Key) >= n ? Color.white : Orange
                });
                summe.hoehe += 24;
            }
            if (summe.zeilen.Count > 0) karten.Add(summe);
        }

        IEnumerator Holen(Group g)
        {
            var rucksack = Rucksack();
            var zutaten = Zutaten(g);
            if (rucksack == null || zutaten.Count == 0) { Melden(T("Hat kein Rezept", "No recipe")); yield break; }
            holtGerade = true;

            var vorher = new Dictionary<string, int>();
            Addiere(vorher, rucksack);
            var fehlt = new Dictionary<string, int>();
            foreach (var gruppe in zutaten.GroupBy(z => z.GetId()))
            {
                int n = gruppe.Count() * Menge(g.GetId()) - Anzahl(vorher, gruppe.Key);
                if (n > 0) fehlt[gruppe.Key] = n;
            }
            if (fehlt.Count == 0)
            {
                Melden(T("Schon alles im Inventar: ", "Already in your backpack: ") + Readable.GetGroupName(g));
                holtGerade = false;
                yield break;
            }

            var inventare = new List<Inventory>();
            var spieler = Spieler();
            var kisten = Kisten()
                .Where(k => holWeite.Value <= 0 || Vector3.Distance(spieler.transform.position, k.GetPosition()) <= holWeite.Value)
                .ToList();
            int offen = kisten.Count;
            foreach (var k in kisten)
                InventoriesHandler.Instance.GetWorldObjectInventory(k, inv => { if (inv != null) inventare.Add(inv); offen--; });
            float ende = Time.unscaledTime + 3f;
            while (offen > 0 && Time.unscaledTime < ende) yield return null;

            var rest = new Dictionary<string, int>(fehlt);
            bool voll = false;
            foreach (var inv in inventare)
            {
                foreach (var w in inv.GetInsideWorldObjects().ToList())
                {
                    string id = w.GetGroup().GetId();
                    if (Anzahl(rest, id) <= 0 || w.GetIsLockedInInventory()) continue;
                    if (rucksack.IsFull()) { voll = true; break; }
                    InventoriesHandler.Instance.TransferItem(inv, rucksack, w, null);
                    rest[id]--;
                    yield return null;
                }
                if (voll) break;
            }

            yield return new WaitForSecondsRealtime(0.5f);
            var nachher = new Dictionary<string, int>();
            Addiere(nachher, rucksack);
            int geholt = 0;
            var nochFehlt = new List<string>();
            foreach (var f in fehlt)
            {
                int da = Anzahl(nachher, f.Key) - Anzahl(vorher, f.Key);
                geholt += da;
                if (da < f.Value)
                    nochFehlt.Add((f.Value - da) + "x " + Readable.GetGroupName(zutaten.First(z => z.GetId() == f.Key)));
            }
            string text = geholt + T(" Teile geholt", " items fetched");
            if (nochFehlt.Count > 0)
                text += (voll ? T(" (Inventar voll)", " (backpack full)") : "") + T(" - fehlt: ", " - missing: ") + string.Join(", ", nochFehlt.ToArray())
                    + (holWeite.Value > 0 ? T(" (Kisten bis " + holWeite.Value + " m)", " (chests within " + holWeite.Value + " m)") : "");
            Melden(text);
            Logger.LogInfo(Readable.GetGroupName(g) + ": " + text + " (" + kisten.Count + " Kisten)");
            naechsteZaehlung = 0;
            holtGerade = false;
        }

        // ---------- Anzeige ----------

        void Melden(string text) { meldung = text; meldungBis = Time.unscaledTime + 6f; }

        GUIStyle stil;

        static void Kasten(Rect r, float deckung)
        {
            var alt = GUI.color;
            GUI.color = new Color(0.02f, 0.05f, 0.08f, deckung);
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = alt;
        }

        static void Icon(Rect r, Sprite s)
        {
            if (s == null || s.texture == null) return;
            var t = s.texture;
            Rect q;
            try { q = s.textureRect; }
            catch (Exception) { q = s.rect; }
            GUI.DrawTextureWithTexCoords(r, t, new Rect(q.x / t.width, q.y / t.height, q.width / t.width, q.height / t.height));
        }

        void Text(Rect r, string s, Color c, int groesse, TextAnchor anker)
        {
            stil.fontSize = groesse;
            stil.alignment = anker;
            stil.normal.textColor = c;
            GUI.Label(r, s, stil);
        }

        void OnGUI()
        {
            if (Event.current.type != EventType.Repaint) return;
            var p = Spieler();
            if (p == null || spielstand == null) return;
            if (stil == null) stil = new GUIStyle(GUI.skin.label) { wordWrap = false, clipping = TextClipping.Clip };

            float m = Screen.height / 1080f;
            var alt = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(m, m, 1f));
            float breite = Screen.width / m;

            if (anzeigeAus) { ModHilfeZeichnen(breite); GUI.matrix = alt; return; }
            ListenZeichnen(breite);
            BeaconZeichnen(p, m, breite);
            FundeZeichnen(p, breite);
            if (infoAn.Value) InfoZeichnen(breite);
            if (hilfeAn) HilfeZeichnen(breite);
            ModHilfeZeichnen(breite);

            if (Time.unscaledTime < meldungBis)
            {
                stil.fontSize = 22;
                float w = stil.CalcSize(new GUIContent(meldung)).x + 30;
                var r = new Rect((breite - w) / 2f, 90, w, 40);
                Kasten(r, 0.85f);
                Text(r, meldung, Color.white, 22, TextAnchor.MiddleCenter);
            }
            GUI.matrix = alt;
        }

        void ListenZeichnen(float breite)
        {
            if (karten.Count == 0) return;
            const float w = 330;
            float oben = panelOben.Value;
            // Passt nicht alles auf den Schirm, wird die Spalte verkleinert statt abgeschnitten.
            float hoch = karten.Sum(k => k.hoehe + 8);
            float f = Mathf.Min(1f, (1060f - oben) / hoch);
            var alt = GUI.matrix;
            GUI.matrix = alt * Matrix4x4.TRS(new Vector3(breite - 20 - w * f, oben, 0), Quaternion.identity, new Vector3(f, f, 1f));
            float y = 0;
            foreach (var k in karten)
            {
                Kasten(new Rect(0, y, w, k.hoehe), 0.78f);
                bool summe = k.bild == null && k.status == null;
                float zy;
                if (summe)
                {
                    Text(new Rect(12, y + 2, w - 24, 26), k.titel, Color.white, 17, TextAnchor.MiddleLeft);
                    zy = y + 30;
                    foreach (var z in k.zeilen)
                    {
                        Icon(new Rect(14, zy + 1, 22, 22), z.bild);
                        Text(new Rect(44, zy, 200, 24), z.name, Color.white, 15, TextAnchor.MiddleLeft);
                        Text(new Rect(w - 90, zy, 78, 24), z.anzahl, z.farbe, 16, TextAnchor.MiddleRight);
                        zy += 24;
                    }
                }
                else
                {
                    Icon(new Rect(8, y + 6, 40, 40), k.bild);
                    Text(new Rect(56, y + 4, w - 64, 26), k.titel, Color.white, 20, TextAnchor.MiddleLeft);
                    Text(new Rect(56, y + 28, w - 64, 20), k.status, k.statusFarbe, 15, TextAnchor.MiddleLeft);
                    Text(new Rect(w - 110, y + 28, 102, 20), k.vorrat, Grau, 13, TextAnchor.MiddleRight);
                    zy = y + 52;
                    foreach (var z in k.zeilen)
                    {
                        Icon(new Rect(14, zy + 2, 30, 30), z.bild);
                        Text(new Rect(52, zy, 170, 34), z.name, z.farbe, 17, TextAnchor.MiddleLeft);
                        Text(new Rect(214, zy, 56, 34), z.anzahl, z.farbe, 19, TextAnchor.MiddleRight);
                        Text(new Rect(274, zy, 54, 34), z.kisten, Grau, 14, TextAnchor.MiddleRight);
                        zy += 34;
                        if (z.aus == null) continue;
                        Text(new Rect(52, zy - 4, w - 58, 22), z.aus, Grau, 13, TextAnchor.MiddleLeft);
                        zy += 20;
                    }
                }
                y += k.hoehe + 8;
            }
            GUI.matrix = alt;
        }

        void HilfeZeichnen(float breite)
        {
            var zeilen = new[]
            {
                keyPin.Value + T("  Liste anheften / loesen (Maus auf Bauplan)", "  pin / unpin list (mouse on blueprint)"),
                "Shift+" + keyPin.Value + T("  Menge erhoehen", "  increase amount"),
                keyHolen.Value + T("  Material aus den Kisten holen", "  fetch materials from chests"),
                keySuchen.Value + T("  halten: Kisten mit Material zeigen", "  hold: show chests with materials"),
                keyLeeren.Value + T("  Listen und Beacon entfernen", "  remove lists and marker"),
                keyAnzeige.Value + T("  Anzeige aus / ein", "  hide / show overlay"),
                keyHilfe.Value + T("  diese Hilfe", "  this help")
            };
            var r = new Rect((breite - 460) / 2f, 300, 460, 20 + zeilen.Length * 30);
            Kasten(r, 0.9f);
            for (int i = 0; i < zeilen.Length; i++)
                Text(new Rect(r.x + 20, r.y + 10 + i * 30, 420, 30), zeilen[i], Color.white, 18, TextAnchor.MiddleLeft);
        }

        void FundeZeichnen(PlayerMainController p, float breite)
        {
            var cam = Camera.main;
            if (cam == null) return;
            foreach (var f in funde)
            {
                Vector3 v = cam.WorldToViewportPoint(f.pos + Vector3.up);
                if (v.z < 0 || v.x < 0 || v.x > 1 || v.y < 0 || v.y > 1) continue;
                string t = f.text + "  " + Mathf.RoundToInt(Vector3.Distance(p.transform.position, f.pos)) + " m";
                stil.fontSize = 15;
                float w = Mathf.Min(stil.CalcSize(new GUIContent(t)).x + 16, 420);
                var r = new Rect(v.x * breite - w / 2f, (1f - v.y) * 1080f, w, 24);
                Kasten(r, 0.82f);
                Text(r, t, Color.cyan, 15, TextAnchor.MiddleCenter);
            }
        }

        void InfoZeichnen(float breite)
        {
            var r = Rucksack();
            if (r == null) return;
            int belegt = r.GetInsideWorldObjects().Count, platz = r.GetSize();
            int min = (int)(gespielt / 60f);
            string t = DateTime.Now.ToString("HH:mm") + T("   gespielt ", "   played ") + (min / 60) + ":" + (min % 60).ToString("00")
                + T("   Inventar ", "   backpack ") + belegt + "/" + platz;
            var feld = new Rect(breite - 350, panelOben.Value - 32, 330, 26);
            Kasten(feld, 0.6f);
            Color c = belegt >= platz ? new Color(1f, 0.35f, 0.3f) : belegt >= platz - 3 ? new Color(1f, 0.75f, 0.3f) : Color.white;
            Text(feld, t, c, 16, TextAnchor.MiddleCenter);
        }

        void BeaconZeichnen(PlayerMainController p, float m, float breite)
        {
            if (beacon == null || beacon.planet != Planet()) return;
            var cam = Camera.main;
            if (cam == null) return;
            Vector3 v = cam.WorldToViewportPoint(beacon.pos + Vector3.up);
            // Hinter der Kamera sind die Koordinaten gespiegelt: an den Rand schieben.
            if (v.z < 0) { v.x = v.x > 0.5f ? 0f : 1f; v.y = 0.5f; }
            float x = Mathf.Clamp(v.x * breite, 60, breite - 60);
            float y = Mathf.Clamp((1f - v.y) * 1080f, 60, 1020);
            var alt = GUI.matrix;
            GUIUtility.RotateAroundPivot(45f, new Vector2(x * m, y * m));
            var farbe = GUI.color;
            GUI.color = new Color(1f, 0.25f, 0.2f, 0.95f);
            GUI.DrawTexture(new Rect(x - 9, y - 9, 18, 18), Texture2D.whiteTexture);
            GUI.color = farbe;
            GUI.matrix = alt;
            int meter = Mathf.RoundToInt(Vector3.Distance(p.transform.position, beacon.pos));
            Kasten(new Rect(x - 55, y + 16, 110, 24), 0.75f);
            Text(new Rect(x - 55, y + 16, 110, 24), T("Tod ", "Death ") + meter + " m", Color.white, 17, TextAnchor.MiddleCenter);
        }
    }
}
