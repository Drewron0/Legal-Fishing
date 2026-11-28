// Handles all dock & narrative modals: MapSelect, TPI/BlackMarket, Shop/Fuel, Sleep/Report,
// HarborHelper, Dialogue/Choices, Reference Guide/Fishdex, and Ending Screen.
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Tone = DermagaLestari.UIStyleHelper.Tone;

namespace DermagaLestari
{
    public class DockModalsController : MonoBehaviour
    {
        Canvas modalCanvas;
        GameObject panelRoot;
        TextMeshProUGUI headerTxt, bodyTxt;
        RectTransform contentList;
        ScrollRect listScroll;
        DialogueRequest activeDialogue;
        int dialogueLineIdx;

        void Awake()
        {
            BuildModalShell();
        }

        void OnEnable()
        {
            GameEvents.DialogueRequested += OpenDialogue;
            GameEvents.RandomEventRequested += OpenRandomEvent;
            GameEvents.EndingTriggered += OpenEnding;
        }

        void OnDisable()
        {
            GameEvents.DialogueRequested -= OpenDialogue;
            GameEvents.RandomEventRequested -= OpenRandomEvent;
            GameEvents.EndingTriggered -= OpenEnding;
        }

        void BuildModalShell()
        {
            modalCanvas = UIStyleHelper.CreateOverlayCanvas("ModalsCanvas", 20);
            modalCanvas.transform.SetParent(transform, false);

            var bg = UIStyleHelper.CreatePanel(modalCanvas.transform, "ModalBackdrop", new Color(0f, 0.04f, 0.10f, 0.72f),
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            panelRoot = bg.gameObject;

            var card = UIStyleHelper.CreatePanel(bg, "ModalCard", UIStyleHelper.NavyCard,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(820f, 620f));
            UIStyleHelper.StyleCard(card);
            UIStyleHelper.AddHeaderStrip(card, 68f);

            headerTxt = UIStyleHelper.CreateText(card, "Header", "Menu", 22, Color.white, TextAnchor.MiddleLeft, FontStyle.Bold);
            headerTxt.rectTransform.offsetMin = new Vector2(24, 552);
            headerTxt.rectTransform.offsetMax = new Vector2(-80, 0);
            headerTxt.textWrappingMode = TextWrappingModes.NoWrap;
            headerTxt.enableAutoSizing = true;
            headerTxt.fontSizeMin = 16;
            headerTxt.fontSizeMax = 22;

            var closeBtn = UIStyleHelper.CreateButton(card, "CloseBtn", "X", new Color(0.65f, 0.2f, 0.2f), Color.white, Close, new Vector2(44, 44));
            var cRt = closeBtn.GetComponent<RectTransform>();
            cRt.anchorMin = cRt.anchorMax = new Vector2(1, 1);
            cRt.anchoredPosition = new Vector2(-36, -34);

            bodyTxt = UIStyleHelper.CreateText(card, "Body", "", 16, UIStyleHelper.TextBody, TextAnchor.UpperLeft);
            bodyTxt.rectTransform.offsetMin = new Vector2(24, 340);
            bodyTxt.rectTransform.offsetMax = new Vector2(-24, -84);
            bodyTxt.lineSpacing = 8f;

            var listPanel = UIStyleHelper.CreatePanel(card, "ActionList", UIStyleHelper.NavyInset,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 175f), new Vector2(770f, 320f));
            UIStyleHelper.StyleCard(listPanel, false, UIStyleHelper.NavyInset);
            contentList = UIStyleHelper.MakeScrollList(listPanel);
            listScroll = listPanel.GetComponent<ScrollRect>();

            panelRoot.SetActive(false);
        }

        void ClearList()
        {
            for (int i = contentList.childCount - 1; i >= 0; i--)
            {
                var child = contentList.GetChild(i);
                child.SetParent(null, false); // leave the layout now; Destroy only happens at end of frame
                Destroy(child.gameObject);
            }
            contentList.anchoredPosition = Vector2.zero;
            listScroll.velocity = Vector2.zero;
        }

        void AddRow(string title, string subtitle, string badge, Tone accent, Tone badgeTone, UnityEngine.Events.UnityAction onClick)
            => UIStyleHelper.CreateRowCard(contentList, title, subtitle, badge, accent, badgeTone, onClick, string.IsNullOrEmpty(subtitle) ? 50f : 58f);

        void AddActionBtn(string label, Color col, UnityEngine.Events.UnityAction onClick)
        {
            UIStyleHelper.CreateButton(contentList, "Btn", label, col, Color.white, onClick, new Vector2(740, 44));
        }

        public void Close() => panelRoot.SetActive(false);

        // ------------------------------------------------------------------ Map Selection
        public void OpenMapSelect()
        {
            var gm = GameManager.Instance;
            var s = gm.State;
            ClearList();
            headerTxt.text = "Pilih Zona Penangkapan Ikan (Permen KP 18/2021)";
            bodyTxt.text = $"BBM Tersedia: {s.fuel}/20 | Energi: {s.energy}/10\nPilih zona tujuan (biaya BBM pulang-pergi dipotong di awal).";

            foreach (var kv in GameDatabase.Maps)
            {
                var def = kv.Value;
                var mState = s.GetMap(def.id);
                int fuel = gm.GetMapFuelCost(def.id);
                bool closed = EcoPopulationManager.IsMapClosed(s, def.id);
                string info = $"{def.name} — Pop: {mState.population}/{def.maxPopulation} | Limit PIT: {def.sustainableLimit}/hr | {fuel} BBM" + (closed ? $" [TUTUP s.d Hari {mState.closedUntilDay}]" : "");
                AddActionBtn(info, closed ? Color.gray : new Color(0.05f, 0.48f, 0.78f), () =>
                {
                    if (gm.TryDepartToMap(def.id, GameHUDController.LoadUnityScene)) Close();
                });
            }
            panelRoot.SetActive(true);
        }

        // ------------------------------------------------------------------ Market (TPI vs Dermaga Tikus)
        public void OpenMarket(bool blackMarket)
        {
            var s = GameManager.Instance.State;
            ClearList();
            headerTxt.text = blackMarket ? "Dermaga Tikus (Pasar Gelap Malam)" : "Tempat Pelelangan Ikan (TPI Resmi)";

            int estTotal = 0;
            int legalCount = 0;
            foreach (var f in s.storage)
            {
                if (blackMarket) estTotal += EconomyManager.GetBlackMarketPrice(f);
                else if (f.status == FishLegalStatus.LegalSize) { estTotal += EconomyManager.GetLegalTpiPrice(s, f); legalCount++; }
            }

            bodyTxt.text = blackMarket
                ? $"Juragan Darma membeli SEMUA isi palka ({s.storage.Count} ikan) tanpa tanya ukuran, namun +20 Kecurigaan & -10 Reputasi.\nEstimasi: Rp{estTotal:N0}"
                : $"Hanya ikan berukuran legal yang dibeli TPI Resmi. {(EconomyManager.HasEcolabelBonus(s) ? "Bonus Ekolabel +25% AKTIF!" : "Capai Reputasi >= 70 & 0 pelanggaran untuk Ekolabel +25%!")}\nIkan Legal: {legalCount}/{s.storage.Count} | Estimasi: Rp{estTotal:N0}";

            if (blackMarket)
            {
                AddActionBtn($"Jual Semua ke Dermaga Tikus (+Rp{estTotal:N0})", new Color(0.65f, 0.18f, 0.22f), () =>
                {
                    EconomyManager.SellAllAtBlackMarket(s);
                    OpenMarket(true);
                });
            }
            else
            {
                AddActionBtn($"Jual Semua Ikan Legal di TPI (+Rp{estTotal:N0})", new Color(0.08f, 0.62f, 0.42f), () =>
                {
                    EconomyManager.SellAllLegalAtTpi(s);
                    OpenMarket(false);
                });
            }
            panelRoot.SetActive(true);
        }

        // ------------------------------------------------------------------ Shop & SPBUN
        public void OpenShop()
        {
            var s = GameManager.Instance.State;
            ClearList();
            int fuelPrice = EconomyManager.GetCurrentFuelPrice(s);
            headerTxt.text = "Toko Alat Pancing, Perlengkapan & SPBUN";
            bodyTxt.text = $"Uang: Rp{s.money:N0} | BBM: {s.fuel}/20 (Rp{fuelPrice:N0}/unit{(EconomyManager.HasFuelSubsidy(s) ? " - Subsidi 30%" : "")}) | Utang Darma: Rp{s.tengkulakDebt:N0}";

            AddRow("Isi +5 BBM (SPBUN)", $"Stok BBM {s.fuel}/20", $"Rp{fuelPrice * 5:N0}", Tone.Ocean, Tone.Slate, () => { EconomyManager.BuyFuel(s, 5); OpenShop(); });

            if (s.tengkulakDebt > 0)
                AddRow("Cicil Utang Darma", $"Sisa utang Rp{s.tengkulakDebt:N0}", "Rp20.000", Tone.Amber, Tone.Amber, () => { EconomyManager.PayDarmaDebt(s, 20000); OpenShop(); });

            foreach (var g in GameDatabase.Gears)
            {
                if (g.requiresBlackMarket && !s.story.blackMarketUnlocked) continue;
                bool owned = g.category != GearCategory.Destructive && s.HasGear(g.id);
                bool equipped = s.equippedGearId == g.id;
                bool illegal = g.category == GearCategory.NetIllegal || g.category == GearCategory.Destructive;
                string badge = equipped ? "TERPASANG" : owned ? "PASANG" : $"Rp{g.price:N0}";
                Tone badgeTone = equipped ? Tone.Emerald : owned ? Tone.Ocean : Tone.Slate;
                AddRow($"Alat: {g.name}", g.description, badge, illegal ? Tone.Crimson : owned ? Tone.Emerald : Tone.Ocean, badgeTone,
                    () => { EconomyManager.BuyGear(s, g.id); OpenShop(); });
            }

            foreach (var item in GameDatabase.ShopItems)
            {
                bool owned = item.isPermanent && (s.HasUpgrade(item.id) || s.HasDecoration(item.id) || (item.id == "cons_guide_kkp" && s.hasPocketGuide));
                if (owned) continue;
                AddRow(item.name, item.description, $"Rp{item.price:N0}", Tone.Ocean, Tone.Slate, () => { EconomyManager.BuyShopItem(s, item.id); OpenShop(); });
            }

            panelRoot.SetActive(true);
        }

        // ------------------------------------------------------------------ Sleep & Daily Report
        public void OpenSleep()
        {
            var s = GameManager.Instance.State;
            int upkeep = EconomyManager.GetCurrentDailyUpkeep(s);
            ClearList();
            headerTxt.text = $"Penginapan — Akhir Hari {s.day}";
            bodyTxt.text = $"Biaya hidup, tambat & perawatan perahu hari ini: Rp{upkeep:N0}.\nJika uang kurang, tersedia Emergency Rest gratis (Energi pulih 5/10).";

            if (s.money >= upkeep)
            {
                AddActionBtn($"Istirahat & Lanjut ke Hari {s.day + 1} (-Rp{upkeep:N0})", new Color(0.72f, 0.44f, 0.08f), () =>
                {
                    var rep = GameManager.Instance.EndDayAndSleep(false);
                    if (!GameManager.Instance.State.story.endingShown) ShowDailyReport(s.day - 1, rep);
                });
            }
            else
            {
                AddActionBtn($"Emergency Rest Gratis (Energi 5/10)", new Color(0.25f, 0.45f, 0.68f), () =>
                {
                    var rep = GameManager.Instance.EndDayAndSleep(true);
                    if (!GameManager.Instance.State.story.endingShown) ShowDailyReport(s.day - 1, rep);
                });
            }
            panelRoot.SetActive(true);
        }

        void ShowDailyReport(int finishedDay, List<DailyZoneRecoverySummary> summary)
        {
            ClearList();
            headerTxt.text = $"Laporan Ekologi & Keuangan Hari {finishedDay}";
            string txt = "";
            if (summary != null)
            {
                foreach (var z in summary)
                    txt += $"• {z.mapName}: Populasi {z.prevPop} -> {z.nextPop}/{z.maxPop} (+{z.recoveredDelta}) | Sampah: {z.trashCount}\n";
            }
            txt += $"\nEcoKeseluruhan: {EcoPopulationManager.CalculateEcoPercent(GameManager.Instance.State)}% | Reputasi: {GameManager.Instance.State.reputation}/100";
            bodyTxt.text = txt;
            AddActionBtn("Mulai Hari Baru", new Color(0.08f, 0.62f, 0.42f), Close);
            panelRoot.SetActive(true);
        }

        public void OpenHarborHelper()
        {
            var s = GameManager.Instance.State;
            ClearList();
            headerTxt.text = "Harbor Helper — Kerja Tambahan Dermaga (+Rp12.000)";
            bodyTxt.text = "Dana menipis? Bantu Pak Sabar dan Mbak Sari di dermaga (0 Energi, 1x per hari).";
            AddActionBtn("1. Sortir Peti Ikan (+Rp12.000)", new Color(0.10f, 0.62f, 0.42f), () => { EconomyManager.CompleteHarborHelper(s, "Sortir Peti"); Close(); });
            AddActionBtn("2. Bersihkan Dermaga (+Rp12.000)", new Color(0.10f, 0.62f, 0.42f), () => { EconomyManager.CompleteHarborHelper(s, "Bersihkan Dermaga"); Close(); });
            AddActionBtn("3. Rapikan Jaring Koperasi (+Rp12.000)", new Color(0.10f, 0.62f, 0.42f), () => { EconomyManager.CompleteHarborHelper(s, "Rapikan Jaring"); Close(); });
            panelRoot.SetActive(true);
        }

        public void OpenReference()
        {
            var s = GameManager.Instance.State;
            ClearList();
            headerTxt.text = "Buku Saku Hukum KKP & Fishdex";
            bodyTxt.text = "Ukuran legal minimum & status perlindungan tiap spesies, beserta catatan tangkapanmu.\n" +
                           "<color=#34D399>LEGAL</color> = boleh disimpan bila ≥ ukuran minimum · <color=#F87171>DILINDUNGI / CITES II</color> = wajib dilepas.";
            foreach (var sp in GameDatabase.Species)
            {
                var fx = s.fishdex.Find(e => e.speciesId == sp.id);
                bool banned = sp.isProtected || sp.isCitesRestricted;
                string badge = sp.isProtected ? "DILINDUNGI" : sp.isCitesRestricted ? "CITES II" : $"LEGAL ≥ {sp.minLegalSizeCm} cm";
                string rec = fx != null ? $"Tertangkap {fx.caughtCount}× · Rekor {fx.bestSizeCm} cm" : "Belum tercatat";
                AddRow(sp.localName, $"{sp.scientificName}  ·  {rec}", badge, banned ? Tone.Crimson : Tone.Emerald, banned ? Tone.Crimson : Tone.Emerald, null);
            }
            AddActionBtn("Tutup", new Color(0.25f, 0.35f, 0.5f), Close);
            panelRoot.SetActive(true);
        }

        // ------------------------------------------------------------------ Dialogue & Ending
        void OpenDialogue(DialogueRequest req)
        {
            activeDialogue = req;
            dialogueLineIdx = 0;
            RenderDialogueLine();
        }

        void RenderDialogueLine()
        {
            if (activeDialogue == null || activeDialogue.lines.Length == 0) { Close(); return; }
            ClearList();
            var line = activeDialogue.lines[dialogueLineIdx];
            headerTxt.text = line.speaker;
            bodyTxt.text = line.text;

            bool isLast = dialogueLineIdx >= activeDialogue.lines.Length - 1;
            if (!isLast)
            {
                AddActionBtn("Lanjut >>", new Color(0.05f, 0.52f, 0.78f), () => { dialogueLineIdx++; RenderDialogueLine(); });
            }
            else if (activeDialogue.choices != null && activeDialogue.choices.Length > 0)
            {
                foreach (var c in activeDialogue.choices)
                {
                    var choice = c;
                    AddActionBtn(choice.label, new Color(0.08f, 0.56f, 0.45f), () =>
                    {
                        Close();
                        choice.onPick?.Invoke();
                    });
                }
            }
            else
            {
                AddActionBtn("Tutup", new Color(0.12f, 0.52f, 0.42f), () =>
                {
                    var cb = activeDialogue.onComplete;
                    Close();
                    cb?.Invoke();
                });
            }
            panelRoot.SetActive(true);
        }

        void OpenRandomEvent(RandomEventData evt)
        {
            if (evt == null) return;
            ClearList();
            headerTxt.text = $"KEJADIAN HARIAN: {evt.title}";
            bodyTxt.text = evt.description;
            AddActionBtn(evt.acceptLabel, new Color(0.08f, 0.62f, 0.42f), () =>
            {
                Close();
                GameManager.Instance.ResolveRandomEvent(evt, true);
            });
            AddActionBtn(evt.declineLabel, new Color(0.38f, 0.42f, 0.50f), () =>
            {
                Close();
                GameManager.Instance.ResolveRandomEvent(evt, false);
            });
            panelRoot.SetActive(true);
        }

        void OpenEnding(EndingResult res)
        {
            ClearList();
            headerTxt.text = $"HASIL AKHIR: {res.title}";
            bodyTxt.text = $"{res.subtitle}\n\n{res.body}\n\nEcoHealth: {res.ecoPercent}% | Reputasi: {res.reputation}/100 | Pelanggaran: {res.totalViolations}\n\n{res.callToAction}";
            AddActionBtn("Lanjut Mode Bebas (Free Play)", new Color(0.08f, 0.62f, 0.42f), () =>
            {
                EndingEvaluator.EnableFreePlay(GameManager.Instance.State);
                Close();
            });
            AddActionBtn("Mulai Permainan Baru (Hari 1)", new Color(0.05f, 0.48f, 0.78f), () =>
            {
                Close();
                GameManager.Instance.StartNewGame();
            });
            panelRoot.SetActive(true);
        }
    }
}
