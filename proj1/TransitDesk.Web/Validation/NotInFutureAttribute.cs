using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace TransitDesk.Web.Validation;

public class NotInFutureAttribute : ValidationAttribute, IClientModelValidator
{
    public override bool IsValid(object? value)
    {
        return value is not DateTime dateTime || dateTime <= DateTime.Now;
    }

    public void AddValidation(ClientModelValidationContext context)
    {
        context.Attributes.TryAdd("data-val", "true");
        context.Attributes.TryAdd("data-val-notinfuture", FormatErrorMessage(context.ModelMetadata.GetDisplayName()));
    }
}