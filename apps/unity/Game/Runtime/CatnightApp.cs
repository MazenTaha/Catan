using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using Yarn.Unity;

namespace Catnight
{
    public sealed partial class CatnightApp : MonoBehaviour
    {
        public RulesSession Match { get; private set; }
        public int AppliedActions { get; private set; }
        public bool MenuOpen { get; private set; }
        private TableView table;
        private RectTransform canvas, menu, seatList;
        private RectTransform guide;
        private CanvasGroup guideUnderlay;
        private UnityEngine.UI.Selectable guideOpener;
        private RectTransform coastHud;
        private GameObject boardHud, diceHud;
        private CoastalTrail coast;
        private JArray lastDice;
        private UnityEngine.UI.Text status, diceTotal, menuStatus;
        private UnityEngine.UI.Text coastArea, coastAction;
        private readonly UnityEngine.UI.Image[] diceFaces = new UnityEngine.UI.Image[2];
        private readonly UnityEngine.UI.Image[] handCards = new UnityEngine.UI.Image[5];
        private readonly UnityEngine.UI.Text[] handCounts = new UnityEngine.UI.Text[5];
        private readonly List<Sprite> sprites = new List<Sprite>();
        private readonly Dictionary<string, Sprite> spriteCache = new Dictionary<string, Sprite>();
        private static readonly string[] ResourcesOrder = { "wood", "clay", "wool", "grain", "ore" };
        private Font bodyFont;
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

        private UnityEngine.UI.Text Text(string label, Transform parent, Vector2 min, Vector2 max, int size, Color color, Font font = null)
        {
            var rect = Rect(label, parent, min, max);
            var text = rect.gameObject.AddComponent<UnityEngine.UI.Text>();
            text.font = font ?? bodyFont;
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
            ClearPanel();
            tablePanel = TablePanel.None;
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
            if (MenuOpen || guide != null || action == null || action.Type == JTokenType.Null) return;
            try
            {
                var response = Match.Dispatch(action);
                AppliedActions++;
                foreach (JObject item in (JArray)response["events"]) AddLog(EventText(item));
                category = "";
                string type = (string)action["type"];
                bool tradePending = (string)Match.State["phase"]["kind"] == "trade";
                bool closesPanel = (tablePanel == TablePanel.Bank && type == "BankTrade" && (int)action["player"] == Viewer) ||
                    (tablePanel == TablePanel.Trade || tablePanel == TablePanel.Counter) && !tradePending ||
                    tablePanel == TablePanel.Build || tablePanel == TablePanel.Cards || tablePanel == TablePanel.Choices;
                if (closesPanel)
                {
                    tablePanel = TablePanel.None;
                    ClearPanel();
                }
                else if (tablePanel == TablePanel.Counter && type == "RespondTrade")
                    tablePanel = TablePanel.Trade;
                table.Refresh(Match.State);
                Refresh();
                if (closesPanel) RestorePanelFocus();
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
                case "BankTraded": return $"{name} traded {item["giveCount"]} {Resource((string)item["give"])} for {item["receiveCount"]} {Resource((string)item["receive"])}.";
                case "TradeProposed": return PlayerName((int)item["offer"]["proposer"]) + " made a trade offer.";
                case "TradeCountered": return name + " sent a counteroffer.";
                case "TradeDeclined": return name + " declined the offer.";
                case "TradeClosed": return (string)item["reason"] == "cancelled" ? "Offer withdrawn." : "No one accepted the offer.";
                case "TradeCompleted":
                    string proposer = PlayerName((int)item["proposer"]);
                    string accepter = PlayerName((int)item["accepter"]);
                    return accepter == "You" ? "You traded with " + proposer + "." : proposer + " traded with " + accepter + ".";
                case "LongestCausewayChanged":
                    return (int?)item["holder"] is int roadHolder ? PlayerName(roadHolder) + " claimed Longest Road." : "Longest Road is unclaimed.";
                case "GreatestHostChanged":
                    return (int?)item["holder"] is int armyHolder ? PlayerName(armyHolder) + " claimed Largest Army." : "Largest Army is unclaimed.";
                case "GameWon": return name + " won the game!";
                default: return null;
            }
        }

        private void AddLog(string line)
        {
            if (string.IsNullOrWhiteSpace(line)) return;
            lines.Add(line);
            while (lines.Count > 5) lines.RemoveAt(0);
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
                case "decree": return "Place a free road";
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
                case "YieldDuel": return "Yield duel";
                case "PlayManUp": return "Challenge " + PlayerName((int)action["target"]);
                default: return "Continue";
            }
        }

        public void OpenMenu()
        {
            if (menu != null) return;
            ClearPanel();
            tablePanel = TablePanel.None;
            MenuOpen = true;
            boardHud.SetActive(false);
            diceHud.SetActive(false);
            table.ShowTargets(Array.Empty<JToken>());
            menu = Box("Menu backdrop", canvas, 0, 0, 1, 1);
            TableImage(menu, new Color(.035f, .049f, .065f, .76f), true, false);
            var panel = TablePanelFace("Main menu", menu, .32f, .20f, .68f, .80f);
            TableText("Catnight", panel, .08f, .78f, .92f, .98f, 74, TableGold, TextAnchor.MiddleCenter, bodyFont);
            TableText("Build, trade and settle the island", panel, .08f, .715f, .92f, .793f, 23, TableMuted, TextAnchor.MiddleCenter);
            var choices = new List<(string label, Action action)>();
            if (AppliedActions > 0) choices.Add(("Return to match", CloseMenu));
            if (File.Exists(SavePath)) choices.Add(("Continue saved match", ContinueSavedMatch));
            choices.Add(("New game", () => NewGame()));
            choices.Add(("Watch a match", () => NewGame(true)));
            choices.Add(("How to play", OpenGuide));
            choices.Add(("Quit", () => { Save(); Application.Quit(); }));
            for (int i = 0; i < choices.Count; i++)
            {
                float y = .594f - .092f * i;
                var choice = choices[i];
                TableButton(choice.label, panel, .142f, y, .858f, y + .077f, choice.action, accent: i == 0);
            }
            menuStatus = TableText("", panel, .08f, .016f, .92f, .122f, 18, TableWarning, TextAnchor.MiddleCenter, wrap: true);
        }

        public void OpenGuide()
        {
            if (guide != null) return;
            var project = Resources.Load<YarnProject>("Guide/TableGuide");
            if (project == null) throw new InvalidOperationException("The table guide did not import.");
            guideOpener = EventSystem.current?.currentSelectedGameObject?.GetComponent<UnityEngine.UI.Selectable>();
            var underlay = menu != null ? menu.gameObject : boardHud;
            guideUnderlay = underlay.GetComponent<CanvasGroup>() ?? underlay.AddComponent<CanvasGroup>();
            guideUnderlay.interactable = false;
            table.ShowTargets(Array.Empty<JToken>());
            guide = Box("Table guide", canvas, 0, 0, 1, 1);
            TableImage(guide, TableBase, true, false);
            var panel = TablePanelFace("Guide page", guide, .17f, .08f, .83f, .92f);
            TableText("How to play", panel, .065f, .845f, .935f, .967f, 55, TableGold, font: bodyFont);
            var body = TableText("", panel, .065f, .142f, .935f, .84f, 26, TableInk, TextAnchor.UpperLeft, wrap: true);
            TableButton("Back", panel, .065f, .038f, .27f, .11f, CloseGuide);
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
            if (guideUnderlay != null) guideUnderlay.interactable = true;
            guideUnderlay = null;
            if (!MenuOpen) Refresh();
            if (guideOpener != null && guideOpener.IsInteractable()) guideOpener.Select();
            guideOpener = null;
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
                var panel = TablePanelFace("Coast HUD", canvas, .755f, .035f, .982f, .139f);
                Bounds((RectTransform)diceHud.transform, new Vector2(.018f, .035f), new Vector2(.17f, .089f));
                coastHud = (RectTransform)panel.parent;
                coastArea = TableText("", panel, .06f, .50f, .94f, .95f, 26, TableGold, TextAnchor.MiddleCenter, bold: true);
                coastAction = TableText("", panel, .06f, .08f, .94f, .47f, 22, TableInk, TextAnchor.MiddleCenter);
                RefreshCoastHud();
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
            if (coastHud != null) Destroy(coastHud.gameObject);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            table.Show(true);
            PlaceTableDice();
            boardHud.SetActive(true);
            nextBot = Time.unscaledTime + .7f;
        }

        private void RefreshCoastHud()
        {
            var walker = coast.Walker;
            coastArea.text = coast.AreaName;
            coastAction.text = walker.IsMounted ? (walker.CanDismount ? "E  Dismount · Shift  Gallop" : "Slow down to dismount") :
                walker.CanMount ? "E  Mount horse" : "Esc  Return to table";
        }

        private void Update()
        {
            if (Match == null) return;
            var keyboard = Keyboard.current;
            if (coast != null)
            {
                if (keyboard?.escapeKey.wasPressedThisFrame == true) LeaveCoast();
                else RefreshCoastHud();
                return;
            }
            if (keyboard?.escapeKey.wasPressedThisFrame == true)
            {
                if (guide != null) CloseGuide();
                else if (MenuOpen) CloseMenu();
                else if (tablePanel != TablePanel.None) ClosePanel();
                else if (category != "") { category = ""; Refresh(); }
                else OpenMenu();
                return;
            }
            if (keyboard?.tabKey.wasPressedThisFrame == true)
                MoveTableFocus(keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed);
            if (MenuOpen || guide != null || (string)Match.State["phase"]["kind"] == "ended") return;
            if (Time.unscaledTime >= nextBot && (string)Match.State["players"][Match.Actor]["kind"] == "bot") Dispatch(Match.Suggest());
            if (tablePanel == TablePanel.None && category == "" && keyboard?.spaceKey.wasPressedThisFrame == true && (string)Match.State["players"][Match.Actor]["kind"] == "human")
            {
                var action = Match.Legal.FirstOrDefault(x => (string)x["type"] == "RollDice" || (string)x["type"] == "EndTurn");
                if (action != null) Dispatch(action);
            }
        }

        private void OnDestroy()
        {
            Match?.Dispose(); Match = null;
            foreach (var sprite in sprites) Destroy(sprite);
            if (roundedTexture != null) Destroy(roundedTexture);
            if (ledgerIconAtlas != null) Destroy(ledgerIconAtlas);
        }
    }
}
