using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

namespace Catnight
{
    public sealed partial class CatnightApp
    {
        private enum TablePanel { None, Bank, Trade, Counter, Build, Cards, Choices, Awards, Activity }

        private static readonly Color TableInk = Palette.Hex("#F5F1E8");
        private static readonly Color TableMuted = Palette.Hex("#B5CCCD");
        private static readonly Color TableGold = Palette.Hex("#F2C58D");
        private static readonly Color TableAccent = Palette.Hex("#9AE0CF");
        private static readonly Color TableAccentInk = Palette.Hex("#122C2B");
        private static readonly Color TableBase = Palette.Hex("#101C21");
        private static readonly Color TableSurface = Palette.Hex("#1A3037");
        private static readonly Color TableBorder = Palette.Hex("#38545B");
        private static readonly Color TableRaised = Palette.Hex("#254049");
        private static readonly Color TableWarning = Palette.Hex("#FFD0B1");
        private static readonly Color TableInset = Palette.Hex("#13262D");
        private static readonly Color TableFocus = Palette.Hex("#BDF7EC");
        private const float DeskLeft = .751f;
        private const float DeskRight = .982f;
        private const float DeskBottom = .386f;

        private UnityEngine.UI.Text handCaption, bankCaption, longestRoad, largestArmy;
        private readonly UnityEngine.UI.Text[] bankCounts = new UnityEngine.UI.Text[5];
        private readonly UnityEngine.UI.Button[] dock = new UnityEngine.UI.Button[5];
        private UnityEngine.UI.Text dockPrimaryLabel;
        private RectTransform panelVeil;
        private UnityEngine.UI.Selectable panelOpener;
        private CanvasGroup tableControls;
        private Sprite rounded;
        private Texture2D roundedTexture;
        private Texture2D ledgerIconAtlas;
        private Font sans;
        private TablePanel tablePanel;
        private JToken[] currentLegal = Array.Empty<JToken>();
        private Action primaryAction;

        private RectTransform Box(string name, Transform parent, float left, float bottom, float right, float top)
            => Rect(name, parent, new Vector2(left, bottom), new Vector2(right, top));

        private static void Bounds(RectTransform rect, Vector2 min, Vector2 max)
        {
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        private void CreateRoundedSprite()
        {
            const int size = 48;
            const int radius = 16;
            roundedTexture = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = "Ledger rounded corner" };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Max(0, radius - Mathf.Min(x + .5f, size - x - .5f));
                    float dy = Mathf.Max(0, radius - Mathf.Min(y + .5f, size - y - .5f));
                    float alpha = Mathf.Clamp01(radius + .5f - Mathf.Sqrt(dx * dx + dy * dy));
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255));
                }
            roundedTexture.SetPixels32(pixels);
            roundedTexture.Apply(false, true);
            rounded = UnityEngine.Sprite.Create(roundedTexture, new UnityEngine.Rect(0, 0, size, size), new Vector2(.5f, .5f),
                100, 0, SpriteMeshType.FullRect, Vector4.one * radius);
            sprites.Add(rounded);
        }

        private Sprite[] CreateLedgerIcons()
        {
            // Short strokes drawn on a 32-unit grid, with transparency around every sprite.
            var paths = new[]
            {
                new[] { new[] { 3, 15, 16, 27, 29, 15 }, new[] { 7, 18, 7, 5, 25, 5, 25, 18 },
                    new[] { 13, 5, 13, 13, 19, 13, 19, 5 } },
                new[] { new[] { 11, 22, 25, 22, 25, 5, 11, 5, 11, 22 }, new[] { 8, 10, 4, 12, 7, 27, 20, 25 },
                    new[] { 15, 13, 21, 13 }, new[] { 18, 10, 18, 16 } },
                new[] { new[] { 3, 21, 16, 28, 29, 21, 3, 21 }, new[] { 4, 5, 28, 5 },
                    new[] { 8, 18, 8, 9 }, new[] { 16, 18, 16, 9 }, new[] { 24, 18, 24, 9 } },
                new[] { new[] { 4, 21, 27, 21, 22, 26 }, new[] { 27, 21, 22, 16 },
                    new[] { 28, 10, 5, 10, 10, 15 }, new[] { 5, 10, 10, 5 } },
                new[] { new[] { 7, 7, 17, 7, 15, 16, 24, 16, 24, 25 },
                    new[] { 4, 7, 7, 10, 10, 7, 7, 4, 4, 7 }, new[] { 21, 25, 24, 28, 27, 25, 24, 22, 21, 25 } },
                new[] { new[] { 5, 5, 26, 5 }, new[] { 8, 9, 24, 9, 22, 16, 24, 20, 19, 27,
                    16, 24, 11, 25, 11, 20, 6, 15, 9, 12, 15, 15 } },
            };
            const int size = 48;
            int width = size * paths.Length;
            ledgerIconAtlas = new Texture2D(width, size, TextureFormat.RGBA32, false)
                { name = "Harbor Ledger action icons", wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[width * size];
            var icons = new Sprite[paths.Length];
            for (int i = 0; i < paths.Length; i++)
            {
                for (int y = 0; y < size; y++)
                    for (int x = 0; x < size; x++)
                    {
                        var point = new Vector2(x + .5f, y + .5f) * (32f / size);
                        float distance = float.MaxValue;
                        foreach (var path in paths[i])
                            for (int j = 2; j < path.Length; j += 2)
                            {
                                var start = new Vector2(path[j - 2], path[j - 1]);
                                var span = new Vector2(path[j], path[j + 1]) - start;
                                float along = Mathf.Clamp01(Vector2.Dot(point - start, span) / span.sqrMagnitude);
                                distance = Mathf.Min(distance, (point - start - along * span).sqrMagnitude);
                            }
                        byte alpha = (byte)Mathf.RoundToInt(255 * Mathf.Clamp01(1.425f - Mathf.Sqrt(distance)));
                        pixels[y * width + i * size + x] = new Color32(255, 255, 255, alpha);
                    }
                icons[i] = UnityEngine.Sprite.Create(ledgerIconAtlas, new UnityEngine.Rect(i * size, 0, size, size),
                    new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect);
                sprites.Add(icons[i]);
            }
            ledgerIconAtlas.SetPixels32(pixels);
            ledgerIconAtlas.Apply(false, true);
            return icons;
        }

        private UnityEngine.UI.Image TableImage(RectTransform rect, Color color, bool raycast = false, bool corners = true)
        {
            var image = rect.gameObject.AddComponent<UnityEngine.UI.Image>();
            image.color = color;
            image.raycastTarget = raycast;
            if (corners)
            {
                image.sprite = rounded;
                image.type = UnityEngine.UI.Image.Type.Sliced;
            }
            return image;
        }

        private RectTransform TablePanelFace(string name, Transform parent, float left, float bottom, float right, float top,
            Color? color = null, Color? border = null)
        {
            var rect = Box(name, parent, left, bottom, right, top);
            TableImage(rect, border ?? TableBorder);
            var inner = Box("Fill", rect, 0, 0, 1, 1);
            inner.offsetMin = new Vector2(1.5f, 1.5f);
            inner.offsetMax = new Vector2(-1.5f, -1.5f);
            TableImage(inner, color ?? TableSurface);
            return inner;
        }

        private UnityEngine.UI.Text TableText(string label, Transform parent, float left, float bottom, float right, float top,
            int size = 22, Color? color = null, TextAnchor alignment = TextAnchor.MiddleLeft, Font font = null, bool bold = false,
            bool wrap = false)
        {
            var text = Text(label, parent, new Vector2(left, bottom), new Vector2(right, top), size, color ?? TableInk, font ?? sans);
            text.alignment = alignment;
            text.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = Mathf.Min(size, 16);
            text.resizeTextMaxSize = size;
            text.horizontalOverflow = wrap ? HorizontalWrapMode.Wrap : HorizontalWrapMode.Overflow;
            return text;
        }

        private UnityEngine.UI.Button TableButton(string label, Transform parent, float left, float bottom, float right, float top,
            Action action, bool accent = false, bool enabled = true, bool selected = false, int fontSize = 21)
        {
            var rect = Box(label, parent, left, bottom, right, top);
            bool light = accent || selected;
            var image = TableImage(rect, light ? TableAccent : TableRaised, true);
            image.pixelsPerUnitMultiplier = 1.75f;
            var control = rect.gameObject.AddComponent<TableControlButton>();
            control.ShowFocusWith(TableFocus);
            var colors = control.colors;
            colors.normalColor = light ? Color.white : new Color(.87f, .92f, .96f);
            colors.highlightedColor = light ? new Color(1, .95f, .83f) : Color.white;
            colors.selectedColor = new Color(1, .99f, .93f);
            colors.pressedColor = new Color(.77f, .79f, .81f);
            colors.disabledColor = new Color(.48f, .54f, .61f);
            colors.fadeDuration = .1f;
            control.colors = colors;
            control.targetGraphic = image;
            control.onClick.AddListener(() =>
            {
                control.Select();
                action();
            });
            control.interactable = enabled;
            TableText(label, rect, .055f, .08f, .945f, .92f, fontSize, light ? TableAccentInk : TableInk,
                TextAnchor.MiddleCenter, bold: accent || selected);
            return control;
        }

        private void BuildInterface()
        {
            var ui = new GameObject("Harbor Ledger", typeof(Canvas), typeof(UnityEngine.UI.CanvasScaler), typeof(UnityEngine.UI.GraphicRaycaster));
            ui.transform.SetParent(transform, false);
            ui.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = ui.GetComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = .33f;
            canvas = ui.GetComponent<RectTransform>();
            sans = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var display = Resources.Load<Font>("Generated/Fonts/IMFellEnglishSC-Regular") ?? bodyFont;
            CreateRoundedSprite();
            var icons = CreateLedgerIcons();

            if (EventSystem.current == null)
                new GameObject("Player interface input", typeof(EventSystem), typeof(InputSystemUIInputModule));
            var hud = Box("Table HUD", canvas, 0, 0, 1, 1);
            boardHud = hud.gameObject;
            tableControls = hud.gameObject.AddComponent<CanvasGroup>();

            // Leave an actual window in the canvas for the table camera and its pointer input.
            var top = Box("Table header", hud, 0, TableView.ViewTop, 1, 1);
            TableImage(top, TableBase, true, false);
            TableImage(Box("Left margin", hud, 0, TableView.ViewBottom, TableView.ViewLeft, TableView.ViewTop), TableBase, true, false);
            TableImage(Box("Desk background", hud, TableView.ViewRight, 0, 1, TableView.ViewTop), TableBase, true, false);
            var bottom = Box("Table trays", hud, 0, 0, TableView.ViewRight, TableView.ViewBottom);
            TableImage(bottom, TableBase, true, false);

            var header = Box("Game navigation", top, TableView.ViewLeft, .52f, DeskRight, .975f);
            TableText("Catnight", header, .003f, .08f, .24f, .94f, 48, TableGold, font: display);
            bool coastAvailable = Resources.Load<GameObject>("Generated/Heroes/Knight/Knight") != null &&
                Resources.Load<GameObject>("Generated/Heroes/Horse/Horse") != null;
            var nav = Box("Navigation group", header, coastAvailable ? .604f : .718f, .16f, .998f, .88f);
            TableButton("Menu", nav, 0, 0, coastAvailable ? .199f : .293f, 1, OpenMenu, fontSize: 19);
            TableButton("Activity", nav, coastAvailable ? .214f : .313f, 0, coastAvailable ? .429f : .647f, 1,
                () => OpenPanel(TablePanel.Activity), fontSize: 19);
            if (coastAvailable)
                TableButton("Explore coast", nav, .444f, 0, .786f, 1, () => EnterCoast(), fontSize: 19);
            TableButton("Rules", nav, coastAvailable ? .801f : .667f, 0, 1, 1, OpenGuide, fontSize: 19);
            TableImage(Box("Navigation divider", top, 0, .493f, 1, .501f), TableBorder, corners: false);
            seatList = Box("Standings", top, TableView.ViewLeft, .055f, DeskRight, .468f);

            var actionBar = TablePanelFace("Turn controls", hud, DeskLeft, DeskBottom, DeskRight, TableView.ViewTop);
            status = TableText("", actionBar, .043f, .818f, .656f, .978f, 35, font: display, wrap: true);
            (string Label, float Left, float Bottom, float Right, float Top)[] buttons =
            {
                ("Build", .043f, .675f, .488f, .797f), ("Dev cards", .512f, .675f, .957f, .797f),
                ("Bank", .043f, .531f, .488f, .653f), ("Player trade", .512f, .531f, .957f, .653f),
                ("End turn", .043f, .382f, .957f, .506f),
            };
            for (int i = 0; i < dock.Length; i++)
            {
                int index = i;
                var button = buttons[i];
                dock[i] = TableButton(button.Label, actionBar, button.Left, button.Bottom, button.Right, button.Top,
                    () => DockAction(index), accent: i == 4);
                if (i < 4) LabelWithIcon(dock[i], icons[i], .23f, false);
            }
            dockPrimaryLabel = dock[4].GetComponentInChildren<UnityEngine.UI.Text>();

            TableImage(Box("Bank divider", actionBar, .043f, .346f, .957f, .350f), TableBorder, corners: false);
            var bank = Box("Bank supply tray", actionBar, .043f, .039f, .957f, .328f);
            TableText("Bank supply", bank, 0, .756f, .51f, .997f, 22, bold: true);
            bankCaption = TableText("", bank, .44f, .756f, 1, .997f, 16, TableMuted, TextAnchor.MiddleRight);
            for (int i = 0; i < ResourcesOrder.Length; i++) BankStockSlot(bank, i);

            var hand = TablePanelFace("Your hand tray", bottom, TableView.ViewLeft / TableView.ViewRight, .489f, 1, .942f);
            TableText("Your hand", hand, .017f, .49f, .144f, .93f, 22, bold: true);
            handCaption = TableText("", hand, .017f, .077f, .144f, .505f, 16, TableMuted);
            for (int i = 0; i < ResourcesOrder.Length; i++) HandSlot(hand, i);

            var awards = Box("Awards bar", bottom, TableView.ViewLeft / TableView.ViewRight, .102f, 1, .431f);
            longestRoad = AwardPill(awards, "Longest Road", 0, .285f, icons[4]);
            largestArmy = AwardPill(awards, "Largest Army", .296f, .581f, icons[5]);

            var result = TablePanelFace("Last roll", canvas, 0, 0, 1, 1, TableInset);
            diceHud = result.parent.gameObject;
            PlaceTableDice();
            for (int i = 0; i < diceFaces.Length; i++)
                diceFaces[i] = Picture("Die", result, new Vector2(.037f + i * .285f, .11f), new Vector2(.297f + i * .285f, .89f), "Generated/Hall/die-1");
            diceTotal = TableText("Dice total", result, .61f, .06f, .98f, .94f, 25, TableInk, TextAnchor.MiddleCenter, bold: true);
        }

        private void PlaceTableDice()
        {
            Bounds((RectTransform)diceHud.transform,
                new Vector2(Mathf.Lerp(DeskLeft, DeskRight, .668f), Mathf.Lerp(DeskBottom, TableView.ViewTop, .842f)),
                new Vector2(Mathf.Lerp(DeskLeft, DeskRight, .961f), Mathf.Lerp(DeskBottom, TableView.ViewTop, .955f)));
        }

        private UnityEngine.UI.Text AwardPill(Transform parent, string title, float left, float right, Sprite icon)
        {
            var button = TableButton(title, parent, left, .07f, right, .93f, () => OpenPanel(TablePanel.Awards), fontSize: 20);
            LabelWithIcon(button, icon, .16f, true);
            return TableText("", button.transform, .16f, .05f, .963f, .50f, 16, TableMuted);
        }

        private void LabelWithIcon(UnityEngine.UI.Button button, Sprite sprite, float labelLeft, bool award)
        {
            var icon = Box("Action icon", button.transform, .055f, .25f, labelLeft - .036f, .75f);
            var image = TableImage(icon, award ? TableGold : TableInk, corners: false);
            image.sprite = sprite;
            image.preserveAspect = true;
            var label = button.GetComponentInChildren<UnityEngine.UI.Text>();
            Bounds(label.rectTransform, new Vector2(labelLeft, award ? .47f : .08f), new Vector2(.966f, .96f));
            label.alignment = TextAnchor.MiddleLeft;
            if (award) label.fontStyle = FontStyle.Bold;
        }

        private void HandSlot(Transform parent, int resource)
        {
            float x = .15f + resource * .1685f;
            string key = ResourcesOrder[resource];
            var slot = Box("Hand " + Resource(key), parent, x, .135f, x + .159f, .865f);
            TableImage(slot, TableRaised).pixelsPerUnitMultiplier = 2f;
            handCards[resource] = Picture("Resource art", slot, new Vector2(.04f, .145f), new Vector2(.26f, .855f), "Generated/Cards/" + key);
            TableText(Resource(key), slot, .275f, .06f, .748f, .94f, 19, TableInk);
            var count = TableText("0", slot, .75f, .06f, .947f, .94f, 23, TableInk, TextAnchor.MiddleRight, bold: true);
            count.name = "Hand count " + key;
            handCounts[resource] = count;
        }

        private void BankStockSlot(Transform parent, int resource)
        {
            string key = ResourcesOrder[resource];
            float x = .202f * resource;
            var slot = Box("Bank " + Resource(key), parent, x, 0, x + .192f, .707f);
            TableImage(slot, TableRaised).pixelsPerUnitMultiplier = 2f;
            Picture("Resource art", slot, new Vector2(.17f, .465f), new Vector2(.83f, .955f), "Generated/Cards/" + key);
            var count = TableText("0", slot, .08f, .181f, .92f, .465f, 21, TableInk, TextAnchor.MiddleCenter, bold: true);
            count.name = "Bank count " + key;
            bankCounts[resource] = count;
            TableText(Resource(key), slot, .035f, .012f, .965f, .239f, 14, TableMuted, TextAnchor.MiddleCenter);
        }

        private void Seats(JObject state, JArray seats, int actor, bool ended)
        {
            ClearChildren(seatList);
            float width = 1f / seats.Count;
            int currentPlayer = (int)state["currentPlayer"];
            int? road = (int?)state["longestCauseway"]?["holder"];
            int? army = (int?)state["greatestHost"]?["holder"];
            int roadLength = road.HasValue ? (int)state["longestCauseway"]["lengths"][road.Value] : 0;
            longestRoad.text = road.HasValue ? $"{seats[road.Value]["name"]}  ·  {roadLength} roads  ·  +2 VP" : "Unclaimed  ·  5 connected roads";
            largestArmy.text = army.HasValue ? $"{seats[army.Value]["name"]}  ·  {seats[army.Value]["playedWardens"]} Knights  ·  +2 VP" : "Unclaimed  ·  3 played Knights";
            for (int i = 0; i < seats.Count; i++)
            {
                var seat = seats[i];
                bool current = !ended && currentPlayer == i;
                bool responding = !ended && actor == i && actor != currentPlayer;
                var row = TablePanelFace("Seat " + i, seatList, i * width, .055f, (i + 1) * width - .01f, .945f,
                    current ? TableRaised : TableSurface, current ? TableAccent : TableBorder);
                Picture("Coat of arms", row, new Vector2(.035f, .095f), new Vector2(.23f, .905f),
                    "Generated/Hall/" + (string)seat["color"] + "-" + (string)seat["sigil"]);
                TableText((string)seat["name"], row, .23f, .49f, .73f, .987f, 22, bold: true, wrap: true);
                int cards = ((JObject)seat["hand"]).Properties().Sum(p => (int)p.Value);
                string detail = current ? "On turn" : responding ? "Responding" : cards + (cards == 1 ? " card" : " cards");
                var seatDetail = TableText(detail, row, .23f, .01f, .73f, .525f, 17, current ? TableAccent : TableMuted);
                seatDetail.name = "Seat detail";
                TableText(Match.Snapshot["scores"][i] + " VP", row, .72f, .07f, .958f, .93f, 20, TableInk,
                    TextAnchor.MiddleRight, bold: true);
            }
        }

        private static void ClearChildren(Transform root)
        {
            foreach (Transform child in root)
            {
                child.gameObject.SetActive(false);
                Destroy(child.gameObject);
            }
        }

        private int Viewer
        {
            get
            {
                var seats = (JArray)Match.State["players"];
                if ((string)seats[Match.Actor]["kind"] == "human") return Match.Actor;
                for (int i = 0; i < seats.Count; i++)
                    if ((string)seats[i]["kind"] == "human") return i;
                return 0;
            }
        }

        private int BankRate(int resource) => (int)Match.Snapshot["bankRates"][Viewer][resource];
        private JObject ViewerHand => (JObject)Match.State["players"][Viewer]["hand"];

        private void UpdateTrays()
        {
            var bank = (JObject)Match.State["bank"];
            var yourHand = ViewerHand;
            int total = 0;
            for (int i = 0; i < ResourcesOrder.Length; i++)
            {
                string key = ResourcesOrder[i];
                int count = (int)yourHand[key];
                total += count;
                handCounts[i].text = count.ToString();
                handCards[i].color = count > 0 ? Color.white : new Color(1, 1, 1, .55f);
                bankCounts[i].text = ((int)bank[key]).ToString();
            }
            handCaption.text = total + (total == 1 ? " card" : " cards");
            bool hasGeneric = Enumerable.Range(0, ResourcesOrder.Length).Any(i => BankRate(i) == 3);
            bool hasSpecialty = Enumerable.Range(0, ResourcesOrder.Length).Any(i => BankRate(i) == 2);
            bankCaption.text = hasSpecialty && hasGeneric ? "2:1 / 3:1 harbor" :
                hasSpecialty ? "2:1 specialty" : hasGeneric ? "3:1 harbor" : "4:1 standard";
        }

        private void Refresh()
        {
            JObject state = Match.State;
            var seats = (JArray)state["players"];
            string phase = (string)state["phase"]["kind"];
            int actor = Match.Actor;
            bool ended = phase == "ended";
            bool human = (string)seats[actor]["kind"] == "human";
            Seats(state, seats, actor, ended);
            UpdateTrays();
            UpdateDice(state);

            currentLegal = human && !ended ? Match.Legal.ToArray() : Array.Empty<JToken>();
            var targets = Array.Empty<JToken>();
            primaryAction = null;
            string primary = "Waiting";
            string instruction = PhaseText(phase, (string)state["phase"]["step"]);
            var roll = FindAction("RollDice");
            var endTurn = FindAction("EndTurn");
            if (ended)
            {
                instruction = (string)seats[(int)state["winner"]]["name"] + " wins";
                primary = "New game";
                primaryAction = () => NewGame();
            }
            else if (phase == "trade")
            {
                instruction = human ? "Trade offer for " + (string)seats[actor]["name"] : (string)seats[actor]["name"] + " is responding";
                primary = human ? "Respond" : "View offer";
                primaryAction = () => OpenPanel(TablePanel.Trade);
            }
            else if (!human)
                instruction = (string)seats[actor]["name"] + " · " + instruction;
            else if (!string.IsNullOrEmpty(category))
            {
                targets = currentLegal.Where(a => (string)a["type"] == category && HasTarget(a)).ToArray();
                instruction = category == "BuildCauseway" ? "Choose a road edge" :
                    category == "BuildCitadel" ? "Choose a settlement" : "Choose a settlement site";
                primary = "Cancel placement";
                primaryAction = () => { category = ""; Refresh(); };
            }
            else if (roll != null || endTurn != null)
            {
                var action = roll ?? endTurn;
                instruction = "Your turn";
                primary = ActionText(action, false);
                primaryAction = () => Dispatch(action);
            }
            else if (currentLegal.Any(HasTarget))
            {
                targets = currentLegal.Where(HasTarget).ToArray();
                primary = "Choose on board";
            }
            else if (currentLegal.Length > 0)
            {
                primary = phase == "discard" ? "Discard cards" : phase == "steal" ? "Choose player" : "Continue";
                primaryAction = () => OpenPanel(TablePanel.Choices);
            }

            status.text = instruction;
            dock[0].interactable = endTurn != null && string.IsNullOrEmpty(category);
            dock[1].interactable = human && (phase == "main" || phase == "roll") && string.IsNullOrEmpty(category);
            dock[2].interactable = true;
            dock[3].interactable = endTurn != null && string.IsNullOrEmpty(category);
            dock[4].interactable = primaryAction != null;
            dockPrimaryLabel.text = primary;
            dock[4].name = primary;
            table.ShowTargets(MenuOpen || tablePanel != TablePanel.None ? Array.Empty<JToken>() : targets);
            if (tablePanel != TablePanel.None) DrawPanel();
        }

        private void UpdateDice(JObject state)
        {
            if (state["dice"] is JArray currentDice) lastDice = currentDice;
            bool rolled = lastDice != null;
            for (int i = 0; i < diceFaces.Length; i++)
            {
                diceFaces[i].enabled = rolled;
                if (rolled) diceFaces[i].sprite = Sprite("Generated/Hall/die-" + (int)lastDice[i]);
            }
            diceTotal.text = rolled ? "= " + ((int)lastDice[0] + (int)lastDice[1]) : "No roll";
            diceTotal.rectTransform.anchorMin = new Vector2(rolled ? .607f : .06f, .06f);
        }

        private void DockAction(int index)
        {
            switch (index)
            {
                case 0: OpenPanel(TablePanel.Build); break;
                case 1: OpenPanel(TablePanel.Cards); break;
                case 2: OpenPanel(TablePanel.Bank); break;
                case 3: OpenPanel(TablePanel.Trade); break;
                case 4: primaryAction?.Invoke(); break;
            }
        }

        private JToken FindAction(string type) => currentLegal.FirstOrDefault(a => (string)a["type"] == type);

        private void OpenPanel(TablePanel kind)
        {
            if (panelVeil == null)
                panelOpener = EventSystem.current?.currentSelectedGameObject?.GetComponent<UnityEngine.UI.Selectable>();
            tablePanel = kind;
            table.ShowTargets(Array.Empty<JToken>());
            if (kind == TablePanel.Bank)
                SetInitialBankSelection();
            if (kind == TablePanel.Trade)
                ResetTradeSelection();
            DrawPanel();
        }

        private void ClearPanel()
        {
            if (panelVeil == null) return;
            panelVeil.gameObject.SetActive(false);
            Destroy(panelVeil.gameObject);
            panelVeil = null;
            tableControls.interactable = true;
        }

        private void ClosePanel()
        {
            tablePanel = TablePanel.None;
            ClearPanel();
            Refresh();
            RestorePanelFocus();
        }

        private void RestorePanelFocus()
        {
            var opener = panelOpener;
            panelOpener = null;
            if (opener != null && opener.isActiveAndEnabled && opener.IsInteractable())
                opener.Select();
        }

        private void MoveTableFocus(bool backward)
        {
            Transform root = guide != null ? guide : menu != null ? menu : panelVeil != null ? panelVeil : boardHud.transform;
            var controls = root.GetComponentsInChildren<UnityEngine.UI.Selectable>()
                .Where(control => control.isActiveAndEnabled && control.IsInteractable())
                .OrderByDescending(control => Mathf.RoundToInt(control.transform.position.y / 4f))
                .ThenBy(control => control.transform.position.x).ToArray();
            if (controls.Length == 0 || EventSystem.current == null) return;
            var selected = EventSystem.current.currentSelectedGameObject;
            int index = Array.FindIndex(controls, control => control.gameObject == selected);
            int next = index < 0 ? (backward ? controls.Length - 1 : 0) :
                (index + (backward ? -1 : 1) + controls.Length) % controls.Length;
            var target = controls[next];
            target.Select();
            var scroll = target.GetComponentInParent<UnityEngine.UI.ScrollRect>();
            if (scroll == null || !scroll.vertical || scroll.viewport == null) return;
            Canvas.ForceUpdateCanvases();
            var view = scroll.viewport.rect;
            float hidden = scroll.content.rect.height - view.height;
            if (hidden <= 0) return;
            var bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(scroll.viewport, target.transform);
            float correction = bounds.max.y > view.yMax ? view.yMax - bounds.max.y :
                bounds.min.y < view.yMin ? view.yMin - bounds.min.y : 0;
            scroll.verticalNormalizedPosition = Mathf.Clamp01(scroll.verticalNormalizedPosition - correction / hidden);
        }

        private void DrawPanel()
        {
            var selected = EventSystem.current?.currentSelectedGameObject;
            string focus = selected != null && panelVeil != null && selected.transform.IsChildOf(panelVeil) ? selected.name : "Close";
            ClearPanel();
            tableControls.interactable = false;
            panelVeil = Box("Table dialog backdrop", canvas, 0, 0, 1, 1);
            TableImage(panelVeil, new Color(.035f, .049f, .065f, .63f), true, false);
            string title = tablePanel switch
            {
                TablePanel.Bank => "Bank trade",
                TablePanel.Trade => (string)Match.State["phase"]["kind"] == "trade" ? "Trade offer" : "Player trade",
                TablePanel.Counter => "Counteroffer",
                TablePanel.Build => "Build",
                TablePanel.Cards => "Development cards",
                TablePanel.Choices => PhaseText((string)Match.State["phase"]["kind"], null),
                TablePanel.Awards => "Awards",
                _ => "Activity",
            };
            bool compose = tablePanel == TablePanel.Trade || tablePanel == TablePanel.Counter;
            float bottom = compose ? .205f : tablePanel == TablePanel.Activity ? .26f : .235f;
            float top = compose ? .795f : .765f;
            var frame = TablePanelFace(title, panelVeil, .226f, bottom, .774f, top);
            TableText(title, frame, .044f, .846f, .79f, .98f, 38, TableInk, font: bodyFont);
            var close = TableButton("Close", frame, .833f, .874f, .96f, .965f, ClosePanel, fontSize: 19);
            TableImage(Box("Dialog divider", frame, .044f, .836f, .96f, .839f), TableBorder, corners: false);
            var body = Box("Dialog content", frame, .044f, .053f, .96f, .815f);
            switch (tablePanel)
            {
                case TablePanel.Bank: RenderBank(body); break;
                case TablePanel.Trade:
                case TablePanel.Counter: RenderTrade(body); break;
                case TablePanel.Build: RenderBuild(body); break;
                case TablePanel.Cards: RenderActionList(body, currentLegal.Where(IsDevelopmentAction)); break;
                case TablePanel.Choices: RenderActionList(body, currentLegal.Where(a => !HasTarget(a))); break;
                case TablePanel.Awards: RenderAwards(body); break;
                case TablePanel.Activity:
                    TableText(string.Join("\n\n", lines.AsEnumerable().Reverse()), body, 0, 0, 1, 1, 23, TableInk,
                        TextAnchor.UpperLeft, wrap: true);
                    break;
            }
            var selectedAgain = frame.GetComponentsInChildren<UnityEngine.UI.Button>()
                .FirstOrDefault(button => button.name == focus && button.interactable);
            EventSystem.current?.SetSelectedGameObject((selectedAgain ?? close).gameObject);
        }

        private static bool IsDevelopmentAction(JToken action)
            => ((string)action["type"]).StartsWith("Play", StringComparison.Ordinal);

        private void RenderActionList(Transform body, IEnumerable<JToken> available)
        {
            var actions = available.ToList();
            if (actions.Count == 0)
            {
                TableText(tablePanel == TablePanel.Cards ? "No development cards can be played right now." :
                    "There are no actions available.", body, 0, .70f, 1, 1, 24, TableMuted, wrap: true);
                return;
            }
            var list = Box("Available actions", body, 0, 0, 1, 1);
            var viewport = Box("Scrolling area", list, 0, 0, 1, 1);
            viewport.gameObject.AddComponent<UnityEngine.UI.RectMask2D>();
            TableImage(viewport, TableSurface, true, false);
            var content = Stack("Options", viewport, new Vector2(0, 1), Vector2.one);
            content.pivot = new Vector2(.5f, 1);
            content.gameObject.AddComponent<UnityEngine.UI.ContentSizeFitter>().verticalFit = UnityEngine.UI.ContentSizeFitter.FitMode.PreferredSize;
            var scroll = list.gameObject.AddComponent<UnityEngine.UI.ScrollRect>();
            scroll.viewport = viewport;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.movementType = UnityEngine.UI.ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 38;
            foreach (var action in actions)
            {
                var button = TableButton(ActionText(action, true), content, 0, 0, 1, 1, () => Dispatch(action));
                var layout = button.gameObject.AddComponent<UnityEngine.UI.LayoutElement>();
                layout.preferredHeight = layout.minHeight = 57;
            }
        }

        private void RenderBuild(Transform body)
        {
            string[] types = { "BuildCauseway", "BuildOutpost", "BuildCitadel", "BuyOmen" };
            string[] labels = { "Road", "Settlement", "City", "Development card" };
            string[] supplies = { "causeways", "outposts", "citadels" };
            var hand = ViewerHand;
            var supply = Match.State["players"][Viewer]["supply"];
            var prices = Match.Snapshot["buildPrices"];
            TableText("Piece", body, .024f, .885f, .24f, .995f, 19, TableMuted);
            TableText("Resource cost", body, .25f, .885f, .76f, .995f, 19, TableMuted);
            for (int i = 0; i < types.Length; i++)
            {
                string type = types[i];
                var legal = FindAction(type);
                var cost = (JObject)prices[type];
                int missing = 0;
                bool isCard = i == types.Length - 1;
                float y = .69f - .22f * i;
                var row = TablePanelFace("Build " + labels[i], body, 0, y, 1, y + .183f);
                TableText(labels[i], row, .022f, .065f, .235f, .935f, 23, bold: true, wrap: true);
                int column = 0;
                foreach (string key in ResourcesOrder)
                {
                    int needed = (int?)cost[key] ?? 0;
                    if (needed == 0) continue;
                    int shortBy = Mathf.Max(0, needed - (int)hand[key]);
                    missing += shortBy;
                    float x = .24f + .132f * column++;
                    ResourceChip(row, key, needed, x, .11f, x + .125f, .89f, shortBy);
                }
                bool exhausted = isCard ? ((JArray)Match.State["omenDeck"]).Count == 0 : (int)supply[supplies[i]] == 0;
                string reason = exhausted ? (isCard ? "Deck empty" : "No pieces left") : missing > 0 ? "Missing resources" : "No legal spot";
                var button = TableButton(isCard ? "Buy card" : "Place",
                    row, .781f, legal == null ? .35f : .14f, .973f, .86f, () =>
                    {
                        if (HasTarget(legal)) { category = type; ClosePanel(); }
                        else Dispatch(legal);
                    }, enabled: legal != null);
                button.name = "Choose " + type;
                if (legal == null)
                    TableText(reason, row, .778f, .015f, .977f, .355f, 16, TableWarning, TextAnchor.MiddleCenter);
            }
        }

        private void ResourceChip(Transform parent, string key, int count, float left, float bottom, float right, float top, int shortBy = 0)
        {
            var chip = Box(Resource(key) + " cost or quantity", parent, left, bottom, right, top);
            var face = TableImage(chip, shortBy > 0 ? Palette.Hex("#51362F") : TableInset);
            face.pixelsPerUnitMultiplier = 2f;
            Picture("Resource art", chip, new Vector2(.05f, .105f), new Vector2(.34f, .895f), "Generated/Cards/" + key);
            TableText(Resource(key), chip, .38f, .49f, .97f, .96f, 16, TableInk);
            var quantity = TableText(shortBy > 0 ? $"{count} · short {shortBy}" : count.ToString(),
                chip, .38f, .04f, .97f, .51f, 16, shortBy > 0 ? TableWarning : TableMuted);
            quantity.name = "Resource amount " + key;
        }

        private void RenderAwards(Transform body)
        {
            var state = Match.State;
            var seats = (JArray)state["players"];
            TableText("Player", body, 0, .82f, .40f, .98f, 21, TableMuted, bold: true);
            TableText("Connected roads", body, .43f, .82f, .70f, .98f, 21, TableMuted, bold: true);
            TableText("Knights played", body, .73f, .82f, 1, .98f, 21, TableMuted, bold: true);
            for (int i = 0; i < seats.Count; i++)
            {
                float y = .68f - .138f * i;
                var row = TablePanelFace("Award standings " + i, body, 0, y, 1, y + .125f);
                string road = state["longestCauseway"]["lengths"][i].ToString();
                string army = ((int?)seats[i]["playedWardens"] ?? 0).ToString();
                if ((int?)state["longestCauseway"]["holder"] == i) road += "  ·  +2 VP";
                if ((int?)state["greatestHost"]["holder"] == i) army += "  ·  +2 VP";
                TableText((string)seats[i]["name"], row, .025f, .04f, .40f, .96f, 22, bold: true);
                TableText(road, row, .43f, .04f, .70f, .96f, 22, TableGold);
                TableText(army, row, .73f, .04f, .98f, .96f, 22, TableGold);
            }
            TableText("Longest Road starts at 5 connected roads. Largest Army starts at 3 played Knights.",
                body, 0, .015f, 1, .14f, 20, TableMuted, wrap: true);
        }
    }
}
