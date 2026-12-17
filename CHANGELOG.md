# 1.0.4

- 在轨道、降落途中和落地后的飞船内扫描，均可查看库存，空船显示 $0。走出飞船即可查看星球剩余价值和件数，无需进入设施。
- 公司降落期间即可扫描配额进度和预计加班费。加载 UISellTracker 时由它显示公司信息。
- 绿色折线固定在原版 TOTAL 下方，从左向右展开。优化首次金额显示和长按扫描刷新，默认显示时间从 3 秒延长到 5 秒。
- 升级保留旧设置。若室外扫描无读数，请将 `RequireInsideFacility` 设为 `false`。

- Scan aboard for inventory from orbit through landing, including $0 on empty ships. Outside, scan for remaining scrap value and count without entering the facility.
- Check quota progress and estimated overtime during Company descent. UISellTracker takes over there when loaded.
- The display unfolds in place below TOTAL. Improved first-scan text and held-scan refreshes. New installs default to five seconds.
- Upgrades keep existing settings. Set `RequireInsideFacility = false` to scan outdoors.

# 1.0.3

- 加载 UISellTracker 时，公司场景只显示它的配额和加班费，避免两套读数重叠。未加载时继续显示完整双行。轨道和普通星球不受影响。
- At the Company, the scan readout now stays hidden when UISellTracker is loaded. Without it, both lines remain available. Orbit and moon scans are unchanged.

# 1.0.2

- 扫描时，绿色折线随原版 TOTAL 展开，金额逐步跳到本次结果。移除深色底板，双行读数避开物品栏。
- 公司收购率、已售金额和配额分两行显示，长数字会自动缩小字号。
- Green brackets open with TOTAL as values count up. The dark panel is gone, and the two lines sit clear of the inventory slots.
- At the Company, longer sales and quota figures scale down to fit.

# 1.0.1

- 精简安装包，源码和构建工具移至 GitHub。游戏功能和配置保持不变。
- Smaller install. Source and build tools are on GitHub. Gameplay and settings are unchanged.

# 1.0.0 · Planet Loot Scan

## 中文

- 使用原版扫描键，在 TOTAL 下方显示微倾的绿色面板。默认显示 3 秒，重新扫描即可刷新。
- 轨道上显示飞船库存。降落后分两行显示飞船库存和本轮船外废品的总价、件数。星球行不显示估算百分比。
- 飞船库存包含往日库存、巡航车货厢，并支持读取 HQoL 储藏总额。
- 公司大楼显示收购比例、已计入配额的销售额和配额目标。
- 支持英文、简体中文和繁體中文，可调整面板高度、字号上限和显示时长。

## English

- Use the normal scan button to show a tilted green panel below TOTAL for three seconds. Scan again to refresh it.
- In orbit, check ship inventory. After landing, a second row shows the value and count of scrap still outside this round. The moon row omits estimated percentages.
- Ship inventory includes previous days’ stock, Cruiser cargo and supported HQoL storage.
- At the Company, check the buying rate, credited sales and quota target.
- Choose English, Simplified Chinese or Traditional Chinese and adjust vertical position, maximum text size and display time.
