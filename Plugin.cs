// SPDX-License-Identifier: GPL-3.0-only
// Copyright 2026 ALAN_TEAM
using System;
using System.Collections.Generic;
using BepInEx;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace AlanTeam.PlanetLootScan;

[BepInPlugin(Id, "Planet Loot Scan", "1.0.3")]
[BepInDependency("funfoxrr.PlanetLoot", BepInDependency.DependencyFlags.SoftDependency)]
[BepInDependency("ALAN_TEAM.LethalChinese", BepInDependency.DependencyFlags.SoftDependency)]
public sealed class Plugin : BaseUnityPlugin
{
    const string Id = "ALAN_TEAM.PlanetLootScan";
    static Plugin live;
    readonly Harmony hooks = new(Id);
    readonly HashSet<GrabbableObject> items = new();
    ConfigEntry<float> seconds, offsetY, size;
    ConfigEntry<string> language;
    ConfigEntry<bool> showEmpty, requireInside, showRecovery, shipScan;
    GameObject counterRoot;
    TextMeshProUGUI readout, lowerReadout;
    HUDManager owner;
    RectTransform panel;
    float expires, reconcileAt;
    bool dirty = true;
    bool installed;

    void Awake()
    {
        if (Chainloader.PluginInfos.ContainsKey("funfoxrr.PlanetLoot"))
        {
            Logger.LogWarning("Disable ShowLootOnPlanet to use Planet Loot Scan. No hooks installed.");
            return;
        }
        seconds = Config.Bind("HUD", "Seconds", 3f, new ConfigDescription("Display time.\n[中文] （仅客户端生效，即时生效，范围 0.5~12 秒，默认 3）每次按右键扫描后 HUD 统计条的停留显示时长。", new AcceptableValueRange<float>(.5f, 12f)));
        offsetY = Config.Bind("HUD", "OffsetY", 0f, new ConfigDescription("Vertical offset below TOTAL.\n[中文] （仅客户端生效，即时生效，范围 -160~160，默认 0）双行统计默认位于原版总价下方，正值上移、负值下移。", new AcceptableValueRange<float>(-160f, 160f)));
        size = Config.Bind("HUD", "TextFontSize", 20f, new ConfigDescription("Maximum scan text size.\n[中文] （仅客户端生效，即时生效，范围 10~28，默认 20）统计文本字号上限（启用自动缩放时不超过此值）。", new AcceptableValueRange<float>(10f, 28f)));
        language = Config.Bind("HUD", "Language", "Auto", new ConfigDescription("Auto uses Chinese if LethalChinese is loaded.\n[中文] （仅客户端生效，即时生效，可选 Auto / English / 简体中文 / 繁體中文，默认 Auto）显示语言；Auto 在检测到 LethalChinese 时自动使用中文，否则使用英文。", new AcceptableValueList<string>("Auto", "English", "简体中文", "繁體中文")));
        showRecovery = Config.Bind("HUD", "ShowRecovery", true, "Show ship inventory above the remaining scrap value and count.\n[中文] （仅客户端生效，即时生效，默认 true）开启后上行显示飞船库存，下行显示星球剩余废料价值与件数；关闭后仅显示星球剩余废料价值与件数。");
        showEmpty = Config.Bind("HUD", "ShowEmpty", false, "Show a zero total when no scrap remains on the planet.\n[中文] （仅客户端生效，即时生效，默认 false）开启后当星球与船内均无废料时仍显示 0 价值统计；关闭后无废料时隐藏 HUD。");
        shipScan = Config.Bind("Scan", "ShipScan", true, "Show all ship and cruiser scrap on board or in orbit, including previous days.\n[中文] （仅客户端生效，即时生效，默认 true）开启后在飞船内或在轨扫描时显示飞船与巡航车总库存（含往日与可选 HQoL 仓储）；关闭后仅在降落星球扫描时触发。");
        requireInside = Config.Bind("Scan", "RequireInsideFacility", true, "Only trigger planet loot scan after landing and while inside the facility.\n[中文] （仅客户端生效，即时生效，默认 true）开启后仅在飞船已降落且进入设施室内时触发星球剩余废料扫描；关闭后降落至星球室外也可触发。");
        live = this;
        try
        {
            hooks.PatchAll(typeof(ScanHooks));
            SceneManager.sceneLoaded += Loaded;
            SceneManager.sceneUnloaded += Unloaded;
            installed = true;
            Logger.LogInfo("Planet Loot Scan active (ship, cruiser and planet).");
        }
        catch (Exception ex) { hooks.UnpatchSelf(); live = null; Logger.LogError(ex); }
    }

    [HarmonyPatch]
    static class ScanHooks
    {
        [HarmonyPrefix, HarmonyPatch(typeof(HUDManager), "PingScan_performed")]
        static void Before(float ___playerPingingScan, out bool __state) => __state = ___playerPingingScan <= -1f;

        [HarmonyPostfix, HarmonyPatch(typeof(HUDManager), "PingScan_performed")]
        static void After(HUDManager __instance, InputAction.CallbackContext context, float ___playerPingingScan, bool __state)
        {
            if (!__state || ___playerPingingScan <= 0 || !context.performed || !live) return;
            try { live.Show(__instance); }
            catch (Exception e) { live.ResetView(); live.Logger.LogWarning(e); }
        }

        [HarmonyPostfix, HarmonyPatch(typeof(GrabbableObject), "Start")]
        static void Created(GrabbableObject __instance) { if (live && __instance) live.items.Add(__instance); }

        [HarmonyPostfix, HarmonyPatch(typeof(GrabbableObject), "SetScrapValue")]
        static void Valued(GrabbableObject __instance) => Created(__instance);

        [HarmonyPrefix, HarmonyPatch(typeof(GrabbableObject), "OnDestroy")]
        static void Removed(GrabbableObject __instance) { if (live) live.items.Remove(__instance); }
    }

    void Loaded(Scene scene, LoadSceneMode mode) => dirty = true;
    void Unloaded(Scene scene)
    {
        items.Clear();
        dirty = true;
        ResetView();
    }

    static bool InCruiser(GrabbableObject item, VehicleController[] trucks)
    {
        if (item.isHeld || item.isHeldByEnemy) return false;
        foreach (var truck in trucks)
        {
            if (!truck || truck.carDestroyed || !truck.physicsRegion) continue;
            var region = truck.physicsRegion;
            if (region.physicsTransform && item.transform.IsChildOf(region.physicsTransform)) return true;
            var cargo = region.itemDropCollider ? region.itemDropCollider : region.physicsCollider;
            if (cargo && cargo.enabled && cargo.gameObject.activeInHierarchy && cargo.bounds.Contains(item.transform.position) &&
                (cargo.ClosestPoint(item.transform.position) - item.transform.position).sqrMagnitude < .0001f)
                return true;
        }
        return false;
    }

    static int StorageValue()
    {
        foreach (var pair in Chainloader.PluginInfos)
        {
            if (!pair.Key.StartsWith("OreoM.HQoL", StringComparison.OrdinalIgnoreCase) || !pair.Value.Instance) continue;
            try
            {
                var type = pair.Value.Instance.GetType().Assembly.GetType("HQoL.Network.HQoLNetwork");
                var instance = type?.GetProperty("Instance")?.GetValue(null);
                if (instance == null) continue;
                var total = type.GetField("totalStorageValue")?.GetValue(instance);
                if (total is Unity.Netcode.NetworkVariable<int> amount) return amount.Value;
            }
            catch (Exception ex) { live.Logger.LogDebug(ex.Message); }
        }
        return 0;
    }

    void Show(HUDManager hud)
    {
        if (!hud || !hud.HUDContainer || !hud.totalValueText) return;

        var round = StartOfRound.Instance;
        var player = GameNetworkManager.Instance ? GameNetworkManager.Instance.localPlayerController : null;
        if (!round || !player || player.isPlayerDead || !player.isPlayerControlled) return;

        bool shipOnly = round.inShipPhase || !round.shipHasLanded;
        bool company = !shipOnly && TimeOfDay.Instance && FindFirstObjectByType<DepositItemsDesk>();
        bool onShip = player.isInHangarShipRoom || player.isInElevator;
        // At the Company UISellTracker owns the whole readout, even while its UI is hidden.
        if (Chainloader.PluginInfos.ContainsKey("slapitnow.uiselltracker") &&
            (company || SceneManager.GetSceneByName("CompanyBuilding").isLoaded))
        {
            HideCounters();
            return;
        }
        bool showShip = shipScan.Value && (round.inShipPhase || onShip || company);
        if (!showShip && (company || !Ledger.CanScan(round.shipHasLanded, round.inShipPhase, player.isInsideFactory, requireInside.Value)))
        {
            HideCounters();
            return;
        }

        if (dirty || Time.unscaledTime >= reconcileAt)
        {
            items.Clear();
            foreach (var item in UnityEngine.Object.FindObjectsByType<GrabbableObject>(
                FindObjectsInactive.Exclude, FindObjectsSortMode.None)) items.Add(item);
            dirty = false;
            reconcileAt = Time.unscaledTime + 30;
        }

        var tally = new Ledger();
        tally.AddStorage(StorageValue());
        var trucks = UnityEngine.Object.FindObjectsByType<VehicleController>(
            FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        foreach (var item in items)
        {
            if (!item || !item.itemProperties || !item.itemProperties.isScrap) continue;
            tally.Include(item.gameObject.activeInHierarchy, item.itemProperties.isScrap,
                item.isInShipRoom, item.isInElevator, item.scrapPersistedThroughRounds, item.scrapValue, InCruiser(item, trucks));
        }

        if (owner != hud) ResetView();
        bool hasShipLoot = (shipOnly || showRecovery.Value) && tally.ShipTotal > 0;
        bool hasPlanetLoot = !shipOnly && tally.Count > 0;
        if (!company && !showEmpty.Value && !hasShipLoot && !hasPlanetLoot)
        {
            HideCounters();
            return;
        }

        if (!counterRoot || !readout)
            CreatePanel(hud);
        if (!counterRoot || !readout) return;

        var lang = language.Value;
        bool chinese = lang == "简体中文" || lang == "繁體中文" ||
            (lang == "Auto" && Chainloader.PluginInfos.ContainsKey("ALAN_TEAM.LethalChinese"));
        string text = company
            ? tally.FormatCompany(chinese, lang == "繁體中文", TimeOfDay.Instance.quotaFulfilled,
                TimeOfDay.Instance.profitQuota, Mathf.RoundToInt(round.companyBuyingRate * 100f))
            : tally.Format(chinese, showRecovery.Value, shipOnly, lang == "繁體中文");
        int split = text.IndexOf('\n');
        bool twoRows = split >= 0;
        Position(owner.scanInfoAnimator && owner.scanInfoAnimator.isActiveAndEnabled &&
            owner.scanInfoAnimator.GetBool(Display));
        lowerReadout.transform.parent.gameObject.SetActive(twoRows);
        PrepareRow(readout, twoRows ? text.Substring(0, split) : text, out upper);
        if (twoRows) PrepareRow(lowerReadout, text.Substring(split + 1), out lower);
        else lower = default;
        bool refresh = counterRoot.activeSelf && opened;
        started = Time.unscaledTime;
        expires = started + seconds.Value;
        if (refresh) { SetReveal(1, 1); FinishNumbers(); return; }
        step = 0;
        opened = false;
        nextTick = 0;
        counterRoot.SetActive(true);
        SetReveal(0, 0);
    }

    const float Width = 224f;
    static readonly int Display = Animator.StringToHash("display");
    RectTransform stockBar, content, driverBar, driverNumber;
    Animator driver;
    RectMask2D mask;
    Vector2 lastReveal = new(-1, -1);
    bool opened, belowTotal;
    float started, openedAt, nextTick;
    long step;
    Amount upper, lower;

    void Position(bool below)
    {
        // Clear the fourth inventory slot when TOTAL occupies the usual bracket position.
        belowTotal = below;
        panel.localPosition = below
            ? new Vector3(161f, -119f + offsetY.Value, 0)
            : new Vector3(105f, -66f + offsetY.Value, 0);
    }

    struct Amount
    {
        public string prefix, suffix, full;
        public long target, shown;

        public void Draw(TextMeshProUGUI row, long limit, float progress)
        {
            if (full == null || shown == target) return;
            long value = Ledger.DisplayAmount(target, limit, progress);
            if (value == shown) return;
            shown = value;
            row.text = value == target ? full : prefix + value + suffix;
        }
    }

    void PrepareRow(TextMeshProUGUI row, string value, out Amount amount)
    {
        row.fontSizeMax = Mathf.Clamp(size.Value, 10f, 28f);
        row.fontSizeMin = 5f;
        int first = value.IndexOf('$') + 1;
        int end = first;
        while (end < value.Length && char.IsDigit(value[end])) end++;
        amount = default;
        if (first > 0 && long.TryParse(value.Substring(first, end - first), out long total) && total > 0)
        {
            amount = new Amount { prefix = value.Substring(0, first), suffix = value.Substring(end), full = value, target = total };
            row.text = amount.prefix + "0" + amount.suffix;
        }
        else row.text = value;
    }

    void FinishNumbers()
    {
        upper.Draw(readout, 0, 1);
        lower.Draw(lowerReadout, 0, 1);
    }

    static RectTransform Node(string name, Transform parent)
    {
        var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        rect.SetParent(parent, false);
        return rect;
    }

    void CreatePanel(HUDManager hud)
    {
        ResetView();
        owner = hud;
        stockBar = (RectTransform)hud.totalValueText.transform.parent;
        var root = Node("PlanetLootCounter", stockBar.parent);
        counterRoot = root.gameObject;
        counterRoot.SetActive(false);
        root.sizeDelta = Vector2.zero;
        // V81 animates Image width and Image/TotalNum position separately. Bind the
        // game's controller to empty transforms for scans that have no vanilla total.
        if (hud.scanInfoAnimator && hud.scanInfoAnimator.runtimeAnimatorController)
        {
            driverBar = Node("Image", root);
            driverBar.sizeDelta = new Vector2(168.6f, 34.9f);
            driverNumber = Node("TotalNum", driverBar);
            driver = root.gameObject.AddComponent<Animator>();
            driver.runtimeAnimatorController = hud.scanInfoAnimator.runtimeAnimatorController;
            driver.updateMode = AnimatorUpdateMode.UnscaledTime;
        }
        panel = Node("Reveal", root);
        panel.pivot = Vector2.up;
        panel.localRotation = Quaternion.Euler(0, 7, 0);
        panel.sizeDelta = new Vector2(Width, 54f);
        mask = panel.gameObject.AddComponent<RectMask2D>();
        lastReveal = new Vector2(-1, -1);
        content = Node("Lines", panel);
        content.anchorMin = content.anchorMax = content.pivot = new Vector2(1, 1);
        content.sizeDelta = panel.sizeDelta;
        var template = hud.HUDContainer.transform.Find("BottomMiddle/ValueCounter");
        var sample = template ? template.GetComponentInChildren<TextMeshProUGUI>(true) : null;
        readout = CreateRow("Inventory", 0f, sample);
        lowerReadout = CreateRow("Details", 26f, sample);
    }

    static void Stroke(RectTransform parent, Vector2 a, Vector2 b, Color color)
    {
        var rect = Node("Stroke", parent);
        rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.up;
        rect.anchoredPosition = a;
        rect.sizeDelta = new Vector2((b-a).magnitude, 1.15f);
        rect.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(b.y-a.y, b.x-a.x) * Mathf.Rad2Deg);
        var line = rect.gameObject.AddComponent<Image>();
        line.color = color;
        line.raycastTarget = false;
    }

    TextMeshProUGUI CreateRow(string name, float top, TextMeshProUGUI sample)
    {
        var line = Node(name, content);
        line.anchorMin = line.anchorMax = line.pivot = Vector2.up;
        line.anchoredPosition = new Vector2(1, -top);
        line.sizeDelta = new Vector2(Width - 1, 25f);
        var tint = sample ? sample.color : new Color(0, 1, .498f, 1);
        tint.a *= .84f;
        Stroke(line, new Vector2(0,-4), new Vector2(12,-20), tint);
        Stroke(line, new Vector2(11,-20), new Vector2(55,-20), tint);
        var rect = Node("Value", line);
        rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.up;
        rect.anchoredPosition = new Vector2(22, 0);
        rect.sizeDelta = new Vector2(Width - 24, 21);
        var row = rect.gameObject.AddComponent<TextMeshProUGUI>();
        var style = sample ? sample : owner.totalValueText;
        row.font = style.font;
        row.fontSharedMaterial = style.fontSharedMaterial;
        row.color = tint;
        row.alignment = TextAlignmentOptions.MidlineLeft;
        row.raycastTarget = false;
        row.enableWordWrapping = false;
        row.enableAutoSizing = true;
        row.overflowMode = TextOverflowModes.Ellipsis;
        return row;
    }

    void SetReveal(float width, float slide)
    {
        // Clip from the right; never squash the glyphs or move TOTAL itself.
        if (lastReveal.x == width && lastReveal.y == slide) return;
        lastReveal = new Vector2(width, slide);
        mask.padding = new Vector4(Width * (1 - width), 0, 0, 0);
        content.anchoredPosition = new Vector2(Width * (1 - slide), 0);
    }

    void LateUpdate()
    {
        if (!counterRoot || expires <= 0) return;
        float now = Time.unscaledTime;
        if (!owner || !owner.totalValueText || now >= expires) { HideCounters(); return; }
        var native = owner.scanInfoAnimator;
        bool visible = native && native.isActiveAndEnabled && native.GetBool(Display);
        if (visible && !belowTotal) Position(true);
        if (!opened)
        {
            if (!visible && now - started < Mathf.Min(.2f, seconds.Value * .25f)) return;
            opened = true;
            openedAt = now;
            if (driver && driver.isActiveAndEnabled) driver.SetBool(Display, true);
            if (!visible) return;
        }
        float age = now - openedAt;
        float left = expires - now;
        if (left < .2f)
        {
            float close = Mathf.SmoothStep(0, 1, left / .2f);
            SetReveal(close, close);
        }
        else if (age < .3f)
        {
            var bar = visible ? stockBar : driverBar;
            var number = visible ? owner.totalValueText.rectTransform : driverNumber;
            if (!visible && age < .035f) SetReveal(0, 0);
            else if (bar && number && bar.gameObject.activeSelf)
                SetReveal(Mathf.Clamp01(bar.sizeDelta.x / 168.6f), Mathf.Clamp01((89f - number.localPosition.x) / 90f));
            else if (!driver) SetReveal(Mathf.Clamp01(age / .2f), Mathf.Clamp01(age / .2f));
            else SetReveal(0, 0);
        }
        else SetReveal(1, 1);
        if (upper.shown == upper.target && lower.shown == lower.target) return;
        if (now < nextTick && left > .25f) return;
        nextTick = now + .03f;
        step += Math.Max(1, (int)(1500f * Time.unscaledDeltaTime));
        float progress = left <= .25f ? 1 : Mathf.Clamp01(age / .75f);
        upper.Draw(readout, step, progress);
        lower.Draw(lowerReadout, step, progress);
    }

    void HideCounters()
    {
        expires = 0;
        if (counterRoot) counterRoot.SetActive(false);
    }

    void ResetView()
    {
        driver = null;
        driverBar = driverNumber = stockBar = content = null;
        mask = null;
        panel = null;
        lowerReadout = null;
        if (counterRoot) Destroy(counterRoot);
        owner = null;
        counterRoot = null;
        readout = null;
        expires = 0;
    }

    void OnDestroy()
    {
        if (!installed) return;
        SceneManager.sceneLoaded -= Loaded;
        SceneManager.sceneUnloaded -= Unloaded;
        live = null;
        hooks.UnpatchSelf();
        ResetView();
        items.Clear();
    }
}
