# Planet Loot Scan · 飞船与星球回收物扫描

**还剩几件没搬？** 在飞船内扫描查看库存，走出飞船后扫描查看星球剩余价值和件数。绿色折线在原版 TOTAL 下方原地展开。金额会逐步跳到本次扫描结果，默认显示 5 秒，再扫一次即可刷新。

**How much scrap is still outside?** Scan aboard for inventory or outside the ship for remaining value and count. Green brackets unfold in place below TOTAL. Scan again to refresh the five-second display.

| 扫描位置 / Location | 显示示例 / Example |
| --- | --- |
| 轨道、降落途中或船内 / Orbit, descent or aboard | 飞船 $120 |
| 船外地表或设施内 / Outdoors or inside the facility | 星球 $463 (11) |
| 公司 / Company | 飞船 $120　收购 30%<br>已售 $30 / 配额 $130<br>加班费 $0 |

**UISellTracker 兼容**　加载 UISellTracker 时，公司场景完全隐藏本模组的读数。未加载时，进入公司降落流程即可扫描查看飞船库存与收购比例、已售与配额、预计加班费。普通星球不受影响。

With UISellTracker loaded, Planet Loot Scan hides its entire readout at the Company. Without it, scan during descent to see ship value, buying rate, sales, quota and estimated overtime.

## 怎么读扫描结果？ / Reading the scan

- **星球**　示例中的 `$463 (11)` 表示本轮还有 11 件废品在船外，总值 463。队友手里尚未带回的也算。统计以扫描时已同步到本机的物品为准。
- **飞船**　包括船舱、电梯、巡航车货厢和往日库存。支持读取 HQoL 储藏总额。巡航车驶离飞船时仍计入，起飞前记得确认车辆已吸附。原版 TOTAL 只合计这次扫到的物品，所以两个数字可能不同。
- **公司**　收购比例决定实际计入配额的金额。按 30% 卖出标价 100 的废品，已售金额增加 30。卖完再扫一次即可查看进度。达标后按超额的五分之一取整，加上离开公司后剩余天数乘以 15，最低为 0。

**Planet** shows the value and count of this round’s scrap still outside, including items carried by teammates. In the example, 11 items worth 463 remain. The scan uses items synced to your client.

**Ship** includes earlier days’ stock, the elevator, Cruiser cargo and supported HQoL storage. Cruiser cargo counts even while detached. Vanilla TOTAL covers only items caught by the scan.

**Company** shows the buying rate, sales credited toward the quota and the quota target. At 30%, selling an item valued at 100 adds 30 to sales. Scan again after selling. Estimated overtime uses the vanilla settlement formula after advancing one day and stays at zero until the quota is met.

## 安装 / Installation

Install BepInExPack and Planet Loot Scan. Disable **ShowLootOnPlanet**, **ShowLootOnPlanetFix** and **ShipLootCruiser**. If ShowLootOnPlanet is present, this plugin stays idle to avoid a duplicate counter. The host and other players do not need it.

仅需客户端安装，房主和队友无需安装。请停用上面列出的同类模组，避免重复显示。手动安装时把 BepInEx 目录合并到配置档。首次运行后，退出游戏并编辑 BepInEx/config/ALAN_TEAM.PlanetLootScan.cfg。

**从旧版升级**　已有配置会保留。要使用新版默认行为，请设置 `ShipScan = true`、`RequireInsideFacility = false`、`ShowRecovery = false` 和 `Seconds = 5`。

**Upgrading** keeps your existing settings. Use the four values above to enable outdoor scans, separate ship and moon totals, and a five-second display.

| Setting | Default | 用途 |
| --- | --- | --- |
| Seconds | 5 | 提示显示秒数 |
| OffsetY | 0 | 默认在原版 TOTAL 下方，正值上移、负值下移 |
| TextFontSize | 20 | 自动缩放的字号上限 |
| ShowRecovery | false | 普通星球上分两行显示库存、船外价值与件数，关闭只看船外 |
| ShipScan | true | 允许在船内、轨道和公司扫描。开局、降落途中及落地后船内均显示库存，空船显示 $0 |
| RequireInsideFacility | false | 船外扫描限设施内，关闭后可在地表扫描 |
| ShowEmpty | false | 普通星球落地后没有回收物时显示零 |
| Language | Auto | 安装 LethalChinese 时默认中文，也可选择 English、简体中文或繁體中文 |

## 验证范围 / Test coverage

1.0.4 已通过离线逻辑测试。尚未完成多人联机和所有扫描模组组合的实机验证。

Offline checks passed for 1.0.4. Multiplayer and scan mod combinations have not been fully tested in game.

## Performance and source

Items are tracked by lifecycle events. An unsorted inventory check runs on the first accepted scan after a scene change and at most once every 30 seconds otherwise. Ordinary scans reuse the tracked set and cached HUD labels. A timer check detects actual scan pulses, including held scans from GoodItemScan. No per-frame item searches or extra network messages. Orbit scans show even an empty ship. Once landed, step outside the ship to scan the moon.

## 灵感来源与致谢 / Inspiration & Credits

感谢 funfoxrr 的 ShowLootOnPlanet 提供扫描统计的灵感。感谢 HQHQTeam 的 [ShipLootCruiser](https://thunderstore.io/c/lethal-company/p/HQHQTeam/ShipLootCruiser/) 提供巡航车及 HQoL 库存合计的功能参考。

独立实现，采用 GPL-3.0-only。

AI 辅助开发声明 / AI disclosure — ALAN_TEAM 使用 AI 辅助编写代码、文档和离线测试。

[完整对应源码与构建说明 · Corresponding source and build files · v1.0.4](https://github.com/AlanCratys/PlanetLootScan-Releases/tree/v1.0.4)
