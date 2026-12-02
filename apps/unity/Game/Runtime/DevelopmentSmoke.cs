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

        private IEnumerator Capture(string name)
        {
            yield return new WaitForEndOfFrame();
            var texture = ScreenCapture.CaptureScreenshotAsTexture();
            Require(texture != null && texture.width > 0, "Screenshot did not render.");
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
                    Require(text.Any(x => x.text.Contains("rolled")), "Dice result missing from the game log.");
                    yield return Capture("playing");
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

            yield return FollowRoute(walker, CoastalTrail.LookoutRoute, "lookout", 60, true);
            yield return SettleCamera(walker, "lookout");
            yield return Capture("coast-lookout");
            yield return FollowRoute(walker, CoastalTrail.LandingRoute, "pier", 30, false);
            Require(walker.transform.position.y > .2f, "The knight reached the pier coordinates below the deck.");
            yield return SettleCamera(walker, "pier");
            yield return Capture("coast-pier");
            app.LeaveCoast();
            yield return null;
            Require((string)app.Match.Snapshot["stateHash"] == matchHash, "The match changed while exploring.");
        }

        private static IEnumerator SettleCamera(CoastWalker walker, string landmark)
        {
            float until = Time.unscaledTime + .6f;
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
