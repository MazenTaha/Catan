#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace Catnight
{
    // Explicit development-player acceptance run; absent from release builds.
    public sealed class DevelopmentSmoke : MonoBehaviour
    {
        private string output;
        private int actions;
        private JObject placements;
        private int tablePicks;
        private int tableMsaa;
        private int bankChecks;
        private bool playerTradeChecked;
        private string failure;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void EnableWhenRequested()
        {
            if (Environment.GetCommandLineArgs().Contains("-catnightSmoke"))
                new GameObject("Catnight acceptance run").AddComponent<DevelopmentSmoke>();
        }

        private IEnumerator Start()
        {
            string[] args = Environment.GetCommandLineArgs();
            int option = Array.IndexOf(args, "-catnightSmokeOutput");
            output = option >= 0 && option + 1 < args.Length ? args[option + 1] : Path.Combine(Application.persistentDataPath, "Acceptance");
            Directory.CreateDirectory(output);
            Application.logMessageReceived += ObserveError;
            Application.runInBackground = true;
            yield return null;
            yield return null;
            var pending = new Stack<IEnumerator>();
            pending.Push(Exercise());
            while (pending.Count > 0)
            {
                var step = pending.Peek();
                try
                {
                    if (!step.MoveNext()) { pending.Pop(); continue; }
                }
                catch (Exception error) { failure ??= error.ToString(); break; }
                if (step.Current is IEnumerator nested) pending.Push(nested);
                else yield return step.Current;
            }
            var report = new JObject
            {
                ["ok"] = failure == null, ["error"] = failure,
                ["actions"] = actions, ["frames"] = Time.frameCount,
                ["coastPlacement"] = placements,
                ["tablePicks"] = tablePicks,
                ["tableMsaa"] = tableMsaa, ["bankTradeChecks"] = bankChecks, ["playerTradeChecked"] = playerTradeChecked,
                ["version"] = Application.unityVersion, ["width"] = Screen.width, ["height"] = Screen.height
            };
            File.WriteAllText(Path.Combine(output, "report.json"), report.ToString());
            Application.logMessageReceived -= ObserveError;
            Application.Quit(failure == null ? 0 : 1);
        }

        private void ObserveError(string message, string stack, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
                failure ??= message + "\n" + stack;
        }

        private static void Require(bool value, string message)
        {
            if (!value) throw new InvalidOperationException(message);
        }

        private IEnumerator Capture(string name, int resolutionScale = 1)
        {
            yield return new WaitForEndOfFrame();
            var texture = ScreenCapture.CaptureScreenshotAsTexture(resolutionScale);
            Require(texture != null && texture.width == Screen.width * resolutionScale &&
                texture.height == Screen.height * resolutionScale, "The screenshot did not render at the requested resolution.");
            File.WriteAllBytes(Path.Combine(output, name + ".png"), texture.EncodeToPNG());
            Destroy(texture);
        }

        private IEnumerator Exercise()
        {
            var app = FindFirstObjectByType<CatnightApp>();
            Require(app != null && app.Match != null && app.MenuOpen, "Title screen did not initialize.");
            app.SaveFileOverride = Path.Combine(output, "match.json");
            var boardArt = new BoardArt();
            Require(boardArt.Has("flora", "Oak") && boardArt.Has("village", "Cottage") &&
                boardArt.Has("village", "Hall") && boardArt.Has("village", "Boat"), "Missing original table models.");
            foreach (string name in new[] { "CoastalCottage", "HearthOak", "BlossomTree", "SlateOutcrop" })
            {
                var model = Resources.Load<GameObject>("Generated/Art/" + name);
                Require(model != null, "Missing original model: " + name);
                Require(model.GetComponentsInChildren<MeshFilter>(true).All(x => x.sharedMesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Color)), "Missing Blender vertex paint: " + name);
                Require(model.GetComponentsInChildren<Renderer>(true).SelectMany(x => x.sharedMaterials).All(x => x.shader.name == "Catnight/Coast Vertex" && x.shader.isSupported), "Incorrect coastal material: " + name);
            }
            yield return Capture("title");
            app.OpenGuide();
            for (int frame = 0; frame < 20; frame++) yield return null;
            var guide = FindObjectsByType<UnityEngine.UI.Text>(FindObjectsSortMode.None)
                .FirstOrDefault(x => x.text.Contains("first player to ten"));
            Require(guide != null && guide.text.Contains("Press Escape"), "The Yarn guide did not display all its controls.");
            Require(guide.preferredHeight <= guide.rectTransform.rect.height, "The guide text was cut off.");
            yield return Capture("guide");
            app.CloseGuide();
            app.NewGame(false);
            yield return null;
            tableMsaa = Camera.main != null && Camera.main.allowMSAA ? QualitySettings.antiAliasing : 1;
            Require(tableMsaa == 4, "The desktop board did not request 4× multisampling.");
            tablePicks = app.GetComponent<TableView>().VerifyTargetPicking();
            Require(tablePicks == 162, "Expected all 54 opening targets to be selectable at three camera angles.");
            VerifyTableBands(app);
            yield return Capture("table-setup");
            yield return ClickTableControl("Rules");
            Require(!app.MenuOpen && !TableControl("Bank").IsInteractable(), "Rules did not open over the match.");
            for (int frame = 0; frame < 20; frame++) yield return null;
            yield return PressTableKeys(UnityEngine.InputSystem.Key.Escape);
            VerifyControlFocus("Rules");
            yield return ClickTableControl("Bank");
            Require(!TableControl("Confirm exchange").IsInteractable(), "Bank allowed an exchange during setup.");
            yield return PressTableKeys(UnityEngine.InputSystem.Key.Tab);
            VerifyControlFocus("Give wood");
            yield return PressTableKeys(UnityEngine.InputSystem.Key.LeftShift, UnityEngine.InputSystem.Key.Tab);
            VerifyControlFocus("Close");
            yield return PressTableKeys(UnityEngine.InputSystem.Key.Escape);
            VerifyControlFocus("Bank");
            yield return PressTableKeys(UnityEngine.InputSystem.Key.Enter);
            VerifyControlFocus("Close");
            yield return PressTableKeys(UnityEngine.InputSystem.Key.Escape);
            VerifyControlFocus("Bank");
            yield return ExerciseTrading(app);
            app.NewGame(true);
            bool sawDice = false;
            while ((string)app.Match.State["phase"]["kind"] != "ended" && actions < 3000)
            {
                string before = (string)app.Match.Snapshot["stateHash"];
                app.Dispatch(app.Match.Suggest());
                Require((string)app.Match.Snapshot["stateHash"] != before, "A legal move did not advance the game.");
                actions++;
                yield return null;
                if (!sawDice && app.Match.State["dice"].Type != JTokenType.Null)
                {
                    sawDice = true;
                    var text = FindObjectsByType<UnityEngine.UI.Text>(FindObjectsSortMode.None);
                    Require(text.Any(x => x.name == "Dice total" && x.text.StartsWith("= ")), "Persistent dice result missing.");
                    yield return Capture("playing");
                    if (Environment.GetCommandLineArgs().Contains("-catnightHighResCapture"))
                        yield return Capture("table-high-res", 2);
                    yield return ClickTableControl("Activity");
                    Require(FindObjectsByType<UnityEngine.UI.Text>(FindObjectsSortMode.None).Any(x => x.text.Contains("rolled")),
                        "Dice result missing from the Activity panel.");
                    yield return ClickTableControl("Close");
                }
                Require(failure == null, "Runtime logged an error: " + failure);
            }
            Require(sawDice && (string)app.Match.State["phase"]["kind"] == "ended", "Complete match did not reach victory.");
            yield return Capture("victory");
            app.NewGame(false);
            Require(app.AppliedActions == 0 && (string)app.Match.State["phase"]["kind"] == "setup", "New match kept old state.");
            for (int i = 0; i < 8; i++) { app.Dispatch(app.Match.Suggest()); yield return null; }
            Require(File.Exists(app.SaveFileOverride), "Match autosave was not written.");
            string savedHash = (string)app.Match.Snapshot["stateHash"];
            app.NewGame(false);
            app.ContinueSavedMatch();
            Require((string)app.Match.Snapshot["stateHash"] == savedHash, "Continue did not restore the saved match.");
            yield return Capture("restored");
            if (Resources.Load<GameObject>("Generated/Heroes/Knight/Knight") != null)
                yield return ExerciseCoast(app);
            Require(Time.frameCount > 20, "Game frames did not advance.");
        }


        private static readonly string[] TableResources = { "wood", "clay", "wool", "grain", "ore" };

        private static UnityEngine.UI.Button TableControl(string name)
        {
            var control = FindObjectsByType<UnityEngine.UI.Button>(FindObjectsSortMode.None)
                .FirstOrDefault(button => button.name == name);
            Require(control != null, "Missing table control: " + name);
            return control;
        }

        private static IEnumerator ClickTableControl(string name)
        {
            yield return new WaitForEndOfFrame();
            var control = TableControl(name);
            Require(control.IsInteractable(), "Disabled table control: " + name);
            Canvas.ForceUpdateCanvases();
            var rect = (RectTransform)control.transform;
            var position = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center));
            var events = UnityEngine.EventSystems.EventSystem.current;
            var click = new UnityEngine.EventSystems.PointerEventData(events) { position = position };
            var hits = new List<UnityEngine.EventSystems.RaycastResult>();
            events.RaycastAll(click, hits);
            Require(hits.Count > 0 && hits[0].gameObject.GetComponentInParent<UnityEngine.UI.Button>() == control,
                $"Table control '{name}' at {position} was obscured by " +
                (hits.Count == 0 ? "an empty raycast." : hits[0].gameObject.name + "."));
            UnityEngine.EventSystems.ExecuteEvents.Execute(control.gameObject, click, UnityEngine.EventSystems.ExecuteEvents.pointerClickHandler);
        }

        private static IEnumerator PressTableKeys(params UnityEngine.InputSystem.Key[] keys)
        {
            var keyboard = UnityEngine.InputSystem.Keyboard.current ??
                UnityEngine.InputSystem.InputSystem.AddDevice<UnityEngine.InputSystem.Keyboard>();
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(keyboard, new UnityEngine.InputSystem.LowLevel.KeyboardState(keys));
            yield return null;
            yield return null;
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(keyboard, new UnityEngine.InputSystem.LowLevel.KeyboardState());
            yield return null;
        }

        private static void VerifyControlFocus(string name)
        {
            var control = TableControl(name);
            Require(UnityEngine.EventSystems.EventSystem.current.currentSelectedGameObject == control.gameObject &&
                control.TryGetComponent<UnityEngine.UI.Outline>(out var outline) && outline.enabled,
                "Missing or invisible keyboard focus on " + name);
        }

        private void VerifyTableBands(CatnightApp app)
        {
            Canvas.ForceUpdateCanvases();
            var view = Camera.main.pixelRect;
            var root = app.transform.Find("Harbor Ledger");
            Require(root != null, "The Harbor Ledger canvas did not initialize.");
            foreach (string name in new[] { "Table header", "Table trays", "Bank supply tray", "Your hand tray",
                "Turn controls", "Bank", "Player trade", "Longest Road", "Largest Army", "Last roll" })
            {
                var rect = root.GetComponentsInChildren<RectTransform>().FirstOrDefault(x => x.name == name);
                Require(rect != null && rect.gameObject.activeInHierarchy, "Missing Harbor Ledger element: " + name);
                var corners = new Vector3[4];
                rect.GetWorldCorners(corners);
                Vector2 min = RectTransformUtility.WorldToScreenPoint(null, corners[0]);
                Vector2 max = RectTransformUtility.WorldToScreenPoint(null, corners[2]);
                Require(min.x >= -.5f && min.y >= -.5f && max.x <= Screen.width + .5f && max.y <= Screen.height + .5f,
                    "Harbor Ledger element escaped the window: " + name);
                Require(max.y <= view.yMin + 1 || min.y >= view.yMax - 1 || min.x >= view.xMax - 1,
                    "HUD obscures the board: " + name);
            }
            VerifyBankCounts(app);
        }

        private static void VerifyBankCounts(CatnightApp app)
        {
            var counts = FindObjectsByType<UnityEngine.UI.Text>(FindObjectsSortMode.None);
            foreach (string key in TableResources)
            {
                var text = counts.FirstOrDefault(x => x.name == "Bank count " + key);
                Require(text != null && text.text == (string)app.Match.State["bank"][key], "Live bank stock mismatch for " + key);
            }
        }

        private static JObject PrepareTradeRecord(CatnightApp app, int rate)
        {
            var config = (JObject)app.Match.Record()["config"].DeepClone();
            foreach (var seat in config["seats"]) seat["kind"] = "human";
            config["firstPlayer"] = 0;
            for (int seed = 0; seed < 8; seed++)
            {
                config["seed"] = "open-table-check-" + rate + "-" + seed;
                using var match = RulesSession.Create(config);
                var harbors = (JArray)match.State["board"]["harbors"];
                var harborVertices = harbors.SelectMany(h => h["vertices"].Values<string>()).ToHashSet();
                var desiredVertices = harbors.Where(h => ((string)h["kind"] == "any") == (rate == 3))
                    .SelectMany(h => h["vertices"].Values<string>()).ToHashSet();
                bool first = true;
                for (int step = 0; step < 460; step++)
                {
                    string phase = (string)match.State["phase"]["kind"];
                    if (phase == "ended") break;
                    if (phase == "main" && match.Actor == 0)
                    {
                        var rates = match.Snapshot["bankRates"][0];
                        if (match.Legal.Any(a => (string)a["type"] == "BankTrade" &&
                            (int)rates[Array.IndexOf(TableResources, (string)a["give"])] == rate) &&
                            (rate != 4 || TradePair(match, out _, out _, out _)))
                            return match.Record();
                    }
                    var move = match.Suggest();
                    if (phase == "setup" && match.Actor == 0 && (string)move["type"] == "PlaceSetupOutpost")
                    {
                        var wanted = first && rate != 4 ? desiredVertices : null;
                        move = match.Legal.FirstOrDefault(a => wanted != null
                            ? wanted.Contains((string)a["vertex"]) : !harborVertices.Contains((string)a["vertex"])) ?? move;
                        first = false;
                    }
                    if (move == null || move.Type == JTokenType.Null) break;
                    match.Dispatch(move);
                }
            }
            throw new InvalidOperationException("Could not prepare a legal " + rate + ":1 exchange fixture.");
        }

        private static bool TradePair(RulesSession match, out string give, out string want, out int partner)
        {
            var seats = (JArray)match.State["players"];
            foreach (string offered in TableResources)
            {
                if ((int)seats[0]["hand"][offered] == 0) continue;
                for (int i = 1; i < seats.Count; i++)
                    foreach (string requested in TableResources)
                        if (requested != offered && (int)seats[i]["hand"][requested] > 0)
                        {
                            give = offered; want = requested; partner = i;
                            return true;
                        }
            }
            give = want = null; partner = -1;
            return false;
        }

        private void LoadTableRecord(CatnightApp app, JObject record)
        {
            File.WriteAllText(app.SaveFileOverride, record.ToString(Newtonsoft.Json.Formatting.None));
            app.ContinueSavedMatch();
            Require(app.Match.Actor == 0 && (string)app.Match.State["phase"]["kind"] == "main", "Trade fixture did not restore.");
        }

        private IEnumerator ExerciseTrading(CatnightApp app)
        {
            JObject standard = null;
            foreach (int rate in new[] { 4, 3, 2 })
            {
                var record = PrepareTradeRecord(app, rate);
                if (rate == 4) standard = record;
                LoadTableRecord(app, record);
                yield return null;
                VerifyTableBands(app);
                var rates = app.Match.Snapshot["bankRates"][0];
                var exchange = app.Match.Legal.First(a => (string)a["type"] == "BankTrade" &&
                    (int)rates[Array.IndexOf(TableResources, (string)a["give"])] == rate);
                string give = (string)exchange["give"];
                string receive = (string)exchange["receive"];
                int givenStock = (int)app.Match.State["bank"][give];
                int receivedStock = (int)app.Match.State["bank"][receive];
                yield return ClickTableControl("Bank");
                yield return ClickTableControl("Give " + give);
                Require(!TableControl("Receive " + give).IsInteractable(), "Bank allowed an exchange of identical resources.");
                yield return ClickTableControl("Receive " + receive);
                Require(FindObjectsByType<UnityEngine.UI.Text>(FindObjectsSortMode.None)
                    .Any(x => x.text.Contains(rate + " ") && x.text.Contains(" for 1 ")), "Bank rate was not shown.");
                if (rate == 3) yield return Capture("bank-trade");
                yield return ClickTableControl("Confirm exchange");
                Require((int)app.Match.State["bank"][give] == givenStock + rate &&
                    (int)app.Match.State["bank"][receive] == receivedStock - 1, "Bank trade did not apply the displayed rate.");
                VerifyBankCounts(app);
                bankChecks++;
            }
            LoadTableRecord(app, standard);
            yield return null;
            Require(TradePair(app.Match, out string giveKey, out string wantKey, out int partner), "No funded player trade fixture.");
            var seats = (JArray)app.Match.State["players"];
            int beforeGive = (int)seats[0]["hand"][giveKey], beforeWant = (int)seats[0]["hand"][wantKey];
            var supplyBefore = app.Match.State["bank"].DeepClone();
            yield return ClickTableControl("Build");
            var road = GameObject.Find("Build Road");
            var roadPrices = (JObject)app.Match.Snapshot["buildPrices"]["BuildCauseway"];
            Require(road != null && roadPrices.Count == 2, "Missing building prices.");
            foreach (var price in roadPrices.Properties())
            {
                int shortage = (int)price.Value - (int)seats[0]["hand"][price.Name];
                string expected = shortage > 0 ? price.Value + " · short " + shortage : price.Value.ToString();
                Require(road.GetComponentsInChildren<UnityEngine.UI.Text>().Any(text =>
                    text.name == "Resource amount " + price.Name && text.text == expected), "Build price or shortage did not match the match state.");
            }
            yield return Capture("build-options");
            yield return ClickTableControl("Close");
            yield return ClickTableControl("Player trade");
            Require(!TableControl("Send offer").IsInteractable(), "An empty offer could be submitted.");
            yield return ClickTableControl("Offer to " + partner);
            yield return ClickTableControl("Add offer " + giveKey);
            Require(!TableControl("Add request " + giveKey).IsInteractable(), "The same resource was allowed on both sides.");
            yield return ClickTableControl("Add request " + wantKey);
            yield return ClickTableControl("Send offer");
            Require(app.Match.Actor == partner, "The offer went to the wrong player.");
            yield return ClickTableControl("Counteroffer");
            yield return ClickTableControl("Add offer " + wantKey);
            yield return ClickTableControl("Add request " + giveKey);
            yield return ClickTableControl("Send counteroffer");
            Require(app.Match.Actor == 0 && app.Match.State["phase"]["offer"]["counterOf"] != null, "Counteroffer was not addressed back.");
            var gives = GameObject.Find("Give side").GetComponentsInChildren<UnityEngine.UI.Text>();
            var takes = GameObject.Find("Receive side").GetComponentsInChildren<UnityEngine.UI.Text>();
            Require(gives.Any(text => text.text == "You give") && gives.Any(text => text.name == "Resource amount " + giveKey) &&
                takes.Any(text => text.text == "You receive") && takes.Any(text => text.name == "Resource amount " + wantKey),
                "Incoming offer showed the wrong side of the trade.");
            yield return Capture("player-trade");
            yield return ClickTableControl("Accept offer");
            Require((string)app.Match.State["phase"]["kind"] == "main", "Accepted trade did not return to normal play.");
            seats = (JArray)app.Match.State["players"];
            Require((int)seats[0]["hand"][giveKey] == beforeGive - 1 && (int)seats[0]["hand"][wantKey] == beforeWant + 1 &&
                JToken.DeepEquals(supplyBefore, app.Match.State["bank"]), "Player trade changed the bank or moved the wrong cards.");
            playerTradeChecked = true;
            VerifyBankCounts(app);
            yield return ClickTableControl("Longest Road");
            yield return Capture("awards");
            yield return ClickTableControl("Close");
            yield return Capture("open-table");
            var seatDetails = app.GetComponentsInChildren<UnityEngine.UI.Text>().Where(text => text.name == "Seat detail").ToArray();
            Require(seatDetails.Length == ((JArray)app.Match.State["players"]).Count &&
                seatDetails.All(text => text.cachedTextGenerator.vertexCount > 4), "The compact scoreboard clipped a player's status.");
        }

        private IEnumerator ExerciseCoast(CatnightApp app)
        {
            for (int i = 0; i < 20 && app.Match.State["dice"].Type == JTokenType.Null; i++)
            {
                app.Dispatch(app.Match.Suggest());
                yield return null;
            }
            var dice = app.Match.State["dice"] as JArray;
            Require(dice != null, "Could not roll dice before walking.");
            string expectedTotal = "= " + ((int)dice[0] + (int)dice[1]);
            string matchHash = (string)app.Match.Snapshot["stateHash"];
            var coast = app.EnterCoast(false);
            Require(coast != null && coast.Walker != null, "Could not open the coastal walking view.");
            Require(coast.ProtectedBuildings == 8 && coast.CheckedTrees >= 26 && coast.RejectedScenery > 0,
                $"Coastal placement coverage is incomplete ({coast.ProtectedBuildings} buildings, {coast.CheckedTrees} trees, {coast.RejectedScenery} rejected).");
            var placementIssue = coast.FindSceneryConflict();
            placements = new JObject
            {
                ["buildings"] = coast.ProtectedBuildings, ["trees"] = coast.CheckedTrees,
                ["rejected"] = coast.RejectedScenery, ["firstConflict"] = placementIssue
            };
            Require(placementIssue == null, placementIssue);
            var walker = coast.Walker;
            var direction = new Vector3(14, 0, 11).normalized;
            for (int i = 0; i < 8; i++) { walker.Step(Vector3.zero, false, false, 1f / 60f); yield return null; }
            Require(walker.IsGrounded, "The knight spawn has no ground support.");
            var coastDice = FindObjectsByType<UnityEngine.UI.Text>(FindObjectsSortMode.None)
                .FirstOrDefault(x => x.name == "Dice total");
            Require(coastDice != null && coastDice.text == expectedTotal, "The rolled total disappeared in the walking view.");
            yield return Capture("coast-village");
            Vector3 start = walker.transform.position;
            for (int i = 0; i < 60; i++) { walker.Step(direction, false, false, 1f / 60f); yield return null; }
            float walk = Vector3.Distance(start, walker.transform.position);
            walker.ResetPosition(start);
            for (int i = 0; i < 60; i++) { walker.Step(direction, false, true, 1f / 60f); yield return null; }
            float crouch = Vector3.Distance(start, walker.transform.position);
            Require(walker.IsCrouching, "Crouch did not change the player capsule.");
            yield return Capture("coast-crouch");
            walker.ResetPosition(start);
            for (int i = 0; i < 60; i++) { walker.Step(direction, true, false, 1f / 60f); yield return null; }
            float run = Vector3.Distance(start, walker.transform.position);
            Require(run > 3.7f && walk > 1.2f && crouch > .5f && run > walk && walk > crouch,
                $"Movement distances out of order: sprint {run:F2}, walk {walk:F2}, crouch {crouch:F2}.");

            Vector3 approach = CoastalTrail.Ground(new Vector2(35, 25), .06f);
            Vector3 summit = CoastalTrail.Ground(new Vector2(43, 25));
            walker.ResetPosition(approach);
            for (int step = 0; step < 200 && walker.transform.position.x < 42.0f; step++)
            {
                walker.Step(Vector3.right, true, false, 1f / 60f);
                yield return null;
            }
            Require(walker.IsGrounded && walker.transform.position.x > approach.x + 6.5f &&
                Mathf.Abs(walker.transform.position.y - summit.y) < .3f,
                "The uphill trail did not support the running knight.");
            yield return Capture("coast-uphill");

            yield return FollowRoute(walker, CoastalTrail.PastureRoute, "pasture", 60, false);
            walker.LookToward(-19, 14);
            yield return SettleCamera(walker, "pasture");
            var sheep = FindObjectsByType<CoastSheep>(FindObjectsSortMode.None);
            Require(coast.FlockSize == 8 && sheep.Length == 8, "The articulated sheep flock is missing.");
            Transform grazingHead = CoastHorse.Bone(sheep[0].gameObject, "Head");
            Quaternion firstPose = grazingHead.localRotation;
            yield return new WaitForSeconds(.28f);
            Require(Quaternion.Angle(firstPose, grazingHead.localRotation) > .1f, "The sheep pose is frozen.");
            yield return Capture("coast-pasture");

            walker.ResetPosition(coast.VillageStart);
            walker.LookToward(92, 13);
            walker.Step(Vector3.zero, false, false, 1f / 30f);
            Require(walker.ToggleMount() && walker.IsMounted, "The knight could not mount the horse.");
            Vector3 ridingStart = walker.transform.position;
            for (int i = 0; i < 120; i++)
            {
                walker.Step(direction, true, false, 1f / 60f);
                Require(walker.SaddleGap < .025f, "The rider slipped off the animated saddle.");
                yield return null;
                if (i == 97) yield return Capture("coast-riding");
            }
            Require(Vector3.Distance(ridingStart, walker.transform.position) > 10 && walker.IsGrounded,
                "The mounted knight could not gallop down the village trail.");
            Require(!walker.ToggleMount(), "The knight dismounted at full speed.");
            yield return SettleCamera(walker, "mounted trail");
            Require(walker.ToggleMount() && !walker.IsMounted, "The knight could not dismount on clear ground.");

            walker.ResetPosition(CoastalTrail.Ground(new Vector2(-13.6f, 19.7f), .045f));
            walker.Step(Vector3.zero, false, false, 1f / 30f);
            Require(walker.ToggleMount() && walker.IsMounted, "The pasture horse could not be mounted.");
            for (int i = 0; i < 4; i++) walker.Step(Vector3.zero, false, false, 1f / 60f);
            Require(walker.ToggleMount() && !walker.IsMounted, "The pasture horse did not allow a safe dismount.");

            yield return FollowRoute(walker, CoastalTrail.ForestRoute, "woodland", 60, true);
            walker.LookToward(-55, 11);
            yield return SettleCamera(walker, "woodland");
            yield return Capture("coast-woodland");

            yield return FollowRoute(walker, CoastalTrail.LookoutRoute, "lookout", 60, true);
            walker.LookToward(49, 12);
            yield return SettleCamera(walker, "lookout");
            yield return Capture("coast-lookout");
            yield return FollowRoute(walker, CoastalTrail.LandingRoute, "pier", 30, false);
            Require(walker.transform.position.y > .2f, "The knight reached the pier coordinates below the deck.");
            walker.LookToward(-57, 15);
            yield return SettleCamera(walker, "pier");
            yield return Capture("coast-pier");
            app.LeaveCoast();
            yield return null;
            Require((string)app.Match.Snapshot["stateHash"] == matchHash, "The match changed while exploring.");
        }

        private static IEnumerator SettleCamera(CoastWalker walker, string landmark)
        {
            float until = Time.unscaledTime + (walker.IsMounted ? 1.05f : .6f);
            do
            {
                walker.Step(Vector3.zero, false, false, Time.deltaTime);
                yield return null;
            } while (Time.unscaledTime < until);
            var camera = FindObjectsByType<Camera>(FindObjectsSortMode.None).First(x => x.isActiveAndEnabled);
            Vector3 torso = camera.WorldToViewportPoint(walker.transform.position + Vector3.up * 1.3f);
            Require(torso.z > .7f && torso.x > .05f && torso.x < .95f && torso.y > .05f && torso.y < .95f,
                $"The camera lost the knight after stopping at the {landmark}.");
        }

        private static IEnumerator FollowRoute(CoastWalker walker, IReadOnlyList<Vector2> points, string name, int frequency, bool run)
        {
            float dt = 1f / frequency;
            float speed = run ? CoastWalker.RunningSpeed : CoastWalker.WalkingSpeed;
            walker.ResetPosition(CoastalTrail.Ground(points[0], .06f));
            for (int i = 1; i < points.Count; i++)
            {
                int limit = Mathf.CeilToInt((Vector2.Distance(points[i - 1], points[i]) / speed * 1.6f + 1f) * frequency);
                int grounded = 0, steps = 0;
                for (; steps < limit; steps++)
                {
                    Vector3 before = walker.transform.position;
                    Vector2 offset = points[i] - new Vector2(before.x, before.z);
                    if (offset.sqrMagnitude < .0625f) break;
                    walker.Step(new Vector3(offset.x, 0, offset.y).normalized, run, false, dt);
                    Require(Vector3.Distance(before, walker.transform.position) < .5f, $"The knight snapped on the {name} trail.");
                    if (walker.IsGrounded) grounded++;
                    if (steps % 24 == 0) yield return null;
                }
                Require(steps < limit && grounded >= steps * .90f,
                    $"The {name} trail did not remain walkable on the way to waypoint {i}.");
            }
        }
    }
}
#endif
