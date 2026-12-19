using DormMatePH.ViewModels;

namespace DormMatePH.Tests;

public class PresenceCalendarDayViewModelTests
{
    [Test]
    public void NoAwayMembers_IsNotAway()
    {
        var day = new PresenceCalendarDayViewModel();

        Assert.That(day.IsAway, Is.False);
    }

    [Test]
    public void AwayMemberAdded_IsAway()
    {
        var day = new PresenceCalendarDayViewModel();
        day.AwayMemberNames.Add("Alex");

        Assert.That(day.IsAway, Is.True);
    }

    [Test]
    public void LastAwayMemberRemoved_IsNotAway()
    {
        var day = new PresenceCalendarDayViewModel();
        day.AwayMemberNames.Add("Alex");
        day.AwayMemberNames.Clear();

        Assert.That(day.IsAway, Is.False);
    }
}
