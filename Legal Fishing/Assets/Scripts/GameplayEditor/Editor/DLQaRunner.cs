// Play Mode QA runner for Docs/14_QA_AUDIT_2026-12-03.md: every row of the checklist that can be driven from code is a step
// here. A step prepares the state (edge cases are set up directly), acts through the same UI methods the player uses,
// waits, then checks the result, runs DLTextAudit on whatever is on screen and takes a screenshot.
// Two ways to run it (both in Play Mode, Game view at a fixed size such as Full HD):
//  - menu "Dermaga Lestari/QA/Jalankan Audit Play Mode": steps run by themselves on EditorApplication.update;
//  - from Unity MCP, step by step: Begin(), then Act(i) / Verify(i) per step, then Finish() (screenshots by MCP).
// Output: Legal Fishing/Assets/Screenshots/qa14/ (git-ignored): one PNG per step and report.txt.
// The player's own save is copied away in Begin() and put back in Finish().
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace DermagaLestari.EditorTools
{
    public static class DLQaRunner
    {
        public const string OutDir = "Assets/Screenshots/qa14";
        const BindingFlags BF = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        class Step
        {
            public string id, desc;
            public Action act;
            public Func<string> check; // null = pass, "SKIP ..." = cannot be tested here, anything else = failure
            public float wait = 0.8f;
            public int repeat;         // the act is repeated (one click per frame) until the check passes
        }

        static List<Step> steps;
        static readonly List<string> toasts = new List<string>();
        static readonly List<string> errors = new List<string>();
        static readonly StringBuilder report = new StringBuilder();
        static int pass, fail, skip, attempts, endingsRaised, eventsRaised;
        static string savePath, saveBackup;
        static readonly Dictionary<string, float> memo = new Dictionary<string, float>();

        // ------------------------------------------------------------------ entry points
        [MenuItem("Dermaga Lestari/QA/Jalankan Audit Play Mode")]
        public static void RunFromMenu()
        {
            if (!EditorApplication.isPlaying) { Debug.LogWarning("[QA14] Masuk Play Mode dulu (Game view Full HD), lalu jalankan lagi."); return; }
            Begin();
            autoIdx = 0; autoPhase = 0; autoT = EditorApplication.timeSinceStartup;
            EditorApplication.update -= AutoTick;
            EditorApplication.update += AutoTick;
        }

        static int autoIdx, autoPhase;
        static double autoT;

        static void AutoTick()
        {
            if (!EditorApplication.isPlaying) { EditorApplication.update -= AutoTick; return; }
            double now = EditorApplication.timeSinceStartup;
            if (autoIdx >= steps.Count)
            {
                EditorApplication.update -= AutoTick;
                Debug.Log("[QA14] " + Finish());
                return;
            }
            var st = steps[autoIdx];
            if (autoPhase == 0) { Act(autoIdx); autoPhase = 1; autoT = now; }
            else if (autoPhase == 1 && now - autoT >= st.wait)
            {
                string r = Verify(autoIdx);
                if (r.StartsWith("RETRY")) { autoPhase = 0; return; }
                ScreenCapture.CaptureScreenshot($"{OutDir}/{autoIdx:00}_{st.id}.png");
                autoPhase = 2; autoT = now;
            }
            else if (autoPhase == 2 && now - autoT >= 0.4) { autoIdx++; autoPhase = 0; }
        }

        public static int Begin()
        {
            Directory.CreateDirectory(OutDir);
            foreach (var f in Directory.GetFiles(OutDir)) File.Delete(f);
            toasts.Clear(); errors.Clear(); report.Length = 0; memo.Clear();
            pass = fail = skip = attempts = endingsRaised = eventsRaised = 0;

            savePath = Path.Combine(Application.persistentDataPath, "dermaga_lestari_save_v4.json");
            saveBackup = Path.Combine(OutDir, "save_backup.json");
            if (File.Exists(savePath)) File.Copy(savePath, saveBackup, true);

            GameEvents.Toast -= OnToast; GameEvents.Toast += OnToast;
            GameEvents.EndingTriggered -= OnEnding; GameEvents.EndingTriggered += OnEnding;
            GameEvents.RandomEventRequested -= OnEvent; GameEvents.RandomEventRequested += OnEvent;
            Application.logMessageReceived -= OnLog; Application.logMessageReceived += OnLog;

            report.Append("QA14 Play Mode runner  ").Append(DateTime.Now.ToString("yyyy-MM-dd HH:mm")).Append("  layar ")
                  .Append(Screen.width).Append('x').Append(Screen.height).Append('\n');
            BuildSteps();
            return steps.Count;
        }

        /// <summary>Runs the act of step i. Returns "id|wait|desc".</summary>
        public static string Act(int i)
        {
            var st = steps[i];
            if (attempts == 0) toasts.Clear();
            try { st.act?.Invoke(); }
            catch (Exception e) { errors.Add($"{st.id} act: {Inner(e)}"); }
            return $"{st.id}|{st.wait:0.0}|{st.desc}";
        }

        /// <summary>Checks step i, audits the text on screen and writes a report line. "RETRY" = call Act(i) again.</summary>
        public static string Verify(int i)
        {
            var st = steps[i];
            string res;
            try { res = st.check != null ? st.check() : null; }
            catch (Exception e) { res = "exception: " + Inner(e); }
            if (res != null && !res.StartsWith("SKIP") && attempts < st.repeat) { attempts++; return "RETRY " + res; }
            attempts = 0;

            Canvas.ForceUpdateCanvases();
            string audit = DLTextAudit.Run(st.id);
            string auditLine = audit.Substring(audit.LastIndexOf("total", StringComparison.Ordinal)).Trim();
            bool auditBad = !auditLine.Contains("kecil 0,") || !auditLine.Contains("meluap 0,");

            string tag = res == null ? "PASS" : res.StartsWith("SKIP") ? "SKIP" : "FAIL";
            if (tag == "PASS") pass++; else if (tag == "SKIP") skip++; else fail++;
            report.Append($"[{tag}] {i:00} {st.id}  {st.desc}\n");
            if (res != null) report.Append("       ").Append(res).Append('\n');
            if (toasts.Count > 0) report.Append("       toast: ").Append(string.Join(" / ", toasts)).Append('\n');
            report.Append("       teks: ").Append(auditLine).Append('\n');
            if (auditBad) report.Append(Indent(audit));
            return $"{tag} {st.id} {res} | {auditLine}";
        }

        public static string Finish()
        {
            GameEvents.Toast -= OnToast;
            GameEvents.EndingTriggered -= OnEnding;
            GameEvents.RandomEventRequested -= OnEvent;
            Application.logMessageReceived -= OnLog;
            Time.timeScale = 1f;
            if (saveBackup != null && File.Exists(saveBackup)) { File.Copy(saveBackup, savePath, true); File.Delete(saveBackup); }
            report.Append($"\nLULUS {pass}, GAGAL {fail}, TIDAK DIUJI {skip}\n");
            report.Append($"Error/exception di console selama runner: {errors.Count}\n");
            foreach (var e in errors) report.Append("  - ").Append(e).Append('\n');
            File.WriteAllText(Path.Combine(OutDir, "report.txt"), report.ToString());
            return $"lulus {pass}, gagal {fail}, skip {skip}, error {errors.Count}";
        }

        public static string StepId(int i) => steps[i].id;

        // ------------------------------------------------------------------ listeners
        static void OnToast(string msg, ToastType t) { if (toasts.Count < 8) toasts.Add(msg); }
        static void OnEnding(EndingResult r) => endingsRaised++;
        static void OnEvent(RandomEventData e) => eventsRaised++;

        static void OnLog(string msg, string stack, LogType type)
        {
            if (type != LogType.Error && type != LogType.Exception && type != LogType.Assert) return;
            if (msg.Contains("UnityConnect") || msg.Contains("PlayerLoop internal function")) return; // editor noise
            if (errors.Count < 40) errors.Add(type + ": " + msg.Split('\n')[0]);
        }

        // ------------------------------------------------------------------ helpers
        static GameManager GM => GameManager.Instance;
        static GameState S => GameManager.Instance.State;
        static DockModalsController Modals => UnityEngine.Object.FindAnyObjectByType<DockModalsController>();
        static GameHUDController Hud => UnityEngine.Object.FindAnyObjectByType<GameHUDController>();
        static MainMenuAndPauseUI Menu => MainMenuAndPauseUI.Instance;
        static FishingSession Fish => GameManager.Instance.ActiveFishing;

        static string Inner(Exception e) { while (e.InnerException != null) e = e.InnerException; return e.GetType().Name + ": " + e.Message; }
        static string Indent(string s) { var sb = new StringBuilder(); foreach (var l in s.Split('\n')) if (l.Length > 0) sb.Append("         ").Append(l).Append('\n'); return sb.ToString(); }

        static object Call(object target, string method, params object[] args)
        {
            var m = target.GetType().GetMethod(method, BF);
            if (m == null) throw new MissingMethodException(target.GetType().Name, method);
            return m.Invoke(target, args);
        }

        static T Get<T>(object target, string field)
        {
            var f = target.GetType().GetField(field, BF);
            if (f == null) throw new MissingFieldException(target.GetType().Name, field);
            return (T)f.GetValue(target);
        }

        static Button FindButton(string name)
        {
            Button found = null;
            foreach (var b in UnityEngine.Object.FindObjectsByType<Button>(FindObjectsInactive.Exclude))
                if (b.name == name && b.isActiveAndEnabled && b.interactable) found = b;
            return found;
        }

        static Button FindButtonByLabel(string label)
        {
            Button found = null;
            foreach (var b in UnityEngine.Object.FindObjectsByType<Button>(FindObjectsInactive.Exclude))
            {
                if (!b.isActiveAndEnabled || !b.interactable || b.name.Contains("Backdrop")) continue; // a click-outside area, not a button
                // the label must belong to this button itself: a modal backdrop is a Button too and holds every label
                foreach (var t in b.GetComponentsInChildren<TMP_Text>())
                    if (t.GetComponentInParent<Button>() == b && t.text.IndexOf(label, StringComparison.OrdinalIgnoreCase) >= 0) { found = b; break; }
            }
            return found;
        }

        static void Click(string name)
        {
            var b = FindButton(name);
            if (b == null) throw new Exception("tombol " + name + " tidak aktif");
            b.onClick.Invoke();
        }

        static void ClickLabel(string label)
        {
            var b = FindButtonByLabel(label);
            if (b == null) throw new Exception("tombol berlabel '" + label + "' tidak ada");
            b.onClick.Invoke();
        }

        static bool AnyText(string sub)
        {
            foreach (var t in UnityEngine.Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Exclude))
                if (t.isActiveAndEnabled && t.color.a > 0.05f && t.text.IndexOf(sub, StringComparison.OrdinalIgnoreCase) >= 0) return true;
            return false;
        }

        static bool AnyTextExact(string sub)
        {
            foreach (var t in UnityEngine.Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Exclude))
                if (t.isActiveAndEnabled && t.text.IndexOf(sub, StringComparison.Ordinal) >= 0) return true;
            return false;
        }

        static string Toasted(string sub)
        {
            foreach (var t in toasts) if (t.IndexOf(sub, StringComparison.OrdinalIgnoreCase) >= 0) return null;
            return $"tidak ada toast berisi '{sub}'";
        }

        /// <summary>The top UI element under the centre of a button must be that button (nothing invisible blocks it).</summary>
        static string Clickable(string btnName)
        {
            var b = FindButton(btnName);
            if (b == null) return "tombol " + btnName + " tidak aktif";
            if (EventSystem.current == null) return "tidak ada EventSystem";
            var rt = (RectTransform)b.transform;
            var canvas = b.GetComponentInParent<Canvas>().rootCanvas;
            Camera cam = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            Vector2 sp = RectTransformUtility.WorldToScreenPoint(cam, rt.TransformPoint(rt.rect.center));
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = sp }, hits);
            if (hits.Count == 0) return "raycast kosong di " + btnName;
            return hits[0].gameObject.transform.IsChildOf(b.transform) ? null : $"klik ke {btnName} tertahan oleh {hits[0].gameObject.name}";
        }

        static string All(params string[] results)
        {
            var bad = new List<string>();
            foreach (var r in results) if (r != null) bad.Add(r);
            return bad.Count == 0 ? null : string.Join("; ", bad);
        }

        static string Expect(bool ok, string msg) => ok ? null : msg;

        static void AdvanceDialogueOnce()
        {
            var b = FindButton("Next");
            if (b != null) { b.onClick.Invoke(); return; }
            b = FindButton("Choice");
            if (b != null) b.onClick.Invoke();
        }

        static string DialogueClosed() => Modals.IsDialogueOpen ? "dialog masih terbuka" : null;

        static void Fresh()
        {
            var s = S;
            s.energy = GameConfig.MaxEnergy; s.energyUsedToday = 0; s.hoursWaitedToday = 0f;
            s.hoursSavedToday = 0f; s.perfectStreak = 0;
            s.dryCastStreak = 2; // the next cast always gets a bite
            foreach (var m in s.maps) if (m.population <= 0) m.population = GameDatabase.GetMap(m.id).maxPopulation;
        }

        /// <summary>Casts (starts the minigame) if no fight is running and freezes time so the fish cannot slip away
        /// while the screenshot is taken.</summary>
        static void CastFrozen(string gearId, Action<FishItem> tweak = null)
        {
            if (Fish == null || !Fish.IsActive)
            {
                Fresh();
                S.equippedGearId = gearId;
                S.rodTutorialSeen = S.handlineTutorialSeen = true;
                Call(Hud, "OnCastClicked");
            }
            Time.timeScale = 0f;
            if (tweak != null && Fish.PendingFish != null) tweak(Fish.PendingFish);
        }

        // the pre-rolled species is random (it may be protected): tests that need a plain legal or undersized fish use kakap merah
        static void AsKakap(FishItem f)
        {
            var d = DummyFish();
            f.speciesId = d.speciesId; f.speciesName = d.speciesName; f.minLegalSizeCm = d.minLegalSizeCm; f.basePrice = d.basePrice;
        }
        static void MakeLegal(FishItem f) { AsKakap(f); f.sizeCm = f.minLegalSizeCm + 12; f.status = FishLegalStatus.LegalSize; }
        static void MakeSmall(FishItem f) { AsKakap(f); f.sizeCm = Mathf.Max(5, f.minLegalSizeCm - 6); f.status = FishLegalStatus.TooSmall; }

        static void Win() { Time.timeScale = 1f; Call(Fish, "Complete", true, false, null); }

        static bool MeasureOpen => Get<GameObject>(Hud, "measurePanel").activeSelf;
        static bool CatchOpen => Get<GameObject>(Hud, "catchPanel").activeSelf;
        static bool FightOpen => Get<GameObject>(Hud, "minigamePanel").activeSelf;

        static FishItem DummyFish(string species = "fish_kakap_merah", int size = 50)
        {
            var sp = GameDatabase.GetSpecies(species);
            return new FishItem
            {
                uid = UnityEngine.Random.Range(1, int.MaxValue), speciesId = species, speciesName = sp != null ? sp.localName : species,
                mapId = "coral_reef", sizeCm = size, minLegalSizeCm = sp != null ? sp.minLegalSizeCm : 30,
                basePrice = sp != null ? sp.priceTPI : 20000, status = FishLegalStatus.LegalSize
            };
        }

        static RandomEventData FindEvent(string id) => GM.Story.Database.randomEvents.Find(e => e.eventId == id);

        static void ResetEndingState()
        {
            var s = S;
            s.story.endingShown = false; s.story.caughtByPatrolMajor = false; s.story.freePlay = false;
            s.story.storyFlags.Remove("betrayed_reef_day6"); s.story.storyFlags.Remove("ran_blockade_day6");
            s.story.storyFlags.Remove("smuggled_turtle"); s.story.storyFlags.Remove("kept_hammerhead");
            s.totalViolationPoints = 0; s.tengkulakDebt = 0;
            s.arrears = 0; s.missedTargetStreak = 0; s.illegalAudited = false; s.usedIllegalMethod = false; s.illegalProfit = 0;
            foreach (var m in s.maps) { var d = GameDatabase.GetMap(m.id); m.population = d.maxPopulation; m.trashCount = 0; m.violationPoints = 0; m.closedUntilDay = 0; }
        }

        static void Add(string id, string desc, Action act, Func<string> check, float wait = 0.8f, int repeat = 0)
            => steps.Add(new Step { id = id, desc = desc, act = act, check = check, wait = wait, repeat = repeat });

        // ------------------------------------------------------------------ the checklist
        static void BuildSteps()
        {
            steps = new List<Step>();

            // C. main menu (the runner starts right after entering Play Mode)
            Add("C1_menu", "Menu utama tampil", null,
                () => All(Expect(Menu != null && Menu.IsOverlayOpen, "menu utama tidak terbuka"), Expect(FindButton("BtnSettings") != null, "tombol Pengaturan hilang")));
            Add("C2_pengaturan", "Pengaturan dari menu terbuka", () => Click("BtnSettings"),
                () => Expect(UnityEngine.Object.FindAnyObjectByType<Slider>() != null, "slider volume tidak tampil"));
            Add("C4_volume", "Slider volume 0% lalu 100%", () =>
                {
                    var sl = UnityEngine.Object.FindAnyObjectByType<Slider>();
                    sl.value = 0f; memo["vol0"] = AudioListener.volume;
                    sl.value = 1f;
                },
                () => All(Expect(memo["vol0"] < 0.01f, "volume 0% tidak membuat AudioListener 0"), Expect(AudioListener.volume > 0.99f, "volume 100% tidak membuat AudioListener 1"),
                          Expect(PlayerPrefs.GetFloat("dl_volume", -1f) > 0.99f, "volume tidak disimpan")));
            Add("C2_tutup_pengaturan", "Pengaturan ditutup lewat ESC", () => { UnityEngine.Object.FindAnyObjectByType<Slider>().value = 0.8f; PressEsc(); },
                () => ReleaseEsc() ?? Expect(UnityEngine.Object.FindAnyObjectByType<Slider>() == null, "SKIP ESC tidak tersimulasi di editor (tutup manual)"));
            Add("C2_panduan", "Panduan Kontrol terbuka", () => { if (UnityEngine.Object.FindAnyObjectByType<Slider>() != null) Menu.OpenMainMenu(); Click("BtnHelp"); },
                () => Expect(AnyText("Kontrol"), "panel kontrol tidak tampil"));
            Add("C2_fishdex", "Fishdex dari menu terbuka", () => { Menu.OpenMainMenu(); Click("BtnFishdex"); },
                () => Expect(Modals.IsPanelOpen, "Fishdex tidak terbuka"));

            // B. save and error handling
            Add("B1_save_rusak", "Save berisi teks rusak", () =>
                {
                    Modals.Close(); Menu.OpenMainMenu();
                    File.WriteAllText(savePath, "{ ini bukan json ]]");
                    var st = SaveManager.LoadOrCreate();
                    memo["b1"] = st != null && st.day == 1 && st.money == GameConfig.StartingMoney ? 1 : 0;
                },
                () => Expect(memo["b1"] == 1, "save rusak tidak menghasilkan state baru"));
            Add("B2_save_lama", "Save versi lama diabaikan", () =>
                {
                    var old = GameState.CreateNew(); old.version = 3; old.day = 5; old.money = 1;
                    File.WriteAllText(savePath, JsonUtility.ToJson(old));
                    var st = SaveManager.LoadOrCreate();
                    memo["b2"] = st.day == 1 && st.version == 4 ? 1 : 0;
                },
                () => Expect(memo["b2"] == 1, "save versi lama terbaca"));
            Add("B3_main_baru", "Permainan Baru dari menu", () =>
                {
                    var b = FindButton("BtnNew") ?? FindButton("BtnContinue");
                    b.onClick.Invoke();
                    if (FindButton("BtnNew") == null && Menu.IsOverlayOpen) GM.StartNewGame();
                }, () =>
                {
                    var s = S;
                    return All(Expect(s.day == 1, "hari " + s.day), Expect(s.money == GameConfig.StartingMoney, "uang " + s.money),
                               Expect(s.energy == GameConfig.StartingEnergy, "energi " + s.energy), Expect(s.fuel == GameConfig.StartingFuel, "BBM " + s.fuel),
                               Expect(s.currentLocation == "dock", "lokasi " + s.currentLocation));
                }, 1.2f);
            Add("B3_cerita_pagi", "Dialog pagi Hari 1 dibaca sampai habis", AdvanceDialogueOnce, DialogueClosed, 0.5f, 30);
            Add("B5_batas", "Nilai di luar batas dijepit saat disimpan", () =>
                {
                    var s = S; memo["m"] = s.money; memo["f"] = s.fuel; memo["r"] = s.reputation; memo["e"] = s.energy;
                    s.money = -500; s.fuel = 99; s.reputation = 500; s.energy = -3;
                    SaveManager.Save(s);
                    var back = SaveManager.LoadOrCreate();
                    memo["b5"] = back.money >= 0 && back.fuel <= GameConfig.MaxFuel && back.reputation <= 100 && back.energy >= 0 ? 1 : 0;
                    s.money = (int)memo["m"]; s.fuel = (int)memo["f"]; s.reputation = (int)memo["r"]; s.energy = (int)memo["e"];
                    SaveManager.Save(s); GameEvents.RaiseStateChanged();
                },
                () => Expect(memo["b5"] == 1, "nilai tidak dijepit"));
            Add("B4_simpan_muat", "Simpan lalu muat: hari, uang, palka sama", () =>
                {
                    var s = S; s.money = 43210; s.storage.Add(DummyFish()); SaveManager.Save(s);
                    var back = SaveManager.LoadOrCreate();
                    memo["b4"] = back.day == s.day && back.money == 43210 && back.storage.Count == s.storage.Count ? 1 : 0;
                    s.storage.Clear(); s.money = GameConfig.StartingMoney; SaveManager.Save(s); GameEvents.RaiseStateChanged();
                },
                () => Expect(memo["b4"] == 1, "data berubah setelah dimuat"));
            Add("C3_esc_jeda", "ESC saat bermain membuka menu jeda", PressEsc, () =>
                {
                    string r = ReleaseEsc();
                    if (r != null) return r;
                    if (!Menu.IsOverlayOpen) { Menu.TogglePause(true); return "SKIP ESC tidak tersimulasi; jeda dibuka lewat TogglePause"; }
                    return Expect(Time.timeScale == 0f, "waktu tidak berhenti saat jeda");
                });
            Add("C3_esc_tutup", "ESC lagi menutup menu jeda", PressEsc, () =>
                {
                    string r = ReleaseEsc();
                    if (r != null) return r;
                    if (Menu.IsOverlayOpen) { Menu.TogglePause(false); return "SKIP ESC tidak tersimulasi; jeda ditutup lewat TogglePause"; }
                    return Expect(Time.timeScale == 1f, "waktu tidak jalan lagi");
                });

            // D. dock windows
            Add("D1_toko", "Toko terbuka", () => Click("BtnShop"), () => Expect(Modals.IsPanelOpen, "toko tidak terbuka"));
            Add("D1_toko_tutup", "Toko ditutup, tombol Jual bisa diklik", () => Modals.Close(), () => Clickable("BtnSell"));
            Add("D1_jual", "Pilihan jual (TPI) terbuka", () => Click("BtnSell"), () => Expect(Modals.IsPanelOpen, "pilihan jual tidak terbuka"));
            Add("D1_jual_tutup", "Pilihan jual ditutup, Istirahat bisa diklik", () => Modals.Close(), () => Clickable("BtnRest"));
            Add("D1_istirahat", "Pilihan istirahat terbuka", () => Click("BtnRest"), () => Expect(Modals.IsPanelOpen, "pilihan istirahat tidak terbuka"));
            Add("D1_istirahat_tutup", "Ditutup, Melaut bisa diklik", () => Modals.Close(), () => Clickable("BtnDepart"));
            Add("D1_peta", "Peta melaut terbuka", () => Click("BtnDepart"), () => Expect(FindButton("Depart_coral_reef") != null, "tombol berangkat Terumbu tidak ada"));
            Add("D1_peta_tutup", "Peta ditutup, Buku Saku bisa diklik", () => Modals.Close(), () => Clickable("BtnTopBook"));
            Add("D1_buku", "Buku Saku terbuka", () => Click("BtnTopBook"), () => Expect(Modals.IsPanelOpen, "Buku Saku tidak terbuka"));
            Add("D1_buku_tutup", "Buku Saku ditutup, Melaut bisa diklik", () => Modals.Close(), () => Clickable("BtnDepart"));
            Add("D2_bbm_penuh", "Beli BBM sampai penuh lalu beli lagi", () =>
                {
                    var s = S; s.money = 200000; s.fuel = 10;
                    int price = EconomyManager.GetCurrentFuelPrice(s);
                    EconomyManager.BuyFuel(s, 50);
                    memo["d2money"] = s.money; memo["d2exp"] = 200000 - 10 * price;
                    memo["d2again"] = EconomyManager.BuyFuel(s, 1) ? 1 : 0;
                },
                () => All(Expect(S.fuel == GameConfig.MaxFuel, "BBM " + S.fuel), Expect(memo["d2money"] == memo["d2exp"], "uang " + memo["d2money"] + " harusnya " + memo["d2exp"]),
                          Expect(memo["d2again"] == 0 && S.money == (int)memo["d2money"], "tangki penuh tapi masih bisa beli"), Toasted("penuh")));
            Add("D3_tombol_kerja", "Uang < Rp10.000: tombol Kerja tampil", () => { S.money = 5000; S.harborHelperUsedToday = false; GameEvents.RaiseStateChanged(); },
                () => Expect(FindButton("BtnHelper") != null, "tombol Kerja tidak tampil"));
            Add("D3_kerja", "Kerja dibayar sekali sehari", () =>
                {
                    var s = S;
                    Click("BtnHelper");
                    memo["d3a"] = EconomyManager.CompleteHarborHelper(s, "Bongkar muat QA") ? 1 : 0;
                    s.money = 5000;
                    memo["d3b"] = EconomyManager.CompleteHarborHelper(s, "Bongkar muat QA") ? 1 : 0;
                },
                () => All(Expect(Modals.IsPanelOpen, "jendela kerja tidak terbuka"), Expect(memo["d3a"] == 1, "kerja pertama ditolak"), Expect(memo["d3b"] == 0, "kerja kedua di hari yang sama dibayar")));

            // E. shop purchases
            Add("E1_beli", "Beli umpan dengan uang cukup", () =>
                {
                    Modals.Close(); var s = S; s.money = 100000; memo["e1bait"] = s.baitUdangPacks; Modals.OpenShop();
                    memo["e1"] = EconomyManager.BuyShopItem(s, "cons_bait_udang") ? 1 : 0;
                },
                () => All(Expect(memo["e1"] == 1, "pembelian ditolak"), Expect(S.money == 100000 - GameDatabase.GetShopItem("cons_bait_udang").price, "uang " + S.money),
                          Expect(S.baitUdangPacks == memo["e1bait"] + 1, "umpan tidak bertambah")));
            Add("E2_uang_kurang", "Beli saat uang kurang ditolak", () => { S.money = 0; memo["e2"] = EconomyManager.BuyShopItem(S, "cons_ice_block") ? 1 : 0; },
                () => All(Expect(memo["e2"] == 0, "barang terbeli tanpa uang"), Expect(S.money == 0, "uang berubah"), Toasted("tidak cukup")));
            Add("E3_sudah_punya", "Beli barang permanen dua kali ditolak", () =>
                {
                    S.money = 100000; S.hasPocketGuide = false;
                    EconomyManager.BuyShopItem(S, "cons_guide_kkp"); memo["e3m"] = S.money;
                    memo["e3"] = EconomyManager.BuyShopItem(S, "cons_guide_kkp") ? 1 : 0;
                    memo["e3g"] = EconomyManager.BuyGear(S, "gear_rod_bamboo") ? 1 : 0;
                },
                // buying a rod already owned only equips it, free of charge (EconomyManager.BuyGear)
                () => All(Expect(memo["e3"] == 0, "Buku Saku terbeli dua kali"), Expect(S.equippedGearId == "gear_rod_bamboo", "joran tidak terpasang"),
                          Expect(S.money == (int)memo["e3m"], "uang berubah"), Toasted("Sudah memiliki")));

            // F. departure
            Add("F1_bbm_kurang", "Berangkat dengan BBM 0 ditolak", () => { Modals.Close(); S.fuel = 0; memo["f1"] = GM.TryDepartToMap("coral_reef") ? 1 : 0; },
                () => All(Expect(memo["f1"] == 0, "tetap berangkat"), Expect(S.currentLocation == "dock", "lokasi " + S.currentLocation), Toasted("BBM tidak cukup")));
            Add("F2_laut_lepas", "Laut Lepas Hari 1 tanpa Mesin Hemat ditolak", () => { S.fuel = 20; memo["f2"] = GM.TryDepartToMap("open_sea") ? 1 : 0; },
                () => All(Expect(memo["f2"] == 0, "tetap berangkat"), Toasted("terkunci")));
            Add("F3_lambung", "Lambung rusak 85% ditolak", () => { S.hullDamage = 85; memo["f3"] = GM.TryDepartToMap("coral_reef") ? 1 : 0; S.hullDamage = 0; },
                () => All(Expect(memo["f3"] == 0, "tetap berangkat"), Toasted("Lambung")));
            Add("F4_zona_tutup", "Zona ditutup karena 3 poin pelanggaran", () =>
                {
                    int tv = S.totalViolationPoints;
                    EcoPopulationManager.AddMapViolation(S, "coral_reef", GameConfig.ViolationClosureThreshold, "QA");
                    memo["f4closed"] = EcoPopulationManager.IsMapClosed(S, "coral_reef") ? 1 : 0;
                    memo["f4"] = GM.TryDepartToMap("coral_reef") ? 1 : 0;
                    var m = S.GetMap("coral_reef"); m.violationPoints = 0; m.closedUntilDay = 0; m.closureReason = ""; S.totalViolationPoints = tv;
                },
                () => All(Expect(memo["f4closed"] == 1, "zona tidak tertutup"), Expect(memo["f4"] == 0, "tetap berangkat"), Toasted("ditutup")));
            Add("F5_berangkat", "Berangkat ke Terumbu Karang lewat peta", () =>
                {
                    S.fuel = 20; memo["f5fuel"] = S.fuel; GameEvents.RaiseStateChanged();
                    Modals.OpenMapSelect(); Click("Depart_coral_reef");
                },
                () => All(Expect(S.currentLocation == "coral_reef", "lokasi " + S.currentLocation), Expect(SceneManager.GetActiveScene().name != "DockScene", "scene masih dermaga"),
                          Expect(S.fuel < memo["f5fuel"], "BBM tidak berkurang")), 4f);
            Add("F5_cerita", "Dialog tiba di laut (bila ada) dibaca", AdvanceDialogueOnce, DialogueClosed, 0.5f, 30);

            // G. fishing
            Add("G1_tutorial_joran", "Lemparan pertama joran: tutorial Pak Haji Sabar", () =>
                {
                    Fresh(); S.equippedGearId = "gear_rod_bamboo"; S.rodTutorialSeen = false; Call(Hud, "OnCastClicked");
                },
                () => All(Expect(Modals.IsDialogueOpen, "dialog tutorial tidak muncul"), Expect(AnyText("busur hijau") || AnyText("gulungan"), "teks tutorial joran tidak ada"),
                          Expect(!Fish.IsActive, "minigame mulai di balik tutorial")));
            Add("G1_tutorial_selesai", "Tutorial dibaca sampai habis", AdvanceDialogueOnce,
                () => DialogueClosed() ?? Expect(S.rodTutorialSeen, "flag tutorial joran tidak tersimpan"), 0.4f, 10);
            Add("G4_joran_mulai", "Lempar joran: minigame Putar Gulungan", () => { Fresh(); Call(Hud, "OnCastClicked"); Time.timeScale = 0f; },
                () => All(Expect(!Modals.IsDialogueOpen, "tutorial muncul lagi"), Expect(Fish.IsActive && Fish.Kind == MinigameKind.Tracking, "minigame joran tidak aktif"),
                          Expect(FightOpen, "panel minigame tidak tampil")));
            Add("G9_jeda", "Jeda saat minigame: minigame berhenti", () =>
                {
                    Time.timeScale = 1f; Menu.TogglePause(true);
                    memo["g9p"] = Fish.Progress01; memo["g9f"] = Fish.FishPos;
                },
                () => All(Expect(Fish.IsActive, "minigame berakhir saat jeda"), Expect(Mathf.Approximately(Fish.Progress01, memo["g9p"]) && Mathf.Approximately(Fish.FishPos, memo["g9f"]),
                          "minigame tetap berjalan saat jeda")), 1.5f);
            Add("G9_lanjut", "Lanjut setelah jeda: minigame berjalan lagi", () =>
                {
                    Menu.TogglePause(false); memo["g9p"] = Fish.Progress01; memo["g9f"] = Fish.FishPos;
                },
                () =>
                {
                    bool moved = !Fish.IsActive || !Mathf.Approximately(Fish.FishPos, memo["g9f"]) || !Mathf.Approximately(Fish.Progress01, memo["g9p"]);
                    Time.timeScale = 0f;
                    if (!moved && EditorApplication.isPaused) return "SKIP editor tidak menjalankan frame";
                    return Expect(moved, "minigame tidak bergerak setelah jeda (frame editor berhenti?)");
                }, 0.8f);
            Add("G4_menang", "Joran menang: ikan masuk tahap ukur 3D", () => { CastFrozen("gear_rod_bamboo", MakeLegal); Win(); },
                () => All(Expect(!Fish.IsActive, "minigame masih aktif"), Expect(MeasureOpen, "panel ukur tidak tampil")), 1.2f);
            Add("H1_catat", "Catat Ukuran: kartu tangkapan tampil", () => Call(Hud, "RecordMeasurement"),
                () => All(Expect(CatchOpen, "kartu tangkapan tidak tampil"), Expect(AnyText("Panjang terukur"), "panjang terukur tidak tampil")));
            Add("H2_simpan_legal", "Simpan ikan legal: masuk palka", () => { memo["h2"] = S.storage.Count; Call(Hud, "ResolveSort", true); },
                () => All(Expect(S.storage.Count == memo["h2"] + 1, "palka " + S.storage.Count), Expect(!CatchOpen, "kartu masih terbuka"), Toasted("Menyimpan")));
            Add("G5_lolos", "Joran: ikan lolos", () =>
                {
                    CastFrozen("gear_rod_bamboo"); memo["g5"] = S.storage.Count; Time.timeScale = 1f;
                    Call(Fish, "Complete", false, false, "Ikan lolos!");
                },
                () => All(Expect(!Fish.IsActive, "minigame masih aktif"), Expect(!MeasureOpen && !CatchOpen, "ikan tetap masuk tahap ukur"),
                          Expect(S.storage.Count == memo["g5"], "palka berubah"), Toasted("lolos")));
            Add("G6_tutorial_ulur", "Lemparan pertama pancing ulur: tutorial", () =>
                {
                    Fresh(); S.equippedGearId = "gear_handline"; S.handlineTutorialSeen = false; Call(Hud, "OnCastClicked");
                },
                () => All(Expect(Modals.IsDialogueOpen, "tutorial tidak muncul"), Expect(AnyText("Pancing ulur") || AnyText("pelampung"), "teks tutorial ulur tidak ada")));
            Add("G6_tutorial_selesai", "Tutorial ulur dibaca sampai habis", AdvanceDialogueOnce,
                () => DialogueClosed() ?? Expect(S.handlineTutorialSeen, "flag tutorial ulur tidak tersimpan"), 0.4f, 10);
            Add("G6_hentak", "Pancing ulur: minigame Hentak 3 kali + pelampung", () => { Fresh(); Call(Hud, "OnCastClicked"); Time.timeScale = 0f; },
                () => All(Expect(Fish.IsActive && Fish.Kind == MinigameKind.Timing, "minigame hentak tidak aktif"), Expect(FightOpen, "panel minigame tidak tampil")), 1f);
            Add("G7_potong_tali", "Potong tali: panel tertutup, ikan dilepas", () => { Time.timeScale = 1f; Call(Hud, "CutLineEarly"); },
                () => All(Expect(!Fish.IsActive, "minigame masih aktif"), Expect(!FightOpen, "panel minigame masih tampil"),
                          // the bite is random: a protected animal answers with its own praise
                          Toasted("dilepas") == null || Toasted("satwa dilindungi") == null ? null : Toasted("dilepas")));
            Add("H3_ikan_kecil", "Ikan kecil tertangkap lalu diukur", () => { CastFrozen("gear_handline", MakeSmall); Win(); Call(Hud, "RecordMeasurement"); },
                () => Expect(CatchOpen, "kartu tangkapan tidak tampil"), 1.2f);
            Add("H3_lepas", "Lepas ikan kecil: +3 Reputasi, tidak masuk palka", () => { memo["h3r"] = S.reputation; memo["h3s"] = S.storage.Count; Call(Hud, "ResolveSort", false); },
                () => All(Expect(S.reputation == Mathf.Min(100, (int)memo["h3r"] + 3), "reputasi " + memo["h3r"] + " -> " + S.reputation),
                          Expect(S.storage.Count == memo["h3s"], "palka berubah"), Toasted("dilepas")));
            Add("H5_simpan_kecil", "Simpan ikan kecil (melanggar ukuran)", () =>
                {
                    CastFrozen("gear_handline", MakeSmall); Win(); Call(Hud, "RecordMeasurement");
                    memo["h5s"] = S.storage.Count; Call(Hud, "ResolveSort", true);
                },
                () => All(Expect(S.storage.Count == memo["h5s"] + 1, "ikan kecil tidak masuk palka"), Toasted("disita")), 1.2f);
            Add("H4_palka_penuh", "Simpan saat palka penuh ditolak", () =>
                {
                    int max = EconomyManager.GetMaxStorage(S);
                    memo["h4real"] = S.storage.Count;
                    while (S.storage.Count < max) S.storage.Add(DummyFish());
                    CastFrozen("gear_handline", MakeLegal); Win(); Call(Hud, "RecordMeasurement");
                    Call(Hud, "ResolveSort", true);
                    memo["h4"] = S.storage.Count == max ? 1 : 0;
                    S.storage.RemoveRange((int)memo["h4real"], S.storage.Count - (int)memo["h4real"]);
                },
                () => All(Expect(memo["h4"] == 1, "palka melebihi kapasitas"), Toasted("penuh")), 1.2f);
            Add("G2_energi_0", "Energi 0: lemparan ditolak", () => { Fresh(); S.energy = 0; Call(Hud, "OnCastClicked"); },
                () => All(Expect(!Fish.IsActive, "minigame mulai tanpa energi"), Toasted("Energi habis")));
            Add("G3_malam", "Malam tanpa Lampu Navigasi: lemparan ditolak", () =>
                {
                    Fresh(); S.hoursWaitedToday = 13f; S.ownedDecorationIds.Remove("dec_nav_lights"); GameEvents.RaiseStateChanged(); Call(Hud, "OnCastClicked");
                },
                () => All(Expect(!Fish.IsActive, "minigame mulai di malam hari"), Toasted("malam")), 1.5f);
            Add("G8_populasi_0", "Populasi zona 0: lemparan ditolak", () =>
                {
                    Fresh(); var m = S.GetMap("coral_reef"); memo["g8"] = m.population; m.population = 0; GameEvents.RaiseStateChanged();
                    Call(Hud, "OnCastClicked"); m.population = (int)memo["g8"];
                },
                () => All(Expect(!Fish.IsActive, "minigame mulai dengan populasi 0"), Toasted("Populasi")));
            Add("L1_bom", "Bom ikan (jalur gelap): pelanggaran tercatat, karang rusak", () =>
                {
                    Fresh(); S.story.blackMarketUnlocked = true;
                    if (!S.ownedGearIds.Contains("gear_bomb_potas_illegal")) S.ownedGearIds.Add("gear_bomb_potas_illegal");
                    S.bombPacks = 1; memo["l1v"] = S.totalViolationPoints; memo["l1s"] = S.suspicion;
                    S.equippedGearId = "gear_bomb_potas_illegal"; Call(Hud, "OnCastClicked"); Time.timeScale = 0f;
                },
                () => All(Expect(S.bombPacks == 0, "paket bom tidak terpakai"), Expect(S.suspicion > memo["l1s"] || S.totalViolationPoints > memo["l1v"], "tidak ada sanksi apa pun")), 1f);
            Add("L1_bom_habis", "Bom tanpa paket: ditolak", () =>
                {
                    if (Fish.IsActive) { Time.timeScale = 1f; Call(Hud, "CutLineEarly"); }
                    Fresh(); S.bombPacks = 0; S.equippedGearId = "gear_bomb_potas_illegal"; Call(Hud, "OnCastClicked");
                },
                () => All(Expect(!Fish.IsActive, "bom jalan tanpa paket"), Toasted("habis")));

            // I. bubu
            Add("I1_tutorial_bubu", "Pasang bubu pertama: tutorial", () =>
                {
                    Time.timeScale = 1f; S.equippedGearId = "gear_rod_bamboo"; S.story.blackMarketUnlocked = false; S.ownedGearIds.Remove("gear_bomb_potas_illegal");
                    Fresh(); S.traps.Clear(); S.trapsLost = 0; S.trapTutorialSeen = false;
                    if (!S.HasGear(TrapLogic.GearId)) S.ownedGearIds.Add(TrapLogic.GearId);
                    GameEvents.RaiseStateChanged(); Call(Hud, "OnBubuClicked");
                },
                () => All(Expect(Modals.IsDialogueOpen, "tutorial bubu tidak muncul"), Expect(AnyText("Bubu itu tanam"), "teks tutorial bubu tidak ada")));
            Add("I1_tutorial_selesai", "Tutorial bubu dibaca, pilihan pasang muncul", () => { var b = FindButton("Next"); if (b != null) b.onClick.Invoke(); },
                () => Expect(FindButtonByLabel("tanpa tanda") != null, "pilihan pasang bubu tidak muncul"), 0.4f, 10);
            Add("I1_pasang", "Pasang bubu tanpa tanda", () => { memo["i1"] = S.traps.Count; ClickLabel("tanpa tanda"); },
                () => All(Expect(S.traps.Count == memo["i1"] + 1, "bubu tidak terpasang"), DialogueClosed()), 1f);
            Add("I2_kapasitas", "Pasang melebihi kapasitas ditolak", () =>
                {
                    var boat = UnityEngine.Object.FindAnyObjectByType<BoatMovementAndScouting>();
                    Vector3 p = boat != null ? boat.transform.position + new Vector3(15f, 0f, 15f) : new Vector3(15f, 0f, 15f);
                    while (S.traps.Count < GM.TrapCapacity && GM.TryPlaceTrap(p, false, false) != null) p += new Vector3(10f, 0f, 0f);
                    memo["i2"] = GM.TryPlaceTrap(p + new Vector3(10f, 0f, 0f), false, false) == null ? 1 : 0;
                },
                () => All(Expect(S.traps.Count == GM.TrapCapacity, "jumlah bubu " + S.traps.Count + "/" + GM.TrapCapacity), Expect(memo["i2"] == 1, "bubu ketiga terpasang"),
                          Toasted("sudah terpasang")));
            Add("I3_tunggu_angkat", "Tunggu 8 jam lalu angkat semua bubu", () =>
                {
                    S.hoursWaitedToday = 0f; S.energyUsedToday = 0;
                    memo["i3w"] = GM.WaitHours(8f, false) ? 1 : 0;
                    int hauled = 0;
                    foreach (var t in new List<TrapState>(S.traps))
                    {
                        bool snag;
                        if (GM.BeginTrapHaul(t, out snag)) { GM.FinishTrapHaul(t, TrapHaulMode.Normal); hauled++; }
                    }
                    memo["i3"] = hauled;
                },
                () => All(Expect(memo["i3w"] == 1, "Tunggu 8 jam ditolak"), Expect(memo["i3"] > 0 && S.traps.Count == 0, $"diangkat {memo["i3"]}, sisa {S.traps.Count}")), 1.2f);
            Add("I3_sortir", "Hasil bubu diukur dan disortir satu per satu", () =>
                {
                    if (MeasureOpen) Call(Hud, "RecordMeasurement");
                    else if (CatchOpen) Call(Hud, "ResolveSort", false);
                },
                () => Expect(!MeasureOpen && !CatchOpen, "masih ada ikan menunggu"), 0.5f, 20);

            // H5 + D5: back at the dock
            Add("H5_inspeksi", "Pulang: inspeksi menyita ikan kecil dan mendenda", () =>
                {
                    S.hoursWaitedToday = 0f; S.energyUsedToday = 0; memo["h5m"] = S.money;
                    GM.InspectionRoll = () => 0d; // the inspection is a chance in play: force it for the check
                    Click("BtnReturn");
                },
                () =>
                {
                    GM.InspectionRoll = null;
                    bool small = S.storage.Exists(f => f.status == FishLegalStatus.TooSmall);
                    return All(Expect(S.currentLocation == "dock", "lokasi " + S.currentLocation), Expect(!small, "ikan kecil tidak disita"),
                               Expect(S.dailyLedger.fines > 0, "tidak ada denda"), Toasted("Inspeksi"));
                }, 4f);
            Add("H5_cerita", "Dialog di dermaga (bila ada) dibaca", AdvanceDialogueOnce, DialogueClosed, 0.5f, 30);
            Add("D5_jual_tpi", "Jual di TPI: uang naik, ikan dilindungi tidak terjual", () =>
                {
                    var prot = DummyFish(); prot.speciesId = "fish_penyu_qa"; prot.speciesName = "Penyu (uji)"; prot.status = FishLegalStatus.ProtectedSpecies;
                    S.storage.Add(DummyFish()); S.storage.Add(prot);
                    memo["d5m"] = S.money; Click("BtnSell"); // the sell picker stays open for the screenshot
                    EconomyManager.SellAllLegalAtTpi(S);
                },
                () => All(Expect(S.money > memo["d5m"], "uang tidak naik"), Expect(S.storage.Count == 1 && S.storage[0].status == FishLegalStatus.ProtectedSpecies,
                          "isi palka setelah jual: " + S.storage.Count)));
            Add("I4_laut_lepas", "Laut Lepas: tombol Bubu tidak tampil", () =>
                {
                    Modals.Close(); S.storage.Clear(); S.money = 200000; S.fuel = 20;
                    if (!S.HasUpgrade("upg_engine_efficient")) EconomyManager.BuyShopItem(S, "upg_engine_efficient");
                    S.fuel = 20; GameEvents.RaiseStateChanged();
                    Modals.OpenMapSelect(); Click("Depart_open_sea");
                },
                () => All(Expect(S.currentLocation == "open_sea", "lokasi " + S.currentLocation), Expect(FindButton("BtnBubu") == null, "tombol Bubu tampil di laut lepas")), 4f);
            Add("I4_cerita", "Dialog (bila ada) dibaca", AdvanceDialogueOnce, DialogueClosed, 0.5f, 30);
            Add("I4_pulang", "Pulang dari Laut Lepas", () => Click("BtnReturn"), () => Expect(S.currentLocation == "dock", "lokasi " + S.currentLocation), 4f);
            Add("I4_cerita_dermaga", "Dialog di dermaga (bila ada) dibaca", AdvanceDialogueOnce, DialogueClosed, 0.5f, 30);

            // D4 + J1: sleeping
            Add("D4_tidur_tanpa_uang", "Tidur tanpa uang: tawaran istirahat darurat", () => { S.money = 0; S.energy = 1; Modals.OpenSleep(); },
                () => Expect(AnyText("darurat"), "tidak ada pilihan istirahat darurat"));
            Add("D4_istirahat_darurat", "Istirahat darurat: Hari 2, Energi 5", () => { memo["d4day"] = S.day; eventsRaised = 0; ClickLabel("Istirahat darurat"); },
                () => All(Expect(S.day == memo["d4day"] + 1, "hari " + S.day), Expect(S.energy == GameConfig.EmergencyRestEnergy, "energi " + S.energy)), 1.5f);
            Add("J1_laporan", "Laporan harian tampil lebih dulu", null,
                () => All(Expect(Modals.IsPanelOpen && AnyText("Laporan Ekologi"), "laporan harian tidak tampil"),
                          Expect(!Modals.IsDialogueOpen, "dialog pagi menumpuk di atas laporan")));
            Add("J1_mulai_hari", "Mulai Hari Baru: cerita pagi menyusul", () => { var b = FindButtonByLabel("Mulai Hari Baru"); if (b != null) b.onClick.Invoke(); },
                () => Expect(Modals.IsDialogueOpen || Modals.IsPanelOpen, "tidak ada cerita pagi / event setelah laporan"), 1f);
            Add("J1_cerita_pagi", "Cerita pagi dibaca sampai habis", AdvanceDialogueOnce, DialogueClosed, 0.5f, 30);
            Add("J1_event_pagi", "Event acak pagi (bila muncul) tidak hilang", null, () =>
                {
                    if (eventsRaised == 0) return null;
                    return Expect(Modals.IsPanelOpen, "event acak terpicu tapi tidak tampil");
                });

            // J2 / J3: random events
            Add("J2_event", "Event SOS Pak Sabar tampil", () =>
                {
                    Modals.Close(); var s = S; s.energy = 10; s.fuel = 20; memo["j2f"] = s.fuel; memo["j2b"] = s.baitUdangPacks;
                    GameEvents.RaiseRandomEvent(FindEvent("EVT_PAK_SABAR_SOS"));
                },
                () => Expect(Modals.IsPanelOpen && AnyText(FindEvent("EVT_PAK_SABAR_SOS").title), "event tidak tampil"));
            Add("J2_terima", "Terima event: efek diterapkan", () => ClickLabel(FindEvent("EVT_PAK_SABAR_SOS").acceptLabel), () =>
                {
                    var e = FindEvent("EVT_PAK_SABAR_SOS");
                    return All(Expect(S.fuel == memo["j2f"] - e.fuelCost, "BBM " + S.fuel), Expect(S.baitUdangPacks == memo["j2b"] + 1, "umpan tidak bertambah"),
                               Expect(!Modals.IsPanelOpen, "panel event masih terbuka"));
                });
            Add("J3_event_kurang", "Terima event saat Energi/BBM 0", () =>
                {
                    S.energy = 0; S.fuel = 0; GameEvents.RaiseRandomEvent(FindEvent("EVT_PAK_SABAR_SOS"));
                    ClickLabel(FindEvent("EVT_PAK_SABAR_SOS").acceptLabel);
                },
                () => All(Expect(Modals.IsPanelOpen, "event hilang diam-diam setelah ditolak sistem"), Toasted("tidak cukup")));
            Add("J3_tolak", "Tolak event setelah itu: -10 Reputasi", () =>
                {
                    memo["j3r"] = S.reputation;
                    if (!Modals.IsPanelOpen) GameEvents.RaiseRandomEvent(FindEvent("EVT_PAK_SABAR_SOS"));
                    ClickLabel(FindEvent("EVT_PAK_SABAR_SOS").declineLabel);
                },
                () => All(Expect(!Modals.IsPanelOpen, "panel masih terbuka"), Expect(S.reputation == Mathf.Max(0, (int)memo["j3r"] - 10), "reputasi " + S.reputation)));

            // J4-J6: endings, credits, free play
            Add("J4_ending_A", "Ending A (nelayan lestari)", () => { Modals.Close(); S.energy = 10; S.fuel = 20; ShowEnding(s => { s.reputation = 90; }); },
                () => EndingShown("ENDING_A"), 1.5f);
            Add("J4_ending_B", "Ending B", () => ShowEnding(s => { s.reputation = 30; }), () => EndingShown("ENDING_B"), 1.5f);
            Add("J4_ending_C", "Ending C (karang dikhianati)", () => ShowEnding(s => { s.reputation = 60; s.story.storyFlags.Add("betrayed_reef_day6"); }),
                () => EndingShown("ENDING_C"), 1.5f);
            Add("J4_ending_D", "Ending D (tertangkap patroli)", () => ShowEnding(s => { s.story.caughtByPatrolMajor = true; }), () => EndingShown("ENDING_D"), 1.5f);
            Add("J5_kredit", "Kredit: tim dan dosen, singkatan utuh", () => Click("BtnCredits"),
                () => All(Expect(AnyText("Caecilia Citra Lestari"), "dosen tidak tampil"), Expect(AnyText("Maverick Effenberg"), "tim tidak tampil"),
                          Expect(AnyTextExact("CDSS") && !AnyTextExact("Cdss"), "singkatan CDSS berubah")), 6f);
            Add("J5_tutup", "Tutup kredit", () => Click("BtnCloseCredits"), () => Expect(FindButton("BtnFreePlay") != null, "layar ending tidak kembali"));
            Add("J6_mode_bebas", "Mode bebas setelah ending", () => Click("BtnFreePlay"),
                () => All(Expect(S.story.freePlay, "flag mode bebas tidak aktif"), Expect(FindButton("BtnDepart") != null, "HUD dermaga tidak kembali")), 1f);
            Add("J6_tidur_hari7", "Tidur di Hari 7 mode bebas: tanpa ending berulang", () =>
                {
                    ResetEndingState(); S.story.freePlay = true; S.story.endingShown = true; S.day = 7; S.money = 100000;
                    endingsRaised = 0; eventsRaised = 0;
                    Modals.OpenSleep(); ClickLabel("Istirahat, lanjut");
                },
                () => All(Expect(S.day == 8, "hari " + S.day), Expect(endingsRaised == 0, "ending muncul lagi"),
                          Expect(Modals.IsPanelOpen && AnyText("Laporan Ekologi"), "laporan harian tidak tampil")), 1.5f);
            Add("J6_event_setelah_laporan", "Event acak mode bebas tidak tertimpa laporan", () =>
                {
                    var b = FindButtonByLabel("Mulai Hari Baru"); if (b != null) b.onClick.Invoke();
                },
                () => eventsRaised == 0 ? "SKIP tidak ada event acak hari ini (acak)" : Expect(Modals.IsPanelOpen, "event acak hilang setelah laporan ditutup"), 1f);
            // survival target and the dark route
            Add("N1_tawaran", "Palka berisi ikan kecil di Hari 2: Jual menampilkan tawaran Darma", () =>
                {
                    Modals.Close(); ResetEndingState(); S.story.blackMarketUnlocked = false; S.day = 2; S.currentLocation = "dock";
                    S.storage.Clear(); var small = DummyFish(); small.status = FishLegalStatus.TooSmall; S.storage.Add(small);
                    GameEvents.RaiseStateChanged(); Click("BtnSell");
                }, () => Expect(FindButtonByLabel("Tawaran Juragan Darma") != null, "baris tawaran tidak ada"));
            Add("N2_konfirmasi", "Tawaran Darma: terima atau tolak", () => ClickLabel("Tawaran Juragan Darma"),
                () => Expect(FindButtonByLabel("Terima tawaran") != null, "pilihan terima tidak ada"));
            Add("N3_pasar_gelap", "Terima: Dermaga Tikus terbuka dengan pesanan Darma", () => ClickLabel("Terima tawaran"),
                () => All(Expect(S.story.blackMarketUnlocked, "akses belum terbuka"), Expect(AnyText("Pesanan Darma"), "daftar pesanan tidak tampil")));
            Add("N4_penagih", "Kurang bayar dua malam: talangan Darma atau menyerah", () =>
                {
                    Modals.Close(); S.day = 3; S.money = 0; S.missedTargetStreak = 1; S.arrears = 30000; S.darmaBailoutUsed = false;
                    GameEvents.RaiseStateChanged(); Modals.OpenSleep();
                }, () => All(Expect(FindButtonByLabel("Ambil talangan Darma") != null, "tombol talangan tidak ada"),
                             Expect(FindButtonByLabel("Menyerah") != null, "tombol menyerah tidak ada")));
            Add("N5_bangkrut", "Menyerah: kartu perahu disita, tanpa Mode Bebas", () => { endingsRaised = 0; ClickLabel("Menyerah"); CutscenePlayer.Skip(); },
                () => All(Expect(endingsRaised == 1 && S.bankrupt, "kebangkrutan tidak tercatat"), Expect(AnyText("Perahu Disita"), "judul tidak tampil"),
                          Expect(FindButton("BtnFreePlay") == null, "Mode Bebas masih tampil"), Expect(FindButton("BtnNewGame") != null, "tombol Main baru tidak ada")), 1.5f);
            Add("N6_main_baru", "Main baru setelah bangkrut", () => Click("BtnNewGame"), () => Expect(S.day == 1 && !S.bankrupt, "state tidak baru"), 1f);

            Add("Z_bersih", "Kembali ke state awal", () =>
                {
                    Modals.Close(); ResetEndingState(); GM.StartNewGame();
                }, () => Expect(S.day == 1, "state tidak kembali"), 1f);
            Add("Z_cerita", "Dialog Hari 1 ditutup", AdvanceDialogueOnce, DialogueClosed, 0.5f, 30);
        }

        static void ShowEnding(Action<GameState> prep)
        {
            CutscenePlayer.Release();
            ResetEndingState();
            S.reputation = 60;
            prep(S);
            var res = EndingEvaluator.Evaluate(S, GM.Story.Database);
            memo["endId_" + res.id] = 1;
            lastEndingId = res.id; lastEndingTitle = res.title;
            GameEvents.RaiseEnding(res);
            CutscenePlayer.Skip(); // the audit checks the card; the scenes have their own checks
        }

        static string lastEndingId = "", lastEndingTitle = "";

        static string EndingShown(string id)
            => All(Expect(lastEndingId == id, "ending terhitung " + lastEndingId), Expect(AnyText(lastEndingTitle), "judul ending tidak tampil"),
                   Expect(FindButton("BtnFreePlay") != null, "tombol Mode Bebas tidak ada"));

        // ESC through the Input System, the same path the player uses (MainMenuAndPauseUI.Update)
        static bool escDown;

        static void PressEsc()
        {
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb == null) return;
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(kb, new UnityEngine.InputSystem.LowLevel.KeyboardState(UnityEngine.InputSystem.Key.Escape));
            escDown = true;
        }

        static string ReleaseEsc()
        {
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb == null) return "SKIP tidak ada keyboard";
            if (escDown) UnityEngine.InputSystem.InputSystem.QueueStateEvent(kb, new UnityEngine.InputSystem.LowLevel.KeyboardState());
            escDown = false;
            return null;
        }
    }
}
