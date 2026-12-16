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
Console.WriteLine("PASS all 32 inclusion combinations, 16 scan gates, zero value and 64-bit totals");

if (new Ledger().FormatCompany(false, false, 30, 130, 30) != "Ship $0  Rate 30%\nSold $30 / Quota $130") throw new Exception("company");
if (sample.FormatCompany(true, false, 180, 130, 100) != "飞船 $870  收购 100%\n已售 $180 / 配额 $130") throw new Exception("quota exceeded");
