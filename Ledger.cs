// SPDX-License-Identifier: GPL-3.0-only
namespace AlanTeam.PlanetLootScan;

internal struct Ledger
{
    public int Count { get; private set; }
    public long Value { get; private set; }

    public long ShipTotal { get; private set; }

    // The normal scan cadence should never prevent large inventories reaching their exact total.
    internal static long DisplayAmount(long target, long step, float progress)
    {
        if (progress >= 1 || target <= step) return target;
        return System.Math.Max(step, (long)(target * (double)progress));
    }

    public string Format(bool chinese, bool details, bool shipOnly = false, bool traditional = false)
    {
        string outside = chinese ? "星球" : "Planet";
        string inside = chinese ? (traditional ? "飛船" : "飞船") : "Ship";
        if (shipOnly) return $"{inside} ${ShipTotal}";
        string label = $"{outside} ${Value} ({Count})";
        if (!details) return label;
        return $"{inside} ${ShipTotal}\n{label}";
    }

    public string FormatCompany(bool chinese, bool traditional, int sold, int quota, int rate)
    {
        string ship = Format(chinese, true, true, traditional);
        string buying = chinese ? (traditional ? "收購" : "收购") : "Rate";
        string sales = chinese ? "已售" : "Sold";
        string goal = chinese ? (traditional ? "配額" : "配额") : "Quota";
        return $"{ship}  {buying} {rate}%\n{sales} ${sold} / {goal} ${quota}";
    }

    public void AddStorage(int value)
    {
        if (value > 0) ShipTotal += value;
    }

    public static bool CanScan(bool shipLanded, bool inShipPhase, bool insideFacility, bool requireInside)
    {
        if (!shipLanded || inShipPhase) return false;
        if (requireInside && !insideFacility) return false;
        return true;
    }

    public void Include(bool active, bool scrap, bool stored, bool elevator, bool previousDay, int value, bool cruiser = false)
    {
        if (!active || !scrap || value < 0) return;
        if (stored || elevator || cruiser)
        {
            ShipTotal += value;
            return;
        }
        if (previousDay) return;
        Count++;
        Value += value;
    }
}
