using System.ComponentModel.DataAnnotations;
using DormMatePH.ViewModels;

namespace DormMatePH.Tests;

public class UtilityBillViewModelTests
{
    [Test]
    public void ValidBillDetails_PassValidation()
    {
        var model = new UtilityBillViewModel
        {
            UtilityType = "Electricity",
            TotalAmount = 125.50m,
            BillingStartDate = new DateTime(2026, 1, 1),
            BillingEndDate = new DateTime(2026, 1, 31)
        };

        var results = Validate(model);

        Assert.That(results, Is.Empty);
    }

    [Test]
    public void MinimumPositiveAmount_PassesValidation()
    {
        var model = CreateValidModel();
        model.TotalAmount = 0.01m;

        var results = Validate(model);

        Assert.That(results, Is.Empty);
    }

    [TestCase(0)]
    [TestCase(-0.01)]
    public void NonPositiveAmount_FailsValidation(decimal amount)
    {
        var model = CreateValidModel();
        model.TotalAmount = amount;

        var results = Validate(model);

        Assert.That(results, Has.Some.Property(nameof(ValidationResult.MemberNames))
            .Contains(nameof(UtilityBillViewModel.TotalAmount)));
    }

    [Test]
    public void AmountAboveMaximum_FailsValidation()
    {
        var model = CreateValidModel();
        model.TotalAmount = decimal.MaxValue;

        var results = Validate(model);

        Assert.That(results, Has.Some.Property(nameof(ValidationResult.MemberNames))
            .Contains(nameof(UtilityBillViewModel.TotalAmount)));
    }

    [Test]
    public void MissingUtilityType_FailsValidation()
    {
        var model = CreateValidModel();
        model.UtilityType = string.Empty;

        var results = Validate(model);

        Assert.That(results, Has.Some.Property(nameof(ValidationResult.MemberNames))
            .Contains(nameof(UtilityBillViewModel.UtilityType)));
    }

    private static UtilityBillViewModel CreateValidModel()
    {
        return new UtilityBillViewModel
        {
            UtilityType = "Water",
            TotalAmount = 80m,
            BillingStartDate = new DateTime(2026, 1, 1),
            BillingEndDate = new DateTime(2026, 1, 31)
        };
    }

    private static List<ValidationResult> Validate(object model)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(
            model,
            new ValidationContext(model),
            results,
            validateAllProperties: true);

        return results;
    }
}
