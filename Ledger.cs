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

    // Keep the opening monotonic if TOTAL appears late or its animation has already finished.
    internal static float RevealWidth(float age, float nativeWidth, float previous)
    {
        float earliest = System.Math.Min(1f, age / .2f);
        float fallback = System.Math.Max(0f, (age - .1f) / .2f);
        return System.Math.Max(previous, System.Math.Min(earliest, System.Math.Max(fallback, nativeWidth)));
    }

    internal static bool StartedPulse(ref bool active, float timer)
    {
        bool wasActive = active;
        active = timer > 0;
        return active && !wasActive;
    }

    internal static bool ShipOnly(bool orbit, bool landed, bool onShip) =>
        orbit || !landed || onShip;

    internal static bool AtCompany(bool loaded, bool orbit, bool destination) =>
        loaded || (!orbit && destination);

    internal static string FormatBonus(bool chinese, bool traditional, int sold, int quota, int days)
    {
        // V81 settles after departure advances one day. Truncate the surplus before adding days.
        long amount = sold < quota ? 0 : System.Math.Max(0L, ((long)sold - quota) / 5 + 15L * (days - 1L));
        string label = chinese ? (traditional ? "加班費" : "加班费") : "Overtime";
        return $"{label} ${amount}";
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
