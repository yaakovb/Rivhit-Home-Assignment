using TimeClock.Domain;
using System.Net;
using TimeClock.Application.Time;
using TimeClock.Infrastructure.Time;

namespace TimeClock.UnitTests.Time;

[Trait("Category", "TimeSourceFailure")]
public sealed class TimeNowClientTests
{
    private static readonly TimeZoneInfo Zurich = TimeZones.FindIana("Europe/Zurich");

    private static Task<TimeReading> Ask(StubHttpHandler handler) =>
        new TimeNowClient(handler.CreateClient()).GetCurrentTimeAsync(Zurich, TestContext.Current.CancellationToken);

    [Fact]
    public async Task A_real_answer_gives_the_UTC_instant_and_names_the_provider()
    {
        var reading = await Ask(StubHttpHandler.Json(TimeNowAnswers.Zurich));

        reading.UtcInstant.ShouldBe(TimeNowAnswers.ZurichUtc);
        reading.UtcInstant.Kind.ShouldBe(DateTimeKind.Utc);
        reading.Provider.ShouldBe("time.now");
    }

    [Fact]
    public async Task The_raw_answer_is_kept_without_the_callers_IP()
    {
        var reading = await Ask(StubHttpHandler.Json(TimeNowAnswers.Zurich));

        reading.RawAnswer.ShouldContain("\"timezone\":\"Europe/Zurich\"");
        reading.RawAnswer.ShouldNotContain("client_ip");
        reading.RawAnswer.ShouldNotContain("203.0.113.7");
    }

    [Fact]
    public async Task It_asks_for_the_company_zone_and_bypasses_caches()
    {
        var handler = StubHttpHandler.Json(TimeNowAnswers.Zurich);

        await Ask(handler);

        var request = handler.Requests.ShouldHaveSingleItem();
        request.RequestUri!.ToString().ShouldBe("https://time.now/developer/api/timezone/Europe/Zurich");
        request.Headers.CacheControl!.NoCache.ShouldBeTrue();
    }

    [Fact]
    public async Task An_answer_for_another_zone_is_rejected()
    {
        var answer = TimeNowAnswers.For("Europe/Berlin", "2026-12-03T22:14:22+01:00", "2026-12-03T21:14:22Z");

        await Should.ThrowAsync<TimeProviderAnswerException>(() => Ask(StubHttpHandler.Json(answer)));
    }

    [Fact]
    public async Task A_local_time_without_an_offset_is_rejected()
    {
        var answer = TimeNowAnswers.For("Europe/Zurich", "2026-12-03T22:14:22.398014", "2026-12-03T21:14:22.398014Z");

        await Should.ThrowAsync<TimeProviderAnswerException>(() => Ask(StubHttpHandler.Json(answer)));
    }

    [Fact]
    public async Task An_offset_the_zone_rules_dont_allow_is_rejected()
    {
        // +02:00 is summer time; Zurich is on +01:00 in December.
        var answer = TimeNowAnswers.For("Europe/Zurich", "2026-12-03T23:14:22+02:00", "2026-12-03T21:14:22Z");

        await Should.ThrowAsync<TimeProviderAnswerException>(() => Ask(StubHttpHandler.Json(answer)));
    }

    [Fact]
    public async Task A_stated_UTC_time_that_disagrees_is_rejected()
    {
        var answer = TimeNowAnswers.For("Europe/Zurich", "2026-12-03T22:14:22+01:00", "2026-12-03T21:15:22Z");

        await Should.ThrowAsync<TimeProviderAnswerException>(() => Ask(StubHttpHandler.Json(answer)));
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("[]")]
    [InlineData("{}")]
    [InlineData("""{"timezone":"Europe/Zurich","datetime":12345,"utc_datetime":"2026-12-03T21:14:22Z"}""")]
    public async Task Garbage_is_rejected(string body)
    {
        await Should.ThrowAsync<TimeProviderAnswerException>(() => Ask(StubHttpHandler.Json(body)));
    }

    [Fact]
    public async Task A_duplicate_key_is_a_wrong_answer_not_a_caller_error()
    {
        var body = TimeNowAnswers.Zurich.Replace("\"timezone\":", "\"timezone\":\"Europe/Zurich\",\"timezone\":", StringComparison.Ordinal);

        await Should.ThrowAsync<TimeProviderAnswerException>(() => Ask(StubHttpHandler.Json(body)));
    }

    [Fact]
    public async Task An_unreadable_charset_is_a_wrong_answer()
    {
        var handler = new StubHttpHandler((_, _) =>
        {
            var content = new StringContent(TimeNowAnswers.Zurich);
            content.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("application/json") { CharSet = "no-such-charset" };
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = content });
        });

        await Should.ThrowAsync<TimeProviderAnswerException>(() => Ask(handler));
    }

    [Theory]
    [InlineData(HttpStatusCode.InternalServerError)]
    [InlineData(HttpStatusCode.BadGateway)]
    [InlineData(HttpStatusCode.TooManyRequests)]
    [InlineData(HttpStatusCode.NotFound)]
    public async Task An_error_status_is_a_failed_call(HttpStatusCode status)
    {
        await Should.ThrowAsync<HttpRequestException>(() => Ask(StubHttpHandler.Status(status)));
    }
}
