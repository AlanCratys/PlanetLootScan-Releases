using System;
using AlanTeam.PlanetLootScan;

if (Ledger.DisplayAmount(0, 20, .1f) != 0 || Ledger.DisplayAmount(9, 20, .1f) != 9 ||
    Ledger.DisplayAmount(71, 25, .1f) != 25 || Ledger.DisplayAmount(5000, 25, .5f) != 2500 ||
    Ledger.DisplayAmount(long.MaxValue, 200, 1f) != long.MaxValue) throw new Exception("scan animation totals");

for (int mask = 0; mask < 32; mask++)
{
    var row = new Ledger();
    row.Include((mask & 1) != 0, (mask & 2) != 0, (mask & 4) != 0, (mask & 8) != 0, (mask & 16) != 0, 75);
    bool counts = mask == 3;
    if (row.Count != (counts ? 1 : 0) || row.Value != (counts ? 75 : 0)) throw new Exception("filter " + mask);
}
for (int g = 0; g < 16; g++)
{
    bool landed = (g & 1) != 0;
    bool inShip = (g & 2) != 0;
    bool inside = (g & 4) != 0;
    bool reqInside = (g & 8) != 0;
    bool expected = landed && !inShip && (!reqInside || inside);
    if (Ledger.CanScan(landed, inShip, inside, reqInside) != expected)
        throw new Exception("scan gate " + g);
}
var aggregate = new Ledger();
aggregate.Include(true, true, false, false, false, int.MaxValue);
aggregate.Include(true, true, false, false, false, 5);
aggregate.Include(true, true, false, false, false, 0);
if (aggregate.Count != 3 || aggregate.Value != 2147483652L) throw new Exception("total");
var sample = new Ledger();
sample.Include(true, true, false, false, false, 300);
sample.Include(true, true, true, true, false, 100);
sample.Include(true, true, true, true, true, 500);
if (sample.Format(true, true) != "飞船 $600\n星球 $300 (1)" || sample.Format(false, false) != "Planet $300 (1)") throw new Exception("split");
if (sample.Format(false, true) != "Ship $600\nPlanet $300 (1)") throw new Exception("stacked HUD");
if (new Ledger().Format(false, true) != "Ship $0\nPlanet $0 (0)") throw new Exception("empty");
sample.Include(true, true, false, false, false, 200, true);
sample.Include(true, true, true, true, true, 30, true);
sample.AddStorage(40);
if (sample.ShipTotal != 870 || sample.Format(true, true, false, true) != "飛船 $870\n星球 $300 (1)" || sample.Count != 1 ||
    sample.Format(true, true, true, true) != "飛船 $870") throw new Exception("cruiser and storage");
var full = new Ledger();
full.Include(true, true, false, true, false, 50);
if (full.Format(false, true) != "Ship $50\nPlanet $0 (0)") throw new Exception("full");
if (full.Format(true, true, true) != "飞船 $50" ||
    full.Format(true, true) != "飞船 $50\n星球 $0 (0)" ||
    full.Format(true, true, true) != "飞船 $50") throw new Exception("Chinese ship scan across landing");
Console.WriteLine("PASS all 32 inclusion combinations, 16 scan gates, zero value and 64-bit totals");

if (new Ledger().FormatCompany(false, false, 30, 130, 30) != "Ship $0  Rate 30%\nSold $30 / Quota $130") throw new Exception("company");
if (sample.FormatCompany(true, false, 180, 130, 100) != "飞船 $870  收购 100%\n已售 $180 / 配额 $130") throw new Exception("quota exceeded");
if (!Ledger.AtCompany(true, true, false) || !Ledger.AtCompany(false, false, true) ||
    Ledger.AtCompany(false, true, true) || Ledger.AtCompany(false, false, false))
    throw new Exception("company scene, descent, orbit and moon");
if (Ledger.FormatBonus(true, false, 1608, 238, 0) != "加班费 $259" ||
    Ledger.FormatBonus(true, true, 129, 130, 3) != "加班費 $0" ||
    Ledger.FormatBonus(false, false, 130, 130, 3) != "Overtime $30" ||
    Ledger.FormatBonus(false, false, 139, 130, 1) != "Overtime $1")
    throw new Exception("company overtime");
Console.WriteLine("PASS company entry, quota and overtime");
bool active = false;
int scans = 0;
foreach (float timer in new[] { 0f, -1f, .3f, .29f, .1f, 0f, -.8f, -1.1f, .3f, .2f })
    if (Ledger.StartedPulse(ref active, timer)) scans++;
if (scans != 2) throw new Exception("held scan pulse count");
var moon = new Ledger();
moon.Include(true, true, false, false, false, 78);
moon.Include(true, true, false, false, false, 54);
moon.Include(true, true, true, true, true, 120);
for (int flags = 0; flags < 8; flags++)
{
    bool aboard = Ledger.ShipOnly((flags & 1) != 0, (flags & 2) != 0, (flags & 4) != 0);
    string expected = flags == 2 ? "星球 $132 (2)" : "飞船 $120";
    if (moon.Format(true, false, aboard) != expected) throw new Exception("location " + flags);
}
if (new Ledger().Format(true, false, Ledger.ShipOnly(true, false, false)) != "飞船 $0")
    throw new Exception("empty orbit");
Console.WriteLine("PASS scan pulses, empty orbit, descent, landed ship and outdoors");
foreach (float native in new[] { 0f, .5f, 1f, 2f })
{
    float width = 0;
    for (int frame = 0; frame <= 30; frame++)
    {
        float next = Ledger.RevealWidth(frame / 100f, frame == 12 ? 0 : native, width);
        if (next < width || next > 1 || (frame == 0 && next != 0)) throw new Exception("reveal drift");
        width = next;
    }
    if (width < .999f) throw new Exception("reveal incomplete");
}
Console.WriteLine("PASS anchored reveal with missing, late and already visible TOTAL");
