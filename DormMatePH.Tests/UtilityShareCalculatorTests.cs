using DormMatePH.Models;
using DormMatePH.Services;

namespace DormMatePH.Tests;

public class UtilityShareCalculatorTests
{
    private static readonly DateTime BillingStart = new(2026, 1, 1);
    private static readonly DateTime BillingEnd = new(2026, 1, 10);

    [Test]
    public void CountDaysPresent_WithoutAbsences_ReturnsFullBillingPeriod()
    {
        var daysPresent = UtilityShareCalculator.CountDaysPresent(
            BillingStart,
            BillingEnd,
            Array.Empty<PresenceRecord>());

        Assert.That(daysPresent, Is.EqualTo(10));
    }

    [Test]
    public void CountDaysPresent_ClipsAbsenceToBillingPeriod()
    {
        var absence = new PresenceRecord
        {
            StartDate = new DateTime(2025, 12, 29),
            EndDate = new DateTime(2026, 1, 3)
        };

        var daysPresent = UtilityShareCalculator.CountDaysPresent(
            BillingStart,
            BillingEnd,
            new[] { absence });

        Assert.That(daysPresent, Is.EqualTo(7));
    }

    [Test]
    public void CountDaysPresent_OverlappingAbsencesDoNotDoubleCountDays()
    {
        var absences = new[]
        {
            new PresenceRecord
            {
                StartDate = new DateTime(2026, 1, 2),
                EndDate = new DateTime(2026, 1, 5)
            },
            new PresenceRecord
            {
                StartDate = new DateTime(2026, 1, 4),
                EndDate = new DateTime(2026, 1, 6)
            }
        };

        var daysPresent = UtilityShareCalculator.CountDaysPresent(
            BillingStart,
            BillingEnd,
            absences);

        Assert.That(daysPresent, Is.EqualTo(5));
    }

    [Test]
    public void CountDaysPresent_WhenAwayForWholePeriod_ReturnsZero()
    {
        var absence = new PresenceRecord
        {
            StartDate = BillingStart,
            EndDate = BillingEnd
        };

        var daysPresent = UtilityShareCalculator.CountDaysPresent(
            BillingStart,
            BillingEnd,
            new[] { absence });

        Assert.That(daysPresent, Is.Zero);
    }

    [Test]
    public void CalculateShares_AllocatesByPresentDaysAndSumsToBillAmount()
    {
        var shares = UtilityShareCalculator.CalculateShares(
            utilityBillId: 42,
            totalAmount: 100m,
            totalBillingDays: 10,
            members: new[]
            {
                (UserId: "member-a", DaysPresent: 10),
                (UserId: "member-b", DaysPresent: 5)
            });

        Assert.Multiple(() =>
        {
            Assert.That(shares.Select(share => share.ComputedShare),
                Is.EqualTo(new[] { 66.67m, 33.33m }));
            Assert.That(shares.Sum(share => share.ComputedShare),
                Is.EqualTo(100m));
            Assert.That(shares.Select(share => share.DaysPresent),
                Is.EqualTo(new[] { 10, 5 }));
        });
    }

    [Test]
    public void CalculateShares_UsesRemainderToPreserveTotalToTheCent()
    {
        var shares = UtilityShareCalculator.CalculateShares(
            utilityBillId: 7,
            totalAmount: 10m,
            totalBillingDays: 3,
            members: new[]
            {
                (UserId: "member-a", DaysPresent: 1),
                (UserId: "member-b", DaysPresent: 1),
                (UserId: "member-c", DaysPresent: 1)
            });

        Assert.That(shares.Select(share => share.ComputedShare),
            Is.EqualTo(new[] { 3.33m, 3.33m, 3.34m }));
        Assert.That(shares.Sum(share => share.ComputedShare),
            Is.EqualTo(10m));
    }

    [Test]
    public void CalculateShares_WhenNoMemberDaysExist_Throws()
    {
        Assert.That(
            () => UtilityShareCalculator.CalculateShares(
                1,
                10m,
                10,
                new[] { (UserId: "member-a", DaysPresent: 0) }),
            Throws.ArgumentException);
    }
}
