using System.ComponentModel.DataAnnotations;
using FluentAssertions;
using TransitDesk.Web.ViewModels;
namespace TransitDesk.Tests;

public class IncidentValidationTests
{
    [Fact]
    public void Validate_CorrectReport_HasNoErrors()
    {
        var results = Validate(CreateValidReport());

        results.Should().BeEmpty();
    }

    [Theory]
    [InlineData("30")]
    [InlineData("123")]
    [InlineData("N1")]
    public void Validate_CorrectLineNumber_HasNoErrors(string lineNumber)
    {
        var report = CreateValidReport();
        report.LineNumber = lineNumber;
        
        Validate(report).Should().BeEmpty();
    }
    
    [Theory]
    [InlineData("")]
    [InlineData("12345")]
    [InlineData("N-1")]
    [InlineData("1 2")]
    public void Validate_InvalidLineNumber_HasErrors(string lineNumber)
    {
        var report = CreateValidReport();
        report.LineNumber = lineNumber;
        
        Validate(report).Should().ContainSingle(result => result.MemberNames.Contains(nameof(IncidentReportViewModel.LineNumber)));
    }

    [Fact]
    public void Validate_DescriptionShorterThanXCharacters_ReportsDescriptionError()
    {
        var report = CreateValidReport();
        report.Description = "Jakas kolizja";
        
        Validate(report).Should().ContainSingle(result => result.MemberNames.Contains(nameof(IncidentReportViewModel.Description)));
    }

    [Fact]
    public void Validate_OccuredAtInFuture_ReportsOccuredAtError()
    {
        var report = CreateValidReport();
        report.OccurredAt = DateTime.Now.AddDays(1);
        
        Validate(report).Should().ContainSingle(result => result.MemberNames.Contains(nameof(IncidentReportViewModel.OccurredAt)));
    }

    private static IncidentReportViewModel CreateValidReport()
    {
        return new IncidentReportViewModel
        {
            LineNumber = "N1",
            VehicleSideNumber = 1001,
            Description = "Kolizja z samochodem osobowym na skrzyżowaniu.",
            OccurredAt = DateTime.Now.AddHours(-1)
        };
    }

    private static List<ValidationResult> Validate(IncidentReportViewModel model)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(model, new ValidationContext(model), results, true);
        return results;
    }
}