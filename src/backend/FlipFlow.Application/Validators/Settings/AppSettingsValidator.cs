using System.Globalization;
using FlipFlow.Application.Contracts.Settings;
using FluentValidation;

namespace FlipFlow.Application.Validators.Settings;

public sealed class AppSettingsValidator : AbstractValidator<AppSettingsDto>
{
    public AppSettingsValidator()
    {
        RuleFor(x => x.LmStudioBaseUrl)
            .NotNull().MaximumLength(2048)
            .Must(BeHttpBaseUrl).WithMessage("Enter an HTTP or HTTPS base URL without credentials, a query, or a fragment.");
        RuleFor(x => x.LmStudioModel).NotNull().MaximumLength(200);
        RuleFor(x => x.LmStudioTimeoutSeconds).GreaterThan(0);
        RuleFor(x => x.LmStudioMaxImages).GreaterThan(0);
        RuleFor(x => x.DefaultPickupNote).NotNull().MaximumLength(500);
        RuleFor(x => x.Currency).NotEmpty().Matches("^[A-Za-z]{3}$").WithMessage("Enter a three-letter currency code.");
        RuleFor(x => x.Locale).NotEmpty().MaximumLength(100)
            .Must(BeCultureName).WithMessage("Enter a locale such as en-US.");
        RuleFor(x => x.PhotoRetentionMode).IsInEnum();
        RuleFor(x => x.PhotoRetentionDays).GreaterThan(0);
    }

    private static bool BeHttpBaseUrl(string? value) =>
        string.IsNullOrWhiteSpace(value) ||
        (Uri.TryCreate(value.Trim(), UriKind.Absolute, out var uri) &&
         uri.Scheme is "http" or "https" &&
         uri.UserInfo.Length == 0 && uri.Query.Length == 0 && uri.Fragment.Length == 0);

    private static bool BeCultureName(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        try
        {
            return CultureInfo.GetCultureInfo(value.Trim()).Name.Length > 0;
        }
        catch (CultureNotFoundException)
        {
            return false;
        }
    }
}
