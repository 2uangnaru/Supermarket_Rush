using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using SupermarketRush.Core;
using SupermarketRush.Core.EndlessRush;
using SupermarketRush.Mobile;
using SupermarketRush.Presentation;

namespace SupermarketRush.EditorTools
{
    // Editor-only deterministic visual capture & optical metric audit for Endless Rush.
    // Captures exact Punch Hole Left 1080x2340 (top safe-area inset 132px) + secondary device sizes
    // without touching user PlayerPrefs or Campaign runtime components.
    [InitializeOnLoad]
    public static class EndlessRushVisualCapture
    {
        const string Flag = "rush.er.vcapture";
        const string BestKey = "rush.endless.best.v1";
        const string TutKey = "rush.endless.tutorial.v1";
        const string SaleTutKey = "rush.endless.sale-tutorial.v1";
        const string JourneyKey = "rush.progress.v1.production";
        const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static;

        static MobilePrototype app;
        static Camera cam;
        static RenderTexture rt;
        static Texture2D tex;
        static bool begun, done;
        static string failure = "";
        static double started;
        static readonly StringBuilder metrics = new StringBuilder();

        static EndlessRushVisualCapture()
        {
            if (!SessionState.GetBool(Flag, false)) return;
            EditorApplication.update += Tick;
            Application.logMessageReceived += (msg, stack, type) =>
            {
                if (type == LogType.Error || type == LogType.Exception)
                    Fail(msg + "\n" + stack);
            };
        }

        [MenuItem("Supermarket Rush/Endless Rush/Capture Visual QA Suite")]
        public static void Run()
        {
            var args = Environment.GetCommandLineArgs();
            int idx = Array.IndexOf(args, "-erCaptureOut");
            string outDir = idx >= 0 && idx + 1 < args.Length
                ? args[idx + 1]
                : Path.Combine(Application.dataPath, "..", "Temp", "er_visual_capture");
            int modeIdx = Array.IndexOf(args, "-erCaptureMode");
            string mode = modeIdx >= 0 && modeIdx + 1 < args.Length ? args[modeIdx + 1] : "full";

            Directory.CreateDirectory(outDir);
            SessionState.SetString(Flag + ".out", outDir);
            SessionState.SetString(Flag + ".mode", mode);
            SessionState.SetString(Flag + ".product", PlayerSettings.productName);
            SessionState.SetInt(Flag + ".pref", EditorPrefs.GetInt(MobilePrototype.PlaytestCatalogPref, -1));
            PlayerSettings.productName = "SupermarketRush ER VisualCapture " + System.Diagnostics.Process.GetCurrentProcess().Id;
            EditorPrefs.SetInt(MobilePrototype.PlaytestCatalogPref, (int)CatalogChoice.Production);

            PlayerPrefs.DeleteAll();
            PlayerPrefs.SetInt(IntroPlan.SeenKey, 1);
            PlayerPrefs.SetInt(JourneyKey, 12);
            PlayerPrefs.SetInt(TutKey, 1);
            PlayerPrefs.SetInt(SaleTutKey, 1);
            PlayerPrefs.Save();

            failure = "";
            begun = done = false;
            started = 0;
            SessionState.SetBool(Flag, true);
            try { PlayModeWindow.SetCustomRenderingResolution(1080, 2340, "Punch Hole Left 1080x2340"); }
            catch (Exception e) { Debug.LogWarning("[ERCapture] SetCustomRenderingResolution: " + e.Message); }
            EditorSceneManager.OpenScene("Assets/Scenes/MobilePrototype.unity");
            EditorApplication.update += Tick;
            EditorApplication.isPlaying = true;
        }

        static void Tick()
        {
            if (!EditorApplication.isPlaying)
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode || (!begun && failure == "")) return;
                Finish();
                return;
            }
            if (started == 0) started = EditorApplication.timeSinceStartup;
            if (EditorApplication.timeSinceStartup - started > 300) Fail("timeout");
            if (failure != "" || done) { begun = true; EditorApplication.isPlaying = false; return; }
            if (app == null) app = UnityEngine.Object.FindFirstObjectByType<MobilePrototype>();
            if (app == null) return;
            Set("appFocused", true);
            if (begun) return;
            begun = true;
            app.StartCoroutine(CaptureAll());
        }

        static FieldInfo Field(object o, string name) => o.GetType().GetField(name, Any);
        static T Get<T>(object o, string name) => (T)Field(o, name).GetValue(o);
        static T Get<T>(string name) => Get<T>(app, name);
        static void Set(object o, string name, object val) => Field(o, name).SetValue(o, val);
        static void Set(string name, object val) => Set(app, name, val);
        static object Call(string name, params object[] args) => typeof(MobilePrototype).GetMethod(name, Any).Invoke(app, args);
        static void Fail(string msg) { if (failure == "") failure = msg; }

        static IEnumerator SetupView(int w, int h, int topInset, int bottomInset, int leftInset = 0, int rightInset = 0)
        {
            try { PlayModeWindow.SetCustomRenderingResolution((uint)w, (uint)h, $"Capture {w}x{h}"); }
            catch (Exception) { }
            if (cam == null)
            {
                cam = new GameObject("ER Capture Camera").AddComponent<Camera>();
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = Color.black;
                cam.orthographic = true;
                cam.nearClipPlane = 0.01f;
                cam.farClipPlane = 10f;
                cam.enabled = false;
            }
            if (rt != null) rt.Release();
            rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
            tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            cam.targetTexture = rt;
            var canvas = Get<Canvas>("canvas");
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = 1f;

            yield return null;
            yield return null;
            ApplySimulatedSafeArea(w, h, topInset, bottomInset, leftInset, rightInset);
            yield return null;
            yield return null;
        }

        static void ApplySimulatedSafeArea(int w, int h, int topInset, int bottomInset, int leftInset = 0, int rightInset = 0)
        {
            var safe = Get<RectTransform>("safe");
            var layout = Get<MobileResponsiveLayout>("layout");
            if (safe == null) return;
            float x0 = (float)leftInset / w;
            float y0 = (float)bottomInset / h;
            float x1 = (float)(w - rightInset) / w;
            float y1 = (float)(h - topInset) / h;

            if (layout != null) layout.enabled = false;
            safe.anchorMin = new Vector2(x0, y0);
            safe.anchorMax = new Vector2(x1, y1);
            safe.offsetMin = Vector2.zero;
            safe.offsetMax = Vector2.zero;
            Canvas.ForceUpdateCanvases();

            // Trigger ER layout refresh cleanly
            Set("erReferenceAspect", -1f);
            if (Get<string>("screen") == "endless-game") Call("ERRefreshReferenceLayout");
            else if (Get<string>("screen") == "endless-lobby") { Call("ERRefreshLobbyLayout"); Call("ERPinNav"); }
            Canvas.ForceUpdateCanvases();
        }

        static void Shoot(string outDir, string name)
        {
            Canvas.ForceUpdateCanvases();
            cam.Render();
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;
            string path = Path.Combine(outDir, name + ".png");
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Debug.Log("[ERCapture] Saved " + name + ".png (" + rt.width + "x" + rt.height + ")");
        }

        static Rect ScreenRect(RectTransform r)
        {
            if (r == null) return Rect.zero;
            var corners = new Vector3[4];
            r.GetWorldCorners(corners);
            Vector2 bl = cam.WorldToScreenPoint(corners[0]);
            Vector2 tr = cam.WorldToScreenPoint(corners[2]);
            return new Rect(bl.x, bl.y, tr.x - bl.x, tr.y - bl.y);
        }

        static RectTransform FindNode(string name)
        {
            var canvas = Get<Canvas>("canvas");
            return canvas == null ? null : canvas.GetComponentsInChildren<RectTransform>(false).LastOrDefault(r => r.name == name);
        }

        static void LogMetrics(string label, int w, int h, int topInset, int bottomInset)
        {
            var safe = Get<RectTransform>("safe");
            var content = Get<RectTransform>("erContent");
            var title = FindNode("ER_TITLE") ?? FindNode("ER_LOBBY_TITLE_PLATE");
            var reg = Get<RectTransform>("erRegisterRoot");
            var sale = Get<RectTransform>("erSaleRoot");
            var board = Get<RectTransform>("erBoard");
            var grid = Get<RectTransform>("erGrid");
            var nav = Get<RectTransform>("erNav");

            Rect sr = ScreenRect(safe), cr = ScreenRect(content), tr = ScreenRect(title),
                rr = ScreenRect(reg), saler = ScreenRect(sale), br = ScreenRect(board), gr = ScreenRect(grid), nr = ScreenRect(nav);
            var scaler = Get<Canvas>("canvas").GetComponent<CanvasScaler>();

            metrics.AppendLine($"=== {label} ({w}x{h}, safeTop={topInset}, safeBot={bottomInset}) ===");
            metrics.AppendLine($"  CanvasScaler: {scaler.uiScaleMode} ref={scaler.referenceResolution} match={scaler.matchWidthOrHeight} scaleFactor={Get<Canvas>("canvas").scaleFactor:F3}");
            metrics.AppendLine($"  SafeRect: x={sr.x:F1} y={sr.y:F1} w={sr.width:F1} h={sr.height:F1}");
            metrics.AppendLine($"  Content:  x={cr.x:F1} y={cr.y:F1} w={cr.width:F1} h={cr.height:F1}");
            if (title != null) metrics.AppendLine($"  Title:    y=[{tr.yMin:F1}..{tr.yMax:F1}] w={tr.width:F1} ({tr.width / w:P1} W)");
            if (reg != null) metrics.AppendLine($"  Register: x=[{rr.xMin:F1}..{rr.xMax:F1}] y=[{rr.yMin:F1}..{rr.yMax:F1}] w={rr.width:F1} ({rr.width / w:P1} W)");
            if (sale != null) metrics.AppendLine($"  SaleTag:  x=[{saler.xMin:F1}..{saler.xMax:F1}] y=[{saler.yMin:F1}..{saler.yMax:F1}] w={saler.width:F1} ({saler.width / w:P1} W)");
            if (board != null) metrics.AppendLine($"  Board:    x=[{br.xMin:F1}..{br.xMax:F1}] y=[{br.yMin:F1}..{br.yMax:F1}] w={br.width:F1} ({br.width / w:P1} W)");
            if (grid != null) metrics.AppendLine($"  Grid:     x=[{gr.xMin:F1}..{gr.xMax:F1}] y=[{gr.yMin:F1}..{gr.yMax:F1}] w={gr.width:F1} h={gr.height:F1} cell={gr.width / 7f:F1}x{gr.height / 7f:F1} grid/tray={gr.width / Math.Max(1f, br.width):F3}");
            if (title != null && reg != null) metrics.AppendLine($"  Gap Title->HUD: {(tr.yMin - rr.yMax):F1}px ({(tr.yMin - rr.yMax) / w:F3} W)");
            if (reg != null && board != null) metrics.AppendLine($"  Gap HUD->Board: {(rr.yMin - br.yMax):F1}px ({(rr.yMin - br.yMax) / w:F3} W)");
            if (nav != null) metrics.AppendLine($"  Nav:      y=[{nr.yMin:F1}..{nr.yMax:F1}] h={nr.height:F1} ({nr.height / h:P1} H)");
        }

        static IEnumerator WaitFrames(int n = 4)
        {
            for (int i = 0; i < n; i++) yield return null;
        }

        static IEnumerator CaptureAll()
        {
            string outDir = SessionState.GetString(Flag + ".out", "");
            string mode = SessionState.GetString(Flag + ".mode", "full");
            // Wait until map is loaded
            for (float t = 0; Get<string>("screen") != "map" || Get<RectTransform>("loadingView") != null; t += Time.unscaledDeltaTime)
            {
                if (t > 20f) { Fail("map did not load"); yield break; }
                yield return null;
            }
            Set("enableSound", false);

            // 1. Punch Hole Left 1080x2340 (top inset 132px, bottom 0)
            yield return SetupView(1080, 2340, 132, 0);

            // Campaign Main Map & Level 4 (before/after proof; keep MobileResponsiveLayout enabled for Campaign)
            if (mode == "full")
            {
                var layout = Get<MobileResponsiveLayout>("layout");
                if (layout != null) layout.enabled = true;
                yield return WaitFrames(6);
                Shoot(outDir, "10_campaign_map_1080x2340");

                // Open Campaign Level 4 (has AI + Flash Sale)
                Call("Load", 3, "normal");
                yield return WaitFrames(12);
                Shoot(outDir, "11_campaign_level4_1080x2340");
                Call("ShowLevelMap");
                yield return WaitFrames(6);
            }

            // Lobby Best 0
            PlayerPrefs.SetInt(BestKey, 0);
            PlayerPrefs.Save();
            Call("ShowEndlessLobby");
            yield return WaitFrames(4);
            ApplySimulatedSafeArea(1080, 2340, 132, 0);
            yield return WaitFrames(4);
            LogMetrics("Lobby_Best0", 1080, 2340, 132, 0);
            Shoot(outDir, "01a_lobby_best0_1080x2340");

            // Lobby Best 5,000
            PlayerPrefs.SetInt(BestKey, 5000);
            PlayerPrefs.Save();
            Call("ShowEndlessLobby");
            yield return WaitFrames(4);
            ApplySimulatedSafeArea(1080, 2340, 132, 0);
            yield return WaitFrames(4);
            Shoot(outDir, "01b_lobby_best5000_1080x2340");

            // Gameplay Normal 0/4 (fresh real run, Best 0)
            PlayerPrefs.SetInt(BestKey, 0);
            PlayerPrefs.Save();
            var freshSession = EndlessRushProvider.Create(20261229, 0);
            Call("ERBuildGame", freshSession.Current, false, freshSession);
            yield return WaitFrames(4);
            ApplySimulatedSafeArea(1080, 2340, 132, 0);
            yield return WaitFrames(4);
            LogMetrics("Gameplay_Normal0", 1080, 2340, 132, 0);
            Shoot(outDir, "02a_gameplay_normal_0of4_1080x2340");

            // Leave Run modal
            Call("ERBack");
            yield return WaitFrames(4);
            Shoot(outDir, "07a_modal_leave_run_1080x2340");
            Call("ERCloseOverlay");
            yield return WaitFrames(2);

            // Settings modal
            Call("ERShowSettings");
            yield return WaitFrames(4);
            Shoot(outDir, "07b_modal_settings_1080x2340");
            Call("ERCloseOverlay");
            yield return WaitFrames(2);

            // Sale Tutorial modal
            Call("ERShowSaleTutorial", 4);
            yield return WaitFrames(4);
            Shoot(outDir, "08b_modal_sale_tutorial_1080x2340");
            Call("ERCloseOverlay");
            yield return WaitFrames(2);

            // Preview fixture walkthrough (matches demo 01, 02, 03 states!)
            Call("StartEndlessPreview");
            yield return WaitFrames(4);
            ApplySimulatedSafeArea(1080, 2340, 132, 0);
            yield return WaitFrames(4);
            // Tutorial WATCH OUT modal is open on preview start
            Shoot(outDir, "08a_modal_watch_out_1080x2340");
            Call("ERCloseOverlay");
            yield return WaitFrames(4);
            // Hide preview footer buttons temporarily? No, keep honest preview state; also shoot Gameplay with score 3,240 & Best 5,000
            Shoot(outDir, "02b_gameplay_score3240_2of4_1080x2340");

            // Warning 2 (purple)
            Call("ERAdvancePreview");
            yield return WaitFrames(4);
            Shoot(outDir, "03a_warning2_purple_1080x2340");

            // Warning 1 (red)
            Call("ERAdvancePreview");
            yield return WaitFrames(4);
            Shoot(outDir, "03b_warning1_red_1080x2340");

            // Step 3: Raid animation — capture mid-grab AND settled SOLD OUT
            Call("ERAdvancePreview");
            for (float t = 0; t < 0.22f && Get<bool>("erBusy"); t += Time.unscaledDeltaTime) yield return null;
            Shoot(outDir, "04a_raid_mid_grab_1080x2340");
            for (float t = 0; Get<bool>("erBusy") && t < 10f; t += Time.unscaledDeltaTime) yield return null;
            yield return WaitFrames(12);
            Shoot(outDir, "04b_post_raid_soldout_1080x2340");

            // Step 4: Flash Sale 4/4 + banner + refill
            Call("ERAdvancePreview");
            for (float t = 0; t < 0.22f && Get<bool>("erBusy"); t += Time.unscaledDeltaTime) yield return null;
            Shoot(outDir, "05a_flash_sale_banner_1080x2340");
            for (float t = 0; t < 0.24f && Get<bool>("erBusy"); t += Time.unscaledDeltaTime) yield return null;
            Shoot(outDir, "05b_flash_sale_refill_1080x2340");
            for (float t = 0; Get<bool>("erBusy") && t < 10f; t += Time.unscaledDeltaTime) yield return null;
            yield return WaitFrames(6);
            Shoot(outDir, "05c_flash_sale_settled_1080x2340");

            // Step 5: 7-wave Combo + NEW RECORD
            Call("ERAdvancePreview");
            // Wait until combo x4 appears
            bool shotCombo = false;
            for (float t = 0; Get<bool>("erBusy") && t < 15f; t += Time.unscaledDeltaTime)
            {
                var fb = Get<TMP_Text>("erFeedback");
                if (!shotCombo && fb != null && fb.gameObject.activeSelf && fb.text.Contains("x4"))
                {
                    shotCombo = true;
                    yield return WaitFrames(2);
                    Shoot(outDir, "06a_combo_x4_1080x2340");
                }
                yield return null;
            }
            // Wait for score count-up and NEW RECORD badge
            for (float t = 0; t < 0.45f; t += Time.unscaledDeltaTime) yield return null;
            Shoot(outDir, "06b_new_record_settled_1080x2340");

            // Step 6: Result SOLD OUT / NO MOVES (and also capture SOLD OUT loss specifically)
            var soldOutSnap = new EndlessSnapshot(
                Get<EndlessSnapshot>("erDisplayed").Board, 4380, 5000, 2, 4, 15, Array.Empty<int>(), 0, EndlessLossReason.SoldOut);
            Call("ERShowResult", soldOutSnap);
            yield return WaitFrames(6);
            Shoot(outDir, "09a_result_soldout_1080x2340");

            var recordSnap = new EndlessSnapshot(
                Get<EndlessSnapshot>("erDisplayed").Board, 5240, 5000, 1, 4, 22, Array.Empty<int>(), 0, EndlessLossReason.SoldOut);
            Call("ERShowResult", recordSnap);
            yield return WaitFrames(6);
            Shoot(outDir, "09b_result_newrecord_1080x2340");
            Call("ERCloseOverlay");

            // Multi-resolution responsive checks (only in "full" mode)
            if (mode == "full")
            {
                var sizes = new[]
                {
                    (1080, 1920, 0, 0, "1080x1920"),
                    (320, 568, 0, 0, "320x568"),
                    (390, 844, 47, 34, "390x844"),
                    (412, 915, 30, 24, "412x915"),
                    (768, 1024, 24, 20, "768x1024"),
                    (834, 1194, 24, 20, "834x1194"),
                };
                foreach (var (w, h, top, bot, tag) in sizes)
                {
                    yield return SetupView(w, h, top, bot);
                    PlayerPrefs.SetInt(BestKey, 123456);
                    Call("ShowEndlessLobby");
                    yield return WaitFrames(3);
                    ApplySimulatedSafeArea(w, h, top, bot);
                    yield return WaitFrames(3);
                    Shoot(outDir, $"resp_{tag}_lobby");

                    var s = EndlessRushProvider.Create(20261229, 123456);
                    Call("ERBuildGame", s.Current, false, s);
                    yield return WaitFrames(3);
                    ApplySimulatedSafeArea(w, h, top, bot);
                    yield return WaitFrames(3);
                    LogMetrics("Resp_" + tag, w, h, top, bot);
                    Shoot(outDir, $"resp_{tag}_game");

                    Call("ERBack");
                    yield return WaitFrames(3);
                    Shoot(outDir, $"resp_{tag}_leave");
                    Call("ERCloseOverlay");
                }
            }

            File.WriteAllText(Path.Combine(outDir, "metrics.txt"), metrics.ToString());
            done = true;
        }

        static void Finish()
        {
            EditorApplication.update -= Tick;
            string prod = PlayerSettings.productName;
            if (prod.StartsWith("SupermarketRush ER VisualCapture")) { PlayerPrefs.DeleteAll(); PlayerPrefs.Save(); }
            PlayerSettings.productName = SessionState.GetString(Flag + ".product", "unity");
            int pref = SessionState.GetInt(Flag + ".pref", -1);
            if (pref < 0) EditorPrefs.DeleteKey(MobilePrototype.PlaytestCatalogPref);
            else EditorPrefs.SetInt(MobilePrototype.PlaytestCatalogPref, pref);
            string outDir = SessionState.GetString(Flag + ".out", "");
            bool ok = string.IsNullOrEmpty(failure) && done;
            if (!ok && !string.IsNullOrEmpty(outDir))
                File.WriteAllText(Path.Combine(outDir, "FAILED.txt"), string.IsNullOrEmpty(failure) ? "stopped early" : failure);
            foreach (var k in new[] { ".out", ".mode", ".product" }) SessionState.EraseString(Flag + k);
            SessionState.EraseInt(Flag + ".pref");
            SessionState.EraseBool(Flag);
            Debug.Log(ok ? "[ERCapture] PASS" : "[ERCapture] FAIL: " + failure);
            if (Application.isBatchMode) EditorApplication.Exit(ok ? 0 : 1);
        }
    }
}
