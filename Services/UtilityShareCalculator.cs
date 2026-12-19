using DormMatePH.Models;

namespace DormMatePH.Services;

public static class UtilityShareCalculator
{
    public static int CountDaysPresent(
        DateTime billingStart,
        DateTime billingEnd,
        IEnumerable<PresenceRecord> absences)
    {
        var start = billingStart.Date;
        var end = billingEnd.Date;

        if (end < start)
        {
            throw new ArgumentException(
                "The billing end date must be on or after the start date.",
                nameof(billingEnd));
        }

        var intervals = absences
            .Select(absence => (
                Start: absence.StartDate.Date < start
                    ? start
                    : absence.StartDate.Date,
                End: absence.EndDate.Date > end
                    ? end
                    : absence.EndDate.Date))
            .Where(interval => interval.End >= interval.Start)
            .OrderBy(interval => interval.Start)
            .ToList();

        int daysAbsent = 0;
        DateTime? currentStart = null;
        DateTime currentEnd = default;

        foreach (var interval in intervals)
        {
            if (currentStart == null)
            {
                currentStart = interval.Start;
                currentEnd = interval.End;
                continue;
            }

            if (interval.Start <= currentEnd.AddDays(1))
            {
                if (interval.End > currentEnd)
                {
                    currentEnd = interval.End;
                }

                continue;
            }

            daysAbsent += (currentEnd - currentStart.Value).Days + 1;
            currentStart = interval.Start;
            currentEnd = interval.End;
        }

        if (currentStart != null)
        {
            daysAbsent += (currentEnd - currentStart.Value).Days + 1;
        }

        int billingDays = (end - start).Days + 1;
        return Math.Max(0, billingDays - daysAbsent);
    }

    public static List<UtilitySplit> CalculateShares(
        int utilityBillId,
        decimal totalAmount,
        int totalBillingDays,
        IReadOnlyList<(string UserId, int DaysPresent)> members)
    {
        if (totalBillingDays <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(totalBillingDays),
                "The billing period must contain at least one day.");
        }

        if (members.Any(member => member.DaysPresent < 0))
        {
            throw new ArgumentOutOfRangeException(
                nameof(members),
                "Days present cannot be negative.");
        }

        int totalHousemateDays = members.Sum(member => member.DaysPresent);

        if (totalHousemateDays <= 0)
        {
            throw new ArgumentException(
                "At least one household member must have days present.",
                nameof(members));
        }

        var shares = new List<UtilitySplit>(members.Count);
        decimal remainingAmount = totalAmount;

        for (int i = 0; i < members.Count; i++)
        {
            var member = members[i];
            decimal share;

            if (i == members.Count - 1)
            {
                share = remainingAmount;
            }
            else
            {
                share = Math.Round(
                    totalAmount * member.DaysPresent / totalHousemateDays,
                    2,
                    MidpointRounding.AwayFromZero);

                remainingAmount -= share;
            }

            shares.Add(new UtilitySplit
            {
                UtilityBillId = utilityBillId,
                UserId = member.UserId,
                DaysPresent = member.DaysPresent,
                TotalBillingDays = totalBillingDays,
                ComputedShare = share,
                IsPaid = false,
                PaidAt = null
            });
        }

        return shares;
    }
}
