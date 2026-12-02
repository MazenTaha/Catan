using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using Yarn.Unity;

namespace Catnight
{
    public sealed class CatnightApp : MonoBehaviour
    {
        public RulesSession Match { get; private set; }
        public int AppliedActions { get; private set; }
        public bool MenuOpen { get; private set; }
        private TableView table;
        private RectTransform canvas, controls, menu, seatList;
        private RectTransform guide;
        private GameObject boardHud, diceHud;
        private CoastalTrail coast;
        private JArray lastDice;
        private UnityEngine.UI.Text status, turnName, log, diceTotal, menuStatus;
        private UnityEngine.UI.Image turnArms;
        private readonly UnityEngine.UI.Image[] diceFaces = new UnityEngine.UI.Image[2];
        private readonly UnityEngine.UI.Image[] handCards = new UnityEngine.UI.Image[5];
        private readonly UnityEngine.UI.Text[] handCounts = new UnityEngine.UI.Text[5];
        private readonly List<Sprite> sprites = new List<Sprite>();
        private readonly Dictionary<string, Sprite> spriteCache = new Dictionary<string, Sprite>();
        private static readonly string[] ResourcesOrder = { "wood", "clay", "wool", "grain", "ore" };
        private Font bodyFont, titleFont, labelFont;
        // Hall & Chart: oak, brass and iron for the court; vellum and map ink for the chart.
        private enum Look { Paper, Crimson, Iron }
        private static readonly Color MapInk = Palette.Hex("#2B1F14");
        private static readonly Color Rubric = Palette.Hex("#8E2A22");
        private string category = "";
        private readonly List<string> lines = new List<string>();
        private float nextBot;
        private bool demo;
        [NonSerialized] public string SaveFileOverride;
        private string SavePath => string.IsNullOrEmpty(SaveFileOverride) ? Path.Combine(Application.persistentDataPath, "catnight-match.json") : SaveFileOverride;

        private void Start()
        {
            Application.runInBackground = true;
            Application.targetFrameRate = 120;
            bodyFont = Resources.Load<Font>("Generated/Fonts/IMFellDWPica-Regular");
            titleFont = Resources.Load<Font>("Generated/Fonts/UnifrakturCook-Bold");
            labelFont = Resources.Load<Font>("Generated/Fonts/IMFellEnglishSC-Regular");
            table = gameObject.AddComponent<TableView>();
            table.Initialize();
            table.Picked = Dispatch;
            BuildInterface();
            NewGame(false, false);
            OpenMenu();
        }

        private RectTransform Rect(string label, Transform parent, Vector2 min, Vector2 max, Color? color = null)
        {
            var item = new GameObject(label, typeof(RectTransform));
            var rect = item.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            if (color.HasValue) item.AddComponent<UnityEngine.UI.Image>().color = color.Value;
            return rect;
        }

        private Sprite Sprite(string path)
        {
            if (spriteCache.TryGetValue(path, out var cached)) return cached;
            var texture = UnityEngine.Resources.Load<Texture2D>(path);
            Sprite sprite = null;
            if (texture != null)
            {
                sprite = UnityEngine.Sprite.Create(texture, new UnityEngine.Rect(0, 0, texture.width, texture.height), new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect);
                sprites.Add(sprite);
            }
            spriteCache[path] = sprite;
            return sprite;
        }

        private UnityEngine.UI.Image Picture(string label, Transform parent, Vector2 min, Vector2 max, string path, bool keepAspect = true)
        {
            var image = Rect(label, parent, min, max).gameObject.AddComponent<UnityEngine.UI.Image>();
            image.sprite = Sprite(path);
            image.preserveAspect = keepAspect;
            image.raycastTarget = false;
            return image;
        }

        private UnityEngine.UI.Text Text(string label, Transform parent, Vector2 min, Vector2 max, int size, Color color, bool title = false, Font font = null)
        {
            var rect = Rect(label, parent, min, max);
            var text = rect.gameObject.AddComponent<UnityEngine.UI.Text>();
            text.font = font != null ? font : title ? titleFont : bodyFont;
            if (text.font == null) text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = size;
            text.color = color;
            text.text = label;
            text.supportRichText = false;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.raycastTarget = false;
            return text;
        }

        /// <summary>An oak-and-iron panel: a brass rim, dark oak boards and iron corner straps. Returns the boards.</summary>
        private RectTransform Panel(string label, Transform parent, Vector2 min, Vector2 max)
        {
            var frame = Rect(label, parent, min, max, Palette.Hex("#7A5C2E"));
            frame.gameObject.AddComponent<UnityEngine.UI.Shadow>().effectDistance = new Vector2(4, -5);
            var oak = Rect("Oak boards", frame, Vector2.zero, Vector2.one, Palette.Hex("#6E5C4A"));
            oak.offsetMin = new Vector2(4, 4);
            oak.offsetMax = new Vector2(-4, -4);
            var boards = oak.GetComponent<UnityEngine.UI.Image>();
            boards.sprite = Sprite("Generated/Textures/oak-tile");
            boards.type = UnityEngine.UI.Image.Type.Tiled;
            Vector2[] corners = { new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0), new Vector2(0, 0) };
            for (int i = 0; i < corners.Length; i++)
            {
                var strap = Picture("Iron corner", frame, corners[i], corners[i], "Generated/Hall/iron-corner", false).rectTransform;
                strap.sizeDelta = new Vector2(36, 36);
                strap.anchoredPosition = new Vector2(corners[i].x == 0 ? 16 : -16, corners[i].y == 0 ? 16 : -16);
                strap.localRotation = Quaternion.Euler(0, 0, -90 * i);
            }
            return oak;
        }

        /// <summary>A vellum chart sheet for information about the island.</summary>
        private RectTransform Sheet(string label, Transform parent, Vector2 min, Vector2 max)
        {
            var sheet = Rect(label, parent, min, max, Color.white);
            sheet.GetComponent<UnityEngine.UI.Image>().sprite = Sprite("Generated/Textures/vellum");
            var shadow = sheet.gameObject.AddComponent<UnityEngine.UI.Shadow>();
            shadow.effectColor = new Color(0, 0, 0, .6f);
            shadow.effectDistance = new Vector2(3, -4);
            return sheet;
        }

        private UnityEngine.UI.Button Button(string label, Transform parent, Action action, float height = 53, Look look = Look.Paper)
        {
            var rect = Rect(label, parent, Vector2.zero, Vector2.one, Color.white);
            var layout = rect.gameObject.AddComponent<UnityEngine.UI.LayoutElement>();
            layout.preferredHeight = height;
            layout.minHeight = height;
            var face = rect.GetComponent<UnityEngine.UI.Image>();
            Color ink;
            switch (look)
            {
                case Look.Crimson: face.color = Palette.Hex("#9A3A2E"); ink = Palette.Parchment; break;
                case Look.Iron: face.color = Palette.Hex("#3B3732"); ink = Palette.Brass; break;
                default: face.sprite = Sprite("Generated/Textures/parchment"); ink = MapInk; break;
            }
            var shadow = rect.gameObject.AddComponent<UnityEngine.UI.Shadow>();
            shadow.effectColor = new Color(0, 0, 0, .55f);
            shadow.effectDistance = new Vector2(2, -3);
            var button = rect.gameObject.AddComponent<UnityEngine.UI.Button>();
            var colors = button.colors;
            colors.normalColor = new Color(.9f, .88f, .84f);
            colors.highlightedColor = Color.white;
            colors.selectedColor = colors.normalColor;
            colors.pressedColor = new Color(.7f, .64f, .56f);
            button.colors = colors;
            button.targetGraphic = face;
            button.onClick.AddListener(() => action());
            var text = Text(label, rect, new Vector2(.045f, .08f), new Vector2(.955f, .92f), 23, ink, false, labelFont);
            text.alignment = TextAnchor.MiddleCenter;
            return button;
        }

        private RectTransform Stack(string label, Transform parent, Vector2 min, Vector2 max)
        {
            var rect = Rect(label, parent, min, max);
            var layout = rect.gameObject.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
            layout.spacing = 9;
            layout.padding = new RectOffset(8, 8, 8, 8);
            layout.childControlHeight = true;
            layout.childForceExpandHeight = false;
            layout.childControlWidth = true;
            layout.childForceExpandWidth = true;
            return rect;
        }

        private void BuildInterface()
        {
            var ui = new GameObject("Hall & Chart", typeof(Canvas), typeof(UnityEngine.UI.CanvasScaler), typeof(UnityEngine.UI.GraphicRaycaster));
            ui.transform.SetParent(transform, false);
            ui.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = ui.GetComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = .5f;
            canvas = ui.GetComponent<RectTransform>();
            if (EventSystem.current == null)
                new GameObject("Player interface input", typeof(EventSystem), typeof(InputSystemUIInputModule));
            var hud = Rect("Table HUD", canvas, Vector2.zero, Vector2.one);
            boardHud = hud.gameObject;

            // The court (left): the game's name, the race, the players and the chart of recent events.
            var left = Panel("The court", hud, new Vector2(.012f, .035f), new Vector2(.178f, .965f));
            Text("Catnight", left, new Vector2(.05f, .885f), new Vector2(.95f, .99f), 58, Palette.Brass, true).alignment = TextAnchor.MiddleCenter;
            var race = Picture("Race ribbon", left, new Vector2(.01f, .828f), new Vector2(.99f, .884f), "Generated/Hall/ribbon-label", false);
            Text("First to 10 victory points", race.rectTransform, new Vector2(.1f, .06f), new Vector2(.9f, .94f), 19, MapInk, false, labelFont).alignment = TextAnchor.MiddleCenter;
            seatList = Rect("Players", left, new Vector2(.05f, .47f), new Vector2(.95f, .815f));
            var events = Sheet("Recent events", left, new Vector2(.05f, .105f), new Vector2(.95f, .455f));
            Text("Recent events", events, new Vector2(.07f, .87f), new Vector2(.93f, .975f), 24, Rubric, false, labelFont);
            log = Text("", events, new Vector2(.07f, .03f), new Vector2(.93f, .86f), 20, MapInk);
            Button("Menu", Stack("Menu", left, new Vector2(.03f, .008f), new Vector2(.97f, .09f)), OpenMenu, 53, Look.Iron);

            // Your turn (right): whose turn, what to do, your hand and the moves you can make.
            var right = Panel("Your turn", hud, new Vector2(.822f, .035f), new Vector2(.988f, .965f));
            turnArms = Picture("Turn arms", right, new Vector2(.04f, .895f), new Vector2(.22f, .99f), "Generated/Hall/crimson-skull");
            turnName = Text("", right, new Vector2(.25f, .905f), new Vector2(.97f, .985f), 30, Palette.Brass, false, labelFont);
            turnName.alignment = TextAnchor.MiddleLeft;
            var plate = Picture("Phase ribbon", right, new Vector2(-.02f, .835f), new Vector2(1.02f, .895f), "Generated/Hall/ribbon-label", false);
            status = Text("", plate.rectTransform, new Vector2(.1f, .06f), new Vector2(.9f, .94f), 20, MapInk, false, labelFont);
            status.alignment = TextAnchor.MiddleCenter;
            Text("Your hand", right, new Vector2(.07f, .785f), new Vector2(.93f, .828f), 22, Palette.Brass, false, labelFont).alignment = TextAnchor.MiddleCenter;
            var hand = Rect("Your hand", right, new Vector2(.04f, .565f), new Vector2(.96f, .785f));
            for (int i = 0; i < ResourcesOrder.Length; i++)
            {
                // Three cards above, two centred below.
                float x = i < 3 ? i / 3f : (i - 3) / 3f + 1 / 6f;
                float y = i < 3 ? .5f : 0;
                var card = Rect(ResourcesOrder[i], hand, new Vector2(x, y), new Vector2(x + 1 / 3f, y + .5f));
                handCards[i] = Picture("Resource art", card, new Vector2(.06f, .04f), new Vector2(.94f, .98f), "Generated/Cards/" + ResourcesOrder[i]);
                var seal = Picture("Count seal", card, new Vector2(.56f, 0), new Vector2(1.02f, .44f), "Generated/Hall/wax-seal-small");
                handCounts[i] = Text("0", seal.rectTransform, Vector2.zero, Vector2.one, 21, Palette.Parchment, false, labelFont);
                handCounts[i].alignment = TextAnchor.MiddleCenter;
            }
            var scrollRect = Rect("Actions", right, new Vector2(.035f, .10f), new Vector2(.965f, .55f));
            var viewport = Rect("Viewport", scrollRect, Vector2.zero, Vector2.one);
            viewport.gameObject.AddComponent<UnityEngine.UI.RectMask2D>();
            controls = Stack("Actions", viewport, new Vector2(0, 1), Vector2.one);
            controls.pivot = new Vector2(.5f, 1);
            controls.gameObject.AddComponent<UnityEngine.UI.ContentSizeFitter>().verticalFit = UnityEngine.UI.ContentSizeFitter.FitMode.PreferredSize;
            var scroll = scrollRect.gameObject.AddComponent<UnityEngine.UI.ScrollRect>();
            scroll.viewport = viewport;
            scroll.content = controls;
            scroll.horizontal = false;
            scroll.movementType = UnityEngine.UI.ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 25;
            if (Resources.Load<GameObject>("Generated/Heroes/Knight/Knight") != null)
                Button("Explore the coast", Stack("Walking view", right, new Vector2(.03f, .008f), new Vector2(.97f, .09f)), () => EnterCoast(), 53, Look.Iron);

            // The last roll: two bone dice and their total, kept until the next roll.
            var result = Panel("Last roll", canvas, new Vector2(.195f, .035f), new Vector2(.33f, .165f));
            diceHud = result.parent.gameObject;
            Text("Last roll", result, new Vector2(.05f, .70f), new Vector2(.95f, .97f), 20, Palette.Brass, false, labelFont).alignment = TextAnchor.MiddleCenter;
            for (int i = 0; i < 2; i++)
                diceFaces[i] = Picture("Die", result, new Vector2(.07f + i * .28f, .07f), new Vector2(.32f + i * .28f, .69f), "Generated/Hall/die-1");
            diceTotal = Text("Dice total", result, new Vector2(.62f, .07f), new Vector2(.97f, .69f), 40, Palette.Parchment);
            diceTotal.alignment = TextAnchor.MiddleCenter;
            diceTotal.resizeTextForBestFit = true;
            diceTotal.resizeTextMinSize = 14;
            diceTotal.resizeTextMaxSize = 42;
        }

        /// <summary>One row per seat: arms, name, points and cards, awards. The player whose turn it is sits on parchment.</summary>
        private void Seats(JObject state, JArray seats, int actor, bool ended)
        {
            foreach (Transform child in seatList) { child.gameObject.SetActive(false); Destroy(child.gameObject); }
            int? road = (int?)state["longestCauseway"]?["holder"];
            int? army = (int?)state["greatestHost"]?["holder"];
            float rowHeight = 1f / Mathf.Max(3, seats.Count);
            for (int i = 0; i < seats.Count; i++)
            {
                var seat = (JObject)seats[i];
                bool active = !ended && i == actor;
                float top = 1 - i * rowHeight;
                var row = Rect((string)seat["name"], seatList, new Vector2(0, top - rowHeight + .012f), new Vector2(1, top - .012f), active ? Color.white : new Color(0, 0, 0, .3f));
                if (active) row.GetComponent<UnityEngine.UI.Image>().sprite = Sprite("Generated/Textures/parchment");
                Picture("Arms", row, new Vector2(.03f, .08f), new Vector2(.24f, .92f), "Generated/Hall/" + (string)seat["color"] + "-" + (string)seat["sigil"]);
                var name = Text((string)seat["name"], row, new Vector2(.28f, .58f), new Vector2(.98f, .95f), 26, active ? MapInk : Palette.Parchment, false, labelFont);
                int cards = ((JObject)seat["hand"]).Properties().Sum(p => (int)p.Value);
                var tally = Text((string)Match.Snapshot["scores"][i] + " points · " + cards + (cards == 1 ? " card" : " cards"), row,
                    new Vector2(.28f, .32f), new Vector2(.98f, .58f), 19, active ? MapInk : Palette.Brass);
                name.verticalOverflow = tally.verticalOverflow = VerticalWrapMode.Overflow;
                name.alignment = tally.alignment = TextAnchor.MiddleLeft;
                var honours = new List<string>();
                int unplayed = (seat["omens"] as JArray)?.Count ?? 0;
                if (unplayed > 0) honours.Add(unplayed + " dev");
                int knights = (int?)seat["playedWardens"] ?? 0;
                if (knights > 0) honours.Add(knights + (knights == 1 ? " knight" : " knights"));
                if (road == i) honours.Add("Longest Road");
                if (army == i) honours.Add("Largest Army");
                if (honours.Count > 0)
                    Text(string.Join(" · ", honours), row, new Vector2(.28f, .04f), new Vector2(.98f, .32f), 16, active ? Rubric : Palette.Parchment).alignment = TextAnchor.MiddleLeft;
            }
        }

        public void NewGame(bool allBots = false, bool closeMenu = true)
        {
            var config = new JObject
            {
                ["seed"] = "coastal-" + DateTime.UtcNow.Ticks,
                ["targetVp"] = 10, ["layout"] = "balanced", ["firstPlayer"] = 0,
                ["privacy"] = false, ["arms"] = false, ["pvp"] = false,
                ["seats"] = new JArray(
                    Seat(allBots ? "Ash" : "You", "crimson", "skull", allBots),
                    Seat("Marin", "frost", "moon", true),
                    Seat("Rowan", "bone", "eye", true))
            };
            Replace(RulesSession.Create(config), allBots);
            if (closeMenu) CloseMenu();
        }

        private static JObject Seat(string name, string color, string sigil, bool bot) => new JObject
        {
            ["name"] = name, ["color"] = color, ["sigil"] = sigil,
            ["kind"] = bot ? "bot" : "human", ["bot"] = "warlord"
        };

        private void Replace(RulesSession replacement, bool allBots)
        {
            Match?.Dispose();
            Match = replacement;
            lastDice = Match.State["dice"] as JArray;
            demo = allBots;
            AppliedActions = (int)Match.State["actionCount"];
            category = "";
            lines.Clear();
            lines.Add("A new island awaits.");
            table.Build(Match.State);
            Refresh();
            nextBot = Time.unscaledTime + .7f;
        }

        private void Save()
        {
            if (Match == null || demo || AppliedActions == 0) return;
            string temporary = SavePath + ".tmp";
            File.WriteAllText(temporary, Match.Record().ToString(Newtonsoft.Json.Formatting.None));
            if (File.Exists(SavePath)) File.Replace(temporary, SavePath, null);
            else File.Move(temporary, SavePath);
        }

        public void ContinueSavedMatch()
        {
            try
            {
                var replacement = RulesSession.Restore(JObject.Parse(File.ReadAllText(SavePath)));
                Replace(replacement, false);
                lines.Clear();
                lines.Add("Your match has been restored.");
                CloseMenu();
                Refresh();
            }
            catch (Exception error)
            {
                if (menuStatus != null) menuStatus.text = "Could not load the saved match. " + error.Message;
                else AddLog(error.Message);
            }
        }

        public void Dispatch(JToken action)
        {
            if (MenuOpen || action == null || action.Type == JTokenType.Null) return;
            try
            {
                var response = Match.Dispatch(action);
                AppliedActions++;
                foreach (JObject item in (JArray)response["events"]) AddLog(EventText(item));
                category = "";
                table.Refresh(Match.State);
                Refresh();
                Save();
                nextBot = Time.unscaledTime + (demo ? .12f : .8f);
            }
            catch (Exception error) { AddLog(error.Message); }
        }

        private string EventText(JObject item)
        {
            string type = (string)item["type"];
            string name = item["player"] != null ? (string)Match.State["players"][(int)item["player"]]["name"] : "";
            switch (type)
            {
                case "DiceRolled": return name + " rolled " + string.Join(" + ", ((JArray)item["dice"]).Select(x => (string)x)) + ".";
                case "OutpostBuilt": return name + " built a settlement.";
                case "CitadelBuilt": return name + " built a city.";
                case "CausewayBuilt": return name + " built a road.";
                case "OmenBought": return name + " drew a development card.";
                case "GameWon": return name + " won the game!";
                default: return null;
            }
        }

        private void AddLog(string line)
        {
            if (string.IsNullOrWhiteSpace(line)) return;
            lines.Add(line);
            while (lines.Count > 5) lines.RemoveAt(0);
            if (log != null) log.text = string.Join("\n\n", lines.AsEnumerable().Reverse());
        }

        private void Refresh()
        {
            JObject state = Match.State;
            JArray seats = (JArray)state["players"];
            string phase = (string)state["phase"]["kind"];
            int actor = Match.Actor;
            bool ended = phase == "ended";
            Seats(state, seats, actor, ended);
            var current = seats[ended ? (int)state["winner"] : actor];
            turnArms.sprite = Sprite("Generated/Hall/" + (string)current["color"] + "-" + (string)current["sigil"]);
            turnName.text = (string)current["name"];
            status.text = ended ? "Wins the island!" : PhaseText(phase, (string)state["phase"]["step"]);
            var yourHand = (JObject)seats[0]["hand"];
            for (int i = 0; i < ResourcesOrder.Length; i++)
            {
                int count = (int)yourHand[ResourcesOrder[i]];
                handCounts[i].text = count.ToString();
                handCards[i].color = count > 0 ? Color.white : new Color(1, 1, 1, .4f);
            }
            if (state["dice"] is JArray currentDice) lastDice = currentDice;
            bool rolled = lastDice != null;
            for (int i = 0; i < diceFaces.Length; i++)
            {
                diceFaces[i].enabled = rolled;
                if (rolled) diceFaces[i].sprite = Sprite("Generated/Hall/die-" + (int)lastDice[i]);
            }
            diceTotal.text = rolled ? "= " + ((int)lastDice[0] + (int)lastDice[1]) : "No roll yet";
            diceTotal.rectTransform.anchorMin = new Vector2(rolled ? .62f : .05f, .07f);
            log.text = string.Join("\n\n", lines.AsEnumerable().Reverse());
            foreach (Transform child in controls) { child.gameObject.SetActive(false); Destroy(child.gameObject); }
            table.ShowTargets(Array.Empty<JToken>());
            if (ended) { Button("New game", controls, () => NewGame(), 53, Look.Crimson); return; }
            if ((string)seats[actor]["kind"] == "bot") return;
            var legal = Match.Legal.ToList();
            bool placement = phase == "setup" || phase == "move-wraith" || phase == "decree";
            if (placement) table.ShowTargets(legal.Where(HasTarget));
            else if (category != "") table.ShowTargets(legal.Where(x => (string)x["type"] == category && HasTarget(x)));
            if (category != "") Button("Back", controls, () => { category = ""; Refresh(); }, 53, Look.Iron);
            foreach (var group in legal.GroupBy(x => (string)x["type"]))
            {
                if (placement && group.Any(HasTarget)) continue;
                if (category != "" && group.Key != category) continue;
                var actions = group.ToList();
                if (category == "" && (actions.Count > 1 || actions.Any(HasTarget)))
                {
                    string type = group.Key;
                    Button(ActionText(actions[0], false), controls, () => { category = type; Refresh(); });
                }
                else if (!actions.Any(HasTarget))
                    foreach (var value in actions)
                    {
                        var selected = value;
                        string kind = (string)value["type"];
                        Button(ActionText(value, true), controls, () => Dispatch(selected), 62, kind == "RollDice" || kind == "EndTurn" ? Look.Crimson : Look.Paper);
                    }
            }
        }

        private static bool HasTarget(JToken action) => action["vertex"] != null || action["edge"] != null || action["hex"] != null;
        private static string Resource(string key)
        {
            switch (key) { case "wood": return "Lumber"; case "clay": return "Brick"; case "wool": return "Wool"; case "grain": return "Grain"; default: return "Ore"; }
        }

        private static string PhaseText(string phase, string setupStep)
        {
            switch (phase)
            {
                case "setup": return setupStep == "causeway" ? "Connect a starting road" : "Found your settlement";
                case "roll": return "Roll the dice";
                case "discard": return "Choose cards to discard";
                case "move-wraith": return "Move the robber";
                case "steal": return "Choose a player to steal from";
                case "trade": return "Trade offer";
                default: return "Build or trade";
            }
        }

        private string ActionText(JToken action, bool detail)
        {
            switch ((string)action["type"])
            {
                case "RollDice": return "Roll dice";
                case "EndTurn": return "End turn";
                case "BuildCauseway": return "Build road";
                case "BuildOutpost": return "Build settlement";
                case "BuildCitadel": return "Build city";
                case "BuyOmen": return "Buy development card";
                case "PlayWarden": return "Play Knight";
                case "PlayDecree": return "Play Road Building";
                case "PlayHarvestPact": return detail ? "Take " + string.Join(" + ", ((JArray)action["resources"]).Select(x => Resource((string)x))) : "Play Year of Plenty";
                case "PlayBloodTithe": return detail ? "Take all " + Resource((string)action["resource"]) : "Play Monopoly";
                case "BankTrade": return detail ? "Trade " + Resource((string)action["give"]) + " for " + Resource((string)action["receive"]) : "Trade with the bank";
                case "Discard": return detail ? "Discard " + string.Join(", ", ((JObject)action["cards"]).Properties().Select(p => p.Value + " " + Resource(p.Name))) : "Discard cards";
                case "StealFrom": return "Steal from " + (string)Match.State["players"][(int)action["victim"]]["name"];
                case "AckPassDevice": return "Ready";
                default: return "Continue";
            }
        }

        public void OpenMenu()
        {
            if (menu != null) return;
            MenuOpen = true;
            boardHud.SetActive(false);
            diceHud.SetActive(false);
            table.ShowTargets(Array.Empty<JToken>());
            menu = Rect("Menu veil", canvas, Vector2.zero, Vector2.one, new Color(Palette.Oak.r, Palette.Oak.g, Palette.Oak.b, .72f));
            var panel = Panel("Menu panel", menu, new Vector2(.31f, .22f), new Vector2(.69f, .79f));
            Text("Catnight", panel, new Vector2(.04f, .70f), new Vector2(.96f, .985f), 108, Palette.Brass, true).alignment = TextAnchor.MiddleCenter;
            var options = Stack("Menu choices", panel, new Vector2(.13f, .06f), new Vector2(.87f, .72f));
            menuStatus = Text("", panel, new Vector2(.08f, .01f), new Vector2(.92f, .10f), 19, Palette.Parchment);
            menuStatus.alignment = TextAnchor.MiddleCenter;
            Button("Play", options, () => NewGame(), 53, Look.Crimson);
            if (File.Exists(SavePath)) Button("Continue saved match", options, ContinueSavedMatch);
            if (AppliedActions > 0) Button("Return to match", options, CloseMenu);
            Button("Watch a match", options, () => NewGame(true));
            Button("How to play", options, OpenGuide);
            Button("Quit", options, () => { Save(); Application.Quit(); }, 53, Look.Iron);
        }

        public void OpenGuide()
        {
            if (guide != null) return;
            var project = Resources.Load<YarnProject>("Guide/TableGuide");
            if (project == null) throw new InvalidOperationException("The table guide did not import.");
            guide = Rect("Table guide", canvas, Vector2.zero, Vector2.one, Palette.Oak);
            var panel = Sheet("Guide page", guide, new Vector2(.23f, .20f), new Vector2(.77f, .80f));
            Text("How to play", panel, new Vector2(.07f, .78f), new Vector2(.93f, .96f), 46, Rubric, true);
            var body = Text("", panel, new Vector2(.07f, .21f), new Vector2(.93f, .76f), 29, MapInk);
            Button("Back", Stack("Guide controls", panel, new Vector2(.07f, .03f), new Vector2(.36f, .18f)), CloseGuide, 53, Look.Iron);
            var presenter = guide.gameObject.AddComponent<TableGuide>();
            presenter.ShowLine = line => body.text += (body.text.Length == 0 ? "" : "\n\n") + line;
            var guideRunner = guide.gameObject.AddComponent<DialogueRunner>();
            guideRunner.DialoguePresenters = new[] { presenter };
            guideRunner.SetProject(project);
            guideRunner.StartDialogue("TableGuide");
        }

        public void CloseGuide()
        {
            if (guide == null) return;
            guide.gameObject.SetActive(false);
            Destroy(guide.gameObject);
            guide = null;
        }

        private void CloseMenu()
        {
            if (menu != null) { menu.gameObject.SetActive(false); Destroy(menu.gameObject); }
            menu = null;
            menuStatus = null;
            MenuOpen = false;
            boardHud.SetActive(true);
            diceHud.SetActive(true);
            Refresh();
        }

        public CoastalTrail EnterCoast(bool readInput = true)
        {
            if (coast != null || MenuOpen) return coast;
            table.Show(false);
            boardHud.SetActive(false);
            coast = new GameObject("Coastal village").AddComponent<CoastalTrail>();
            coast.transform.SetParent(transform, false);
            try
            {
                coast.Build(readInput);
                if (readInput) { Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }
                return coast;
            }
            catch (Exception error)
            {
                LeaveCoast();
                Debug.LogException(error);
                AddLog("The coast could not be loaded.");
                return null;
            }
        }

        public void LeaveCoast()
        {
            if (coast == null) return;
            coast.gameObject.SetActive(false);
            Destroy(coast.gameObject);
            coast = null;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            table.Show(true);
            boardHud.SetActive(true);
            nextBot = Time.unscaledTime + .7f;
        }

        private void Update()
        {
            if (Match == null) return;
            if (coast != null)
            {
                if (Keyboard.current?.escapeKey.wasPressedThisFrame == true) LeaveCoast();
                return;
            }
            if (Keyboard.current?.escapeKey.wasPressedThisFrame == true)
            {
                if (guide != null) CloseGuide();
                else if (MenuOpen) CloseMenu();
                else OpenMenu();
            }
            if (MenuOpen || (string)Match.State["phase"]["kind"] == "ended") return;
            if (Time.unscaledTime >= nextBot && (string)Match.State["players"][Match.Actor]["kind"] == "bot") Dispatch(Match.Suggest());
            if (Keyboard.current?.spaceKey.wasPressedThisFrame == true && (string)Match.State["players"][Match.Actor]["kind"] == "human")
            {
                var action = Match.Legal.FirstOrDefault(x => (string)x["type"] == "RollDice" || (string)x["type"] == "EndTurn");
                if (action != null) Dispatch(action);
            }
        }

        private void OnDestroy()
        {
            Match?.Dispose(); Match = null;
            foreach (var sprite in sprites) Destroy(sprite);
        }
    }
}
