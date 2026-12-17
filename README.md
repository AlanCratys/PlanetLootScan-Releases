# Planet Loot Scan · 飞船与星球回收物扫描

**还剩几件没搬？** 在飞船或设施里按扫描键，原版 TOTAL 下方会展开绿色折线读数。上行显示船内总值，下行显示船外余额和件数。金额会逐步跳到本次扫描结果，默认显示 3 秒，再扫一次即可刷新。

**How much scrap is still outside?** Scan from the ship or inside the facility. Green brackets unfold below TOTAL as the values count up. The first line shows your inventory and the second shows the value and count still outside. Scan again to refresh the three-second display.

| 场景 / Location | 上行 / Top | 下行 / Bottom |
| --- | --- | --- |
| 轨道 / Orbit | 飞船 $120 | — |
| 星球 / Moon | 飞船 $120 | 星球 $463 (11) |
| 公司 / Company | 飞船 $120　收购 30% | 已售 $30 / 配额 $130 |

**UISellTracker 兼容**　加载 UISellTracker 时，公司场景完全隐藏本模组的读数。未加载时显示完整双行。轨道和普通星球不受影响。

With UISellTracker loaded, Planet Loot Scan hides its entire readout at the Company. Without it, both lines appear as usual. Orbit and moon scans are unchanged.

## 怎么读扫描结果？ / Reading the scan

- **星球**　示例中的 `$463 (11)` 表示本轮还有 11 件废品在船外，总值 463。队友手里尚未带回的也算。统计以扫描时已同步到本机的物品为准。
- **飞船**　包括船舱、电梯、巡航车货厢和往日库存。支持读取 HQoL 储藏总额。巡航车驶离飞船时仍计入，起飞前记得确认车辆已吸附。原版 TOTAL 只合计这次扫到的物品，所以两个数字可能不同。
- **公司**　收购比例决定实际计入配额的金额。按 30% 卖出标价 100 的废品，已售金额增加 30。卖完再扫一次即可查看进度。

**Planet** shows the value and count of this round’s scrap still outside, including items carried by teammates. In the example, 11 items worth 463 remain. The scan uses items synced to your client.

**Ship** includes earlier days’ stock, the elevator, Cruiser cargo and supported HQoL storage. Cruiser cargo counts even while detached. Vanilla TOTAL covers only items caught by the scan.

**Company** shows the buying rate, sales credited toward the quota and the quota target. At 30%, selling an item valued at 100 adds 30 to sales. Scan again after selling.

## 安装 / Installation

Install BepInExPack and Planet Loot Scan. Disable **ShowLootOnPlanet**, **ShowLootOnPlanetFix** and **ShipLootCruiser**. If ShowLootOnPlanet is present, this plugin stays idle to avoid a duplicate counter. The host and other players do not need it.

仅需客户端安装，房主和队友无需安装。请停用上面列出的同类模组，避免重复显示。手动安装时把 BepInEx 目录合并到配置档。首次运行后，退出游戏并编辑 BepInEx/config/ALAN_TEAM.PlanetLootScan.cfg。

| Setting | Default | 用途 |
| --- | --- | --- |
| Seconds | 3 | 提示显示秒数 |
| OffsetY | 0 | 默认在原版 TOTAL 下方，正值上移、负值下移 |
| TextFontSize | 20 | 自动缩放的字号上限 |
| ShowRecovery | true | 普通星球上分两行显示库存、船外价值与件数，关闭只看船外 |
| ShipScan | true | 允许在船内、轨道和公司扫描。轨道只显示飞船总价，公司空船也可查看配额 |
| RequireInsideFacility | true | 船外扫描限设施内，关闭后可在地表扫描 |
| ShowEmpty | false | 没有回收物时显示零 |
| Language | Auto | 安装 LethalChinese 时默认中文，也可选择 English、简体中文或繁體中文 |

## Performance and source

Items are tracked by lifecycle events. An unsorted inventory check runs on the first accepted scan after a scene change and at most once every 30 seconds otherwise. Ordinary scans reuse the tracked set and two stacked HUD labels. No background scan loop or extra network messages.

## 灵感来源与致谢 / Inspiration & Credits

感谢 funfoxrr 的 ShowLootOnPlanet 提供扫描统计的灵感。感谢 HQHQTeam 的 [ShipLootCruiser](https://thunderstore.io/c/lethal-company/p/HQHQTeam/ShipLootCruiser/) 提供巡航车及 HQoL 库存合计的功能参考。

独立实现，采用 GPL-3.0-only。

AI 辅助开发声明 / AI disclosure — ALAN_TEAM 使用 AI 辅助编写代码、文档和离线测试。

[完整对应源码与构建说明 · Corresponding source and build files · v1.0.3](https://github.com/AlanCratys/PlanetLootScan-Releases/tree/v1.0.3)
