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

[BepInPlugin(Id, "Planet Loot Scan", "1.0.1")]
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
        panel.sizeDelta = new Vector2(192f, twoRows ? 42f : 23f);
        panel.localPosition = hud.totalValueText.transform.parent.localPosition
            + new Vector3(-58f, -36f + offsetY.Value, 0f);
        SetRow(readout, twoRows ? text.Substring(0, split) : text);
        lowerReadout.gameObject.SetActive(twoRows);
        if (twoRows) SetRow(lowerReadout, text.Substring(split + 1));

        if (!counterRoot.activeSelf)
            counterRoot.SetActive(true);
        expires = Time.unscaledTime + seconds.Value;
    }

    void SetRow(TextMeshProUGUI row, string value)
    {
        row.fontSizeMax = Mathf.Clamp(size.Value, 10f, 28f);
        row.fontSizeMin = 9f;
        int space = value.IndexOf(' ');
        row.text = space < 0 ? value : $"<color=#61FFAD>{value.Substring(0, space)}</color>{value.Substring(space)}";
    }

    void CreatePanel(HUDManager hud)
    {
        ResetView();
        owner = hud;
        // Keep inventory visible even when vanilla hides TOTAL.
        var stock = hud.totalValueText.transform.parent;
        counterRoot = new GameObject("PlanetLootCounter", typeof(RectTransform), typeof(Image));
        counterRoot.SetActive(false);
        panel = (RectTransform)counterRoot.transform;
        panel.SetParent(stock.parent, false);
        panel.pivot = Vector2.up;
        // Match the downward slope of TOTAL while keeping the top-left clearance fixed.
        panel.localRotation = Quaternion.Euler(0f, 0f, -2.5f);
        var background = counterRoot.GetComponent<Image>();
        background.color = new Color32(4, 24, 14, 207);
        background.raycastTarget = false;
        var accent = new GameObject("Accent", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        accent.rectTransform.SetParent(panel, false);
        accent.rectTransform.anchorMin = Vector2.zero;
        accent.rectTransform.anchorMax = Vector2.up;
        accent.rectTransform.pivot = Vector2.zero;
        accent.rectTransform.sizeDelta = new Vector2(2f, 0);
        accent.rectTransform.anchoredPosition = Vector2.zero;
        accent.color = new Color32(97, 255, 173, 255);
        accent.raycastTarget = false;
        readout = CreateRow("Inventory", 2f);
        lowerReadout = CreateRow("Details", 21f);
    }

    TextMeshProUGUI CreateRow(string name, float top)
    {
        var row = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
        var rect = row.rectTransform;
        rect.SetParent(panel, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.up;
        rect.anchoredPosition = new Vector2(7f, -top);
        rect.sizeDelta = new Vector2(180f, 19f);
        row.font = owner.totalValueText.font;
        row.fontSharedMaterial = owner.totalValueText.fontSharedMaterial;
        row.color = new Color32(200, 255, 177, 255);
        row.alignment = TextAlignmentOptions.MidlineLeft;
        row.raycastTarget = false;
        row.enableWordWrapping = false;
        row.enableAutoSizing = true;
        row.overflowMode = TextOverflowModes.Ellipsis;
        return row;
    }

    void Update()
    {
        if (counterRoot && expires > 0 && Time.unscaledTime >= expires)
        {
            HideCounters();
        }
    }

    void HideCounters()
    {
        expires = 0;
        if (counterRoot) counterRoot.SetActive(false);
    }

    void ResetView()
    {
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
