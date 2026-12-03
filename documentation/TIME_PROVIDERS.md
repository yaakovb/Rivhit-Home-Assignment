# External time providers: research

Status: **research input** for milestone 2, proposal P1 in [`plans/02-time-source.md`](../plans/02-time-source.md). The decision itself is recorded in [`DECISIONS.md`](../DECISIONS.md) once the user decides.

Written by a research subagent on 2026-12-03. It tested the providers live at about 21:11 UTC with generic curl requests only. Claude spot-checked the two recommended endpoints the same evening: time.now answered in 0.46 s and timeapi.io v1 in 0.34 s, both with an offset and the zone echoed. The report below is as the agent wrote it.

## Summary

Only **two providers work today without a key**: time.now and timeapi.io (its v1 endpoint). Both give an unambiguous UTC instant and echo the zone back, and they come from different operators. worldtimeapi.org could not be reached at all, and the other four candidates checked need an API key.

## Per provider

### 1. time.now
- Endpoint: `GET https://time.now/developer/api/timezone/Europe/Zurich`. No key or sign-up.
- Result: 200. Latency for 3 calls: 0.84 s, 0.40 s, 0.40 s. Over 20 more calls: 0 failures, median 0.40 s, max 0.56 s.
- Response (trimmed): `{"abbreviation":"CET","datetime":"2026-12-03T22:11:22.602051+01:00","timezone":"Europe/Zurich","unixtime":1796332282,"utc_datetime":"2026-12-03T21:11:22.602051Z","utc_offset":"+01:00","dst":false,...,"client_ip":"..."}`
- Gives the UTC instant directly (`utc_datetime` and `unixtime`), plus the local time with its offset. Echoes the zone. Precision is microseconds.
- An unknown zone returns 404 with `{"code":"timezone_not_found"}`. Europe/London works (`+00:00`, GMT).
- Terms: "100% Free ... for personal and commercial projects". It requires a link back to Time.Now in a footer, README or About page. No stated rate limit, no paid API tier, no SLA, and no legal entity named. It has a `/health` endpoint.
- Served through BunnyCDN with `Cache-Control: public, max-age=0` and `CDN-Cache: BYPASS`, so the CDN does not cache responses.
- A January 2026 Python-forum post recommends it as the replacement for worldtimeapi, and it uses worldtimeapi-compatible fields. Whether it is the hosted version of the open-source sleeyax/world-time-api is unverified.

### 2. timeapi.io (v1 endpoint)
- Endpoint: `GET https://timeapi.io/api/v1/time/current/zone?timezone=Europe/Zurich`. No key.
- Result: 200. Latency for 3 calls: 0.27 s, 0.28 s, 0.30 s.
- Over 20 more calls: **2 failures with nginx 502** (median 0.31 s, max 0.72 s). The home page also returned 502 once.
- Response (trimmed): `{"date_time":"2026-12-03T22:11:19.479616+01:00","timezone":"Europe/Zurich","utc_offset_seconds":3600,"dst_active":false}`
- Gives the local time with its offset, which converts to UTC unambiguously. Echoes the zone. Precision is microseconds.
- An unknown zone returns 400 with the plain text `Invalid Timezone`. The full API spec is at `/swagger/v1/swagger.json` (it also has `/current/utc` and `/current/unix_ms`).
- **Avoid its older endpoint** `/api/Time/current/zone?timeZone=`. It returns only the wall-clock time with no offset (`"dateTime":"2026-12-03T22:11:18.2688309"`), and it returned 502 on 2 of its first 3 calls.
- Terms, rate limits and pricing: **unverified**. `/terms` and `/pricing` return 404 or 502. The site only claims "99.99% Uptime". The operator is unknown.

### 3. worldtimeapi.org
- Endpoint: `GET https://worldtimeapi.org/api/timezone/Europe/Zurich`.
- Result: **failed on every attempt** (6 attempts, IPv4 and IPv6, HTTP and HTTPS): "connection reset" during the TLS handshake. Other sites worked from the same network, so this was not a general network problem. An issue on this particular network path couldn't be ruled out.
- Track record: its own FAQ says it "can go down ... for relatively long periods" with "no SLA, no guarantees". StatusGator lists frequent outages, forum posts in 2025 cite 2–15% uptime, and the sleeyax README says commercial use is not allowed.
- **Rejected.**

### 4. API Ninjas worldtime (key required, not called)
- Endpoint: `GET https://api.api-ninjas.com/v1/worldtime?timezone=Europe/Zurich`. Without a key it returns 400 "Missing API Key."
- Documented fields: `utc_datetime`, `unixtime`, `utc_offset`, `timezone`. Precision is seconds.
- Free tier: 3,000 calls a month, capped at 100 an hour. **No commercial use on the free tier** ("evaluation and demo purposes only"). Paid plans start at $39 a month for 100,000 calls.

### 5. TimeZoneDB (key required, not called)
- Endpoint: `GET https://api.timezonedb.com/v2.1/get-time-zone?format=json&by=zone&zone=Europe/Zurich&key=...`. Without a key it returns 400 "Invalid API key".
- **Trap:** `timestamp` is *local* time written as a Unix number. The docs say "Minus the value with gmtOffset to get UTC time." It does give `gmtOffset` and `zoneName`. Precision is seconds.
- Free tier: 1 request per second, and **personal, non-commercial use only**. Premium starts at $4.20 a month.

### 6. ipgeolocation.io (key required, not called)
- Endpoint: `GET https://api.ipgeolocation.io/timezone?tz=Europe/Zurich&apiKey=...`. Without a key it returns 401.
- Documented fields: `date_time_ymd` with offset (`+1100`), `current_time_unix` (milliseconds), and a `time_zone.name` echo. That last one is shown only for a lookup by IP, so whether it is echoed for a lookup by zone name is unverified.
- Free tier: 1,000 credits a day, and **"Production and commercial use allowed"**. Paid plans start at $19 a month. The pricing page states no SLA.

### 7. Abstract API timezone (key required, not called)
- Without a key it returns 400 "Missing api key".
- Its docs show location, coordinate or IP input. **Whether it accepts IANA zone names is unverified.**
- Free tier: 5,000 requests and 1 per second. Paid plans start at $99 a month. The 99.99% SLA is Enterprise only.

GlobeTimeZone (globetimezone.com) was also tried. It returned 429 "Blocked UA: curl/", so it isn't usable as tested, and it's limited to 1,000 requests a month.

## Comparison

| Provider | Key needed | Free limits | Commercial use OK | Gives offset/UTC | Echoes zone | Measured latency | Reliability notes |
|---|---|---|---|---|---|---|---|
| time.now | No | None stated | Yes, with a required link back | Yes: `utc_datetime`, `unixtime`, offset | Yes | 0.40 s median (0/23 failed) | CDN-fronted, no caching, no SLA, unknown legal entity |
| timeapi.io v1 | No | Unverified | Unverified (no terms page) | Yes: offset in `date_time` and `utc_offset_seconds` | Yes | 0.31 s median (2/23 returned 502) | Intermittent 502s, claims 99.99%, no status page |
| worldtimeapi.org | No | n/a | No (per third party) | Yes | Yes | Unreachable | Long history of outages, no SLA |
| API Ninjas | Yes | 3,000/month, 100/hour | Paid plans only | Yes | Yes | Not measured | Commercial vendor |
| TimeZoneDB | Yes | 1/s | Paid plans only | Offset only; `timestamp` is local | Yes | Not measured | Long-running service |
| ipgeolocation.io | Yes | 1,000/day | Yes, on the free tier | Yes: Unix ms and offset | Yes (for zone-name lookup: unverified) | Not measured | Commercial vendor, no SLA stated |
| Abstract | Yes | 5,000 total, 1/s | Unverified | Offset | IANA input unverified | Not measured | SLA on Enterprise only |

## Recommendation

- **Primary: time.now.** It had no failures in the sample and returns the UTC instant directly. Its terms explicitly allow commercial use, it needs no key (a reviewer can run it as is), and its responses are not cached. We must add the link back (one line in the README or footer).
- **Failover: timeapi.io, v1 endpoint only.** It is a different operator on different infrastructure (nginx versus BunnyCDN), needs no key, and its offset makes the UTC conversion unambiguous. Its roughly 10% rate of 502s is acceptable for a failover but argues against making it primary. Its terms are unverified, so `DECISIONS.md` should record that limitation.
- **Production option:** if the terms gap matters, use ipgeolocation.io as the failover (or a third provider). It needs a free key and allows commercial use within 1,000 calls a day. It should be configuration-only and not needed to run locally.
- Don't use TimeZoneDB, API Ninjas or worldtimeapi as free providers: the first two don't allow commercial use on the free tier, and worldtimeapi isn't reachable.

## Risks to design for

- **Local time without an offset** (timeapi.io's older endpoint, TimeZoneDB's `timestamp`): accept only responses that carry an explicit offset or a UTC field, and parse them as `DateTimeOffset`. Never parse a bare `DateTime`.
- **DST transitions:** take the UTC instant from the provider's offset or UTC field; never convert local time to UTC ourselves. Cover the Europe/Zurich and Europe/London changeover hours in unit tests with a fake provider.
- **Wrong or missing zone in the reply:** require the `timezone` field to equal the zone we asked for exactly, and treat a mismatch as a provider failure.
- **Intermittent 5xx errors and slow responses** (seen on timeapi.io): set a short timeout for each provider (about 2 s) and fail over immediately, with no retry loop that adds latency.
- **Stale or cached responses through a CDN:** send `Cache-Control: no-cache`, and reject a time that is not later than the employee's previous record for that shift.
- **Unannounced schema changes or shutdown** (all free providers, no SLA): parse strictly, so a schema change counts as a failure and triggers failover. Keep the provider URL and type in configuration so a provider can be swapped without code changes.
- **Rate limits under load** (unstated for the no-key providers): treat a 429 as a failure and fail over. Keep a key-based provider ready as a configuration-only third option.
- **Network delay between the request and the response:** the recorded time is when the provider answered, at most about a second off at the timeouts above. Accept this and document it.
- **Precision:** both providers return microseconds; store milliseconds or more (`datetime2(3)` or finer) and truncate the same way every time.
- **Live APIs in CI:** use a fake `ITimeSource` or stub handler in tests; never call real providers from CI.
- **Privacy:** time.now echoes the caller's IP in `client_ip`. That is harmless, but don't log the raw response body.

## Not verified

timeapi.io's terms, rate limits and operator; whether worldtimeapi's failure was specific to this network; the four key-based providers' live behaviour (taken from their docs only); time.now's operator and any connection to sleeyax/world-time-api.

## Sources

- [time.now/developer](https://time.now/developer)
- [timeapi.io Swagger](https://timeapi.io/swagger/index.html)
- [worldtimeapi FAQ](https://worldtimeapi.org/pages/faqs)
- [StatusGator: worldtimeapi](https://statusgator.com/services/worldtimeapi)
- [Python forum: Worldtimeapi.org is down](https://discuss.python.org/t/worldtimeapi-org-is-down/76815)
- [sleeyax/world-time-api](https://github.com/sleeyax/world-time-api)
- [TimeZoneDB API](https://timezonedb.com/api)
- [TimeZoneDB get-time-zone reference](https://timezonedb.com/references/get-time-zone)
- [API Ninjas worldtime](https://api-ninjas.com/api/worldtime)
- [API Ninjas pricing](https://api-ninjas.com/pricing)
- [ipgeolocation timezone API](https://ipgeolocation.io/timezone-api.html)
- [ipgeolocation pricing](https://ipgeolocation.io/pricing.html)
- [Abstract timezone API](https://www.abstractapi.com/api/time-date-timezone-api)
