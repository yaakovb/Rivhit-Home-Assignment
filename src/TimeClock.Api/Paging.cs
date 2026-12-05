using TimeClock.Application.Shifts;

namespace TimeClock.Api;

/// <summary>The paging parameters' rules (D-053), shared by every paged endpoint.</summary>
public static class Paging
{
    public const int DefaultPageSize = 50;

    /// <summary>A <c>400</c> validation problem, or null when both are in range.</summary>
    public static IResult? Validate(int page, int pageSize)
    {
        var errors = new Dictionary<string, string[]>();
        if (page is < 1 or > ClockService.MaxPage)
        {
            errors["page"] = [$"page must be between 1 and {ClockService.MaxPage}."];
        }

        if (pageSize is < 1 or > ClockService.MaxPageSize)
        {
            errors["pageSize"] = [$"pageSize must be between 1 and {ClockService.MaxPageSize}."];
        }

        return errors.Count > 0 ? Results.ValidationProblem(errors) : null;
    }
}
