using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.IdentityModel.Tokens;
using Core.Application.Common.Cqrs;
using Core.Application.Common.Paging;
using Core.Application.Features.Gyms.Queries.GetDirectoryGym;
using Core.Application.Features.Gyms.Queries.GetDirectoryOptions;
using Core.Application.Features.Gyms.Queries.ListDirectoryGyms;
using Core.Domain.Gyms;
using Core.Domain.Identity;
using Core.Infrastructure.Persistence;
using Core.Infrastructure.Persistence.Repositories;
using Core.Test.Infrastructure;
using Xunit;

namespace Core.Test;

/// <summary>
/// The public gym directory (<c>/directory/*</c>, M1.22-B): an anonymous read across gyms. Every test goes through the
/// real <c>Core.Api</c> host. The database is shared with other tests, so lists are narrowed to a unique area.
/// </summary>
[Collection("Integration")]
public sealed class GymDirectoryTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    private const string Base = "/api/v1/directory";

    private sealed record Seeded(Workspace Gym, GymSettings Settings);

    private static string Token() => "z" + Guid.NewGuid().ToString("N")[..10];

    private async Task<T> WithDbAsync<T>(Func<CoreDbContext, Task<T>> action)
    {
        var scope = new TenantScope(NullLogger<TenantScope>.Instance);
        using (scope.Bypass("test"))
        await using (var db = new CoreDbContext(new DbContextOptionsBuilder<CoreDbContext>().UseNpgsql(pg.ConnectionString).Options, scope))
            return await action(db);
    }

    private async Task<Seeded> SeedGymAsync(string area, Action<GymSettings>? settings = null, string? name = null,
        string? displayName = null, WorkspaceKind kind = WorkspaceKind.Managed, bool active = true, bool suspended = false)
    {
        var gym = new Workspace
        {
            Id = Guid.NewGuid(),
            Name = name ?? $"gym-{Uid()}",
            DisplayName = displayName,
            Kind = kind,
            TimeZone = "Asia/Beirut",
            IsActive = active,
            IsSuspended = suspended,
        };
        var row = new GymSettings
        {
            WorkspaceId = gym.Id,
            JoinCode = "D" + Guid.NewGuid().ToString("N")[..7].ToUpperInvariant(),
            CheckInQrToken = "qr-" + Guid.NewGuid().ToString("N"),
            IsListed = true,
            City = "Beirut",
            Area = area,
            Address = "1 Main St",
            Latitude = 33.8938m,
            Longitude = 35.5018m,
            Phone = "+961 71 " + Guid.NewGuid().ToString("N")[..6],
            Description = "A friendly gym",
        };
        settings?.Invoke(row);
        await WithDbAsync(async db =>
        {
            db.Workspaces.Add(gym);
            db.GymSettings.Add(row);
            return await db.SaveChangesAsync();
        });
        return new Seeded(gym, row);
    }

    private async Task<User> SeedMemberAsync(Workspace gym, Action<User>? change = null)
    {
        var id = Guid.NewGuid();
        var user = new User
        {
            Id = id,
            Email = $"dir-{Uid()}@test.local",
            FirstName = "Secretfirst" + Uid(),
            LastName = "Secretlast" + Uid(),
            PasswordHash = "x",
            IsActive = true,
            Mfa = new MfaSettings { UserId = id },
            Notifications = new NotificationSettings { UserId = id },
        };
        change?.Invoke(user);
        await using var seed = SeedDb();
        seed.Users.Add(user);
        seed.WorkspaceMemberships.Add(new WorkspaceMembership
        {
            Id = Guid.NewGuid(),
            UserId = id,
            WorkspaceId = gym.Id,
            RoleId = AdminRoleId,
            IsActive = true,
            JoinedAt = DateTimeOffset.UtcNow,
        });
        await seed.SaveChangesAsync();
        return user;
    }

    private Task<ApiHost> StartAsync(params (string, string)[] environment) => ApiHost.StartAsync(pg.ConnectionString, environment);

    private static async Task<(HttpStatusCode Status, string Raw, JsonElement Json)> GetAsync(ApiHost api, string url,
        string? token = null, string? forwardedFor = null)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        if (token is not null) request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        if (forwardedFor is not null) request.Headers.Add("X-Forwarded-For", forwardedFor);
        using var response = await api.Client.SendAsync(request);
        var raw = await response.Content.ReadAsStringAsync();
        var json = raw.Length == 0 ? default : JsonSerializer.Deserialize<JsonElement>(raw);
        return (response.StatusCode, raw, json);
    }

    private static async Task<JsonElement> DataAsync(ApiHost api, string url, string? token = null)
    {
        var (status, raw, json) = await GetAsync(api, url, token);
        Assert.True(status == HttpStatusCode.OK, $"{url} answered {(int)status}: {raw}");
        return json.GetProperty("payload");
    }

    private static string[] Fields(JsonElement element) =>
        element.EnumerateObject().Select(p => p.Name).Order(StringComparer.Ordinal).ToArray();

    private static Guid[] Ids(JsonElement page) =>
        page.GetProperty("items").EnumerateArray().Select(i => i.GetProperty("gymId").GetGuid()).ToArray();

    private static string Jwt(User user, Guid workspaceId, DateTime? expires = null)
    {
        var end = expires ?? DateTime.UtcNow.AddMinutes(10);
        var credentials = new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(ApiHost.JwtKey)), SecurityAlgorithms.HmacSha256);
        return new JwtSecurityTokenHandler().WriteToken(new JwtSecurityToken(ApiHost.JwtIssuer, ApiHost.JwtIssuer,
            [new Claim("sub", user.Id.ToString()), new Claim("email", user.Email!), new Claim("workspace_id", workspaceId.ToString())],
            end.AddHours(-1), end, credentials));
    }

    // ── Which gyms appear ─────────────────────────────────────────────────────

    /// <summary>
    /// Only a listed, usable, Managed gym with city, address and map location is in the list and has a profile. Every
    /// other id, existing or not, gets the same 404.
    /// </summary>
    [Fact]
    public async Task Only_listed_usable_complete_gyms_appear_and_every_other_id_is_the_same_404()
    {
        var area = Token();
        var good = await SeedGymAsync(area);
        Seeded[] hidden =
        [
            await SeedGymAsync(area, s => s.IsListed = false),
            await SeedGymAsync(area, suspended: true),
            await SeedGymAsync(area, active: false),
            await SeedGymAsync(area, kind: WorkspaceKind.Personal),
            await SeedGymAsync(area, s => s.City = null),
            await SeedGymAsync(area, s => s.City = "  "),
            await SeedGymAsync(area, s => s.Address = null),
            await SeedGymAsync(area, s => s.Address = "  "),
            await SeedGymAsync(area, s => s.Latitude = null),
            await SeedGymAsync(area, s => s.Longitude = null),
        ];

        await using var api = await StartAsync();
        var page = await DataAsync(api, $"{Base}/gyms?area={area}");
        Assert.Equal([good.Gym.Id], Ids(page));
        Assert.Equal(1, page.GetProperty("totalCount").GetInt32());
        await DataAsync(api, $"{Base}/gyms/{good.Gym.Id}");

        var answers = new List<string>();
        foreach (var id in hidden.Select(h => h.Gym.Id).Append(Guid.NewGuid()).Append(Guid.Empty))
        {
            var (status, _, json) = await GetAsync(api, $"{Base}/gyms/{id}");
            Assert.Equal(HttpStatusCode.NotFound, status);
            Assert.Contains("Directory.GymNotFound", json.GetRawText());
            answers.Add(string.Join(";", json.EnumerateObject()
                .Where(p => p.Name != "traceId").Select(p => $"{p.Name}={p.Value.GetRawText()}")));
        }

        Assert.Single(answers.Distinct());
    }

    // ── What is returned ──────────────────────────────────────────────────────

    /// <summary>The exact public fields of every directory response. A new field fails here and has to be added on purpose.</summary>
    [Fact]
    public async Task The_responses_have_exactly_the_public_fields()
    {
        var area = Token();
        var gym = await SeedGymAsync(area);
        await WithDbAsync(async db =>
        {
            db.GymOpeningHours.Add(new GymOpeningHours
            {
                Id = Guid.NewGuid(),
                WorkspaceId = gym.Gym.Id,
                DayOfWeek = DayOfWeek.Monday,
                OpensAt = new TimeOnly(6, 0),
                ClosesAt = new TimeOnly(22, 0),
            });
            db.GymAmenities.Add(new GymAmenity { WorkspaceId = gym.Gym.Id, Code = "Pool" });
            return await db.SaveChangesAsync();
        });

        await using var api = await StartAsync();

        var page = await DataAsync(api, $"{Base}/gyms?area={area}");
        Assert.Equal(["items", "page", "pageSize", "totalCount", "totalPages"], Fields(page));
        Assert.Equal(["area", "city", "gymId", "logoUrl", "name"], Fields(page.GetProperty("items")[0]));

        var profile = await DataAsync(api, $"{Base}/gyms/{gym.Gym.Id}");
        Assert.Equal(
            ["address", "amenities", "area", "city", "description", "gymId", "latitude", "logoUrl", "longitude", "name", "openingHours", "phone"],
            Fields(profile));
        Assert.Equal(["closesAt", "dayOfWeek", "opensAt"], Fields(profile.GetProperty("openingHours")[0]));
        Assert.Equal(JsonValueKind.String, profile.GetProperty("amenities")[0].ValueKind);

        var options = await DataAsync(api, $"{Base}/options");
        Assert.Equal(["amenities", "cities"], Fields(options));
        Assert.Equal(["code", "nameAr", "nameEn"], Fields(options.GetProperty("cities")[0]));
        Assert.Equal(DirectoryCatalog.Cities.Select(c => c.Code),
            options.GetProperty("cities").EnumerateArray().Select(c => c.GetProperty("code").GetString()!));
        Assert.Equal(DirectoryCatalog.Amenities.Select(c => c.Code),
            options.GetProperty("amenities").EnumerateArray().Select(c => c.GetProperty("code").GetString()!));
    }

    /// <summary>
    /// The profile carries the stored public values, the gym's own hours and amenities, and nothing about members, the
    /// join code, the QR token, other settings or a hidden phone.
    /// </summary>
    [Fact]
    public async Task The_profile_shows_public_values_and_leaks_nothing_else()
    {
        var area = Token();
        var internalName = "Internal " + Token();
        var gym = await SeedGymAsync(area, name: internalName, displayName: "Public " + area);
        var other = await SeedGymAsync(area);
        var member = await SeedMemberAsync(gym.Gym);
        await WithDbAsync(async db =>
        {
            GymOpeningHours Range(Guid gymId, DayOfWeek day, int from, int to) => new()
            {
                Id = Guid.NewGuid(),
                WorkspaceId = gymId,
                DayOfWeek = day,
                OpensAt = new TimeOnly(from, 0),
                ClosesAt = new TimeOnly(to, 0),
            };
            db.GymOpeningHours.AddRange(
                Range(gym.Gym.Id, DayOfWeek.Monday, 14, 22), Range(gym.Gym.Id, DayOfWeek.Monday, 6, 12),
                Range(gym.Gym.Id, DayOfWeek.Sunday, 9, 13), Range(other.Gym.Id, DayOfWeek.Friday, 1, 2));
            db.GymAmenities.AddRange(
                new GymAmenity { WorkspaceId = gym.Gym.Id, Code = "Wifi" }, new GymAmenity { WorkspaceId = gym.Gym.Id, Code = "Parking" },
                new GymAmenity { WorkspaceId = other.Gym.Id, Code = "Sauna" });
            return await db.SaveChangesAsync();
        });

        await using var api = await StartAsync();
        var (status, raw, json) = await GetAsync(api, $"{Base}/gyms/{gym.Gym.Id}");
        var list = await GetAsync(api, $"{Base}/gyms?area={area}");

        Assert.Equal(HttpStatusCode.OK, status);
        var profile = json.GetProperty("payload");
        Assert.Equal("Public " + area, profile.GetProperty("name").GetString());
        Assert.Equal("Beirut", profile.GetProperty("city").GetString());
        Assert.Equal(area, profile.GetProperty("area").GetString());
        Assert.Equal("1 Main St", profile.GetProperty("address").GetString());
        Assert.Equal(33.8938m, profile.GetProperty("latitude").GetDecimal());
        Assert.Equal(35.5018m, profile.GetProperty("longitude").GetDecimal());
        Assert.Equal("A friendly gym", profile.GetProperty("description").GetString());
        Assert.Equal(JsonValueKind.Null, profile.GetProperty("phone").ValueKind);
        Assert.Equal(
            ["Sunday 09:00-13:00", "Monday 06:00-12:00", "Monday 14:00-22:00"],
            profile.GetProperty("openingHours").EnumerateArray().Select(h =>
                $"{h.GetProperty("dayOfWeek").GetString()} {h.GetProperty("opensAt").GetString()}-{h.GetProperty("closesAt").GetString()}"));
        Assert.Equal(["Parking", "Wifi"], profile.GetProperty("amenities").EnumerateArray().Select(a => a.GetString()!));

        foreach (var body in new[] { raw, list.Raw })
        {
            Assert.DoesNotContain(gym.Settings.JoinCode, body);
            Assert.DoesNotContain(gym.Settings.CheckInQrToken, body);
            // Without the leading "+", which JSON escapes: with it this check could never fail.
            Assert.DoesNotContain(gym.Settings.Phone![1..], body);
            Assert.DoesNotContain(internalName, body);
            Assert.DoesNotContain(member.Id.ToString(), body);
            Assert.DoesNotContain(member.Email!, body);
            Assert.DoesNotContain(member.FirstName!, body);
            Assert.DoesNotContain(member.LastName!, body);
        }
    }

    /// <summary>The phone is public only when the gym turned "show phone" on.</summary>
    [Fact]
    public async Task The_phone_appears_only_when_the_gym_shows_it()
    {
        var shown = await SeedGymAsync(Token(), s => s.ShowPhone = true);
        var hidden = await SeedGymAsync(Token(), s => s.ShowPhone = false);

        await using var api = await StartAsync();

        Assert.Equal(shown.Settings.Phone, (await DataAsync(api, $"{Base}/gyms/{shown.Gym.Id}")).GetProperty("phone").GetString());
        var (_, raw, json) = await GetAsync(api, $"{Base}/gyms/{hidden.Gym.Id}");
        Assert.Equal(JsonValueKind.Null, json.GetProperty("payload").GetProperty("phone").ValueKind);
        Assert.DoesNotContain(hidden.Settings.Phone![1..], raw);
    }

    // ── Search and paging ─────────────────────────────────────────────────────

    /// <summary>Search matches the public name, the area or the city name in either language, ignoring case.</summary>
    [Fact]
    public async Task Search_and_filters_match_name_area_and_city()
    {
        var token = Token();
        var byName = await SeedGymAsync("elsewhere", name: $"Iron {token} House");
        var byArea = await SeedGymAsync($"{token} quarter", s => s.City = "Zahle");
        var renamed = await SeedGymAsync("elsewhere", name: $"old {token}x", displayName: "Renamed");

        await using var api = await StartAsync();
        async Task<Guid[]> Find(string query) => Ids(await DataAsync(api, $"{Base}/gyms?pageSize=100&{query}"));

        var found = await Find($"search={token.ToUpperInvariant()}");
        Assert.Equal(new[] { byName.Gym.Id, byArea.Gym.Id }.Order(), found.Order());
        Assert.DoesNotContain(renamed.Gym.Id, found);
        Assert.Equal([byArea.Gym.Id], await Find($"area={token.ToUpperInvariant()}"));
        Assert.Equal([byArea.Gym.Id], await Find($"search={token}&city=Zahle"));
        Assert.Equal([byName.Gym.Id], await Find($"search={token}&city=Beirut"));
        Assert.Empty(await Find($"search={token}&city=zahle"));
        Assert.Empty(await Find($"search={token}&city=Atlantis"));
        Assert.Empty(await Find($"search={token}&city=%00"));
        Assert.Empty(await Find($"search={token}&area=elsewhere&city=Zahle"));

        // City names, English and Arabic. Other tests list gyms too, so only membership is checked, within one area.
        foreach (var term in new[] { "zah", Uri.EscapeDataString("زحلة") })
            Assert.Equal([byArea.Gym.Id], await Find($"search={term}&area={token}"));
    }

    /// <summary>The LIKE wildcards and the escape character in a search are searched for literally.</summary>
    [Theory]
    [InlineData("%")]
    [InlineData("_")]
    [InlineData("\\")]
    public async Task Wildcards_are_literal(string wildcard)
    {
        var token = Token();
        var plain = await SeedGymAsync($"{token}ab", name: $"{token}ab");
        var literal = await SeedGymAsync($"{token}{wildcard}b", name: $"{token}{wildcard}b");

        await using var api = await StartAsync();
        var term = Uri.EscapeDataString(token + wildcard);

        Assert.Equal([literal.Gym.Id], Ids(await DataAsync(api, $"{Base}/gyms?search={term}")));
        Assert.Equal([literal.Gym.Id], Ids(await DataAsync(api, $"{Base}/gyms?area={term}")));
        Assert.DoesNotContain(plain.Gym.Id, Ids(await DataAsync(api, $"{Base}/gyms?search={term}")));
    }

    /// <summary>Offset pages ordered by name then id, with the page size clamped and hostile values never a 500.</summary>
    [Fact]
    public async Task Pages_are_ordered_and_clamped()
    {
        var area = Token();
        var c = await SeedGymAsync(area, name: "c-" + area);
        var a = await SeedGymAsync(area, name: "zzz-" + area, displayName: "a-" + area);
        var b = await SeedGymAsync(area, name: "b-" + area);

        await using var api = await StartAsync();

        var all = await DataAsync(api, $"{Base}/gyms?area={area}&pageSize=1000");
        Assert.Equal([a.Gym.Id, b.Gym.Id, c.Gym.Id], Ids(all));
        Assert.Equal(PageRequest.MaxPageSize, all.GetProperty("pageSize").GetInt32());

        var second = await DataAsync(api, $"{Base}/gyms?area={area}&pageSize=2&page=2");
        Assert.Equal([c.Gym.Id], Ids(second));
        Assert.Equal(2, second.GetProperty("totalPages").GetInt32());

        var defaults = await DataAsync(api, $"{Base}/gyms?area={area}&pageSize=-1&page=-5");
        Assert.Equal(1, defaults.GetProperty("page").GetInt32());
        Assert.Equal(PageRequest.DefaultPageSize, defaults.GetProperty("pageSize").GetInt32());

        var far = await DataAsync(api, $"{Base}/gyms?area={area}&pageSize=100&page={int.MaxValue}");
        Assert.Empty(Ids(far));
        Assert.Equal(3, far.GetProperty("totalCount").GetInt32());

        foreach (var query in new[] { "search=" + new string('a', 101), "area=" + new string('a', 101), "search=a%00b", "area=%00" })
            Assert.Equal(HttpStatusCode.UnprocessableEntity, (await GetAsync(api, $"{Base}/gyms?{query}")).Status);
    }

    // ── Callers ───────────────────────────────────────────────────────────────

    /// <summary>
    /// A caller who is signed in, even one who is refused everywhere else until they change their credentials or
    /// password, and a caller with an expired or broken token are served like a visitor.
    /// </summary>
    [Fact]
    public async Task A_signed_in_or_expired_caller_is_not_refused()
    {
        var area = Token();
        var gym = await SeedGymAsync(area);
        var ownGym = await SeedGymAsync(Token(), s => s.IsListed = false);
        var member = await SeedMemberAsync(ownGym.Gym);
        var rotate = await SeedMemberAsync(ownGym.Gym, u => u.MustChangeCredentials = true);
        var password = await SeedMemberAsync(ownGym.Gym, u => u.MustChangePassword = true);
        var removed = await SeedMemberAsync(ownGym.Gym, u => u.IsActive = false);

        await using var api = await StartAsync();

        // The control: these tokens are read, and the flagged one is refused on an authenticated route.
        var control = await GetAsync(api, "/api/v1/me/profile", Jwt(rotate, ownGym.Gym.Id));
        Assert.Equal(HttpStatusCode.Forbidden, control.Status);
        Assert.Contains("Auth.CredentialsChangeRequired", control.Raw);

        string[] tokens =
        [
            Jwt(member, ownGym.Gym.Id), Jwt(rotate, ownGym.Gym.Id), Jwt(password, ownGym.Gym.Id), Jwt(removed, ownGym.Gym.Id),
            Jwt(member, ownGym.Gym.Id, DateTime.UtcNow.AddMinutes(-30)), "not-a-token",
        ];
        foreach (var token in tokens)
        {
            await DataAsync(api, $"{Base}/options", token);
            // The caller's own session gym does not narrow or widen what the directory returns.
            Assert.Equal([gym.Gym.Id], Ids(await DataAsync(api, $"{Base}/gyms?area={area}", token)));
            await DataAsync(api, $"{Base}/gyms/{gym.Gym.Id}", token);
            Assert.Equal(HttpStatusCode.NotFound, (await GetAsync(api, $"{Base}/gyms/{ownGym.Gym.Id}", token)).Status);
        }
    }

    /// <summary>Every directory query passes the sign-in gates, the email verification one included.</summary>
    [Theory]
    [InlineData(typeof(GetDirectoryOptionsQuery))]
    [InlineData(typeof(ListDirectoryGymsQuery))]
    [InlineData(typeof(GetDirectoryGymQuery))]
    public void The_directory_queries_are_on_every_gate_allow_list(Type query)
    {
        Assert.True(typeof(IAllowDuringEmailVerification).IsAssignableFrom(query));
        Assert.True(typeof(IAllowDuringCredentialsChange).IsAssignableFrom(query));
    }

    // ── Rate limit ────────────────────────────────────────────────────────────

    /// <summary>
    /// 60 requests a minute per address over all the directory routes. A forwarded header the API was not told to trust
    /// does not give a new budget, and other routes are not affected.
    /// </summary>
    [Fact]
    public async Task The_directory_is_limited_to_60_requests_a_minute_per_address()
    {
        await using var api = await StartAsync();
        string[] routes = [$"{Base}/options", $"{Base}/gyms?search={Token()}", $"{Base}/gyms/{Guid.NewGuid()}"];

        for (var i = 0; i < 60; i++)
            Assert.NotEqual(HttpStatusCode.TooManyRequests, (await GetAsync(api, routes[i % 3])).Status);

        foreach (var route in routes)
            Assert.Equal(HttpStatusCode.TooManyRequests, (await GetAsync(api, route)).Status);
        Assert.Equal(HttpStatusCode.TooManyRequests, (await GetAsync(api, routes[0], forwardedFor: "203.0.113.9")).Status);
        Assert.Equal(HttpStatusCode.OK, (await GetAsync(api, "/api/v1/settings")).Status);
    }

    /// <summary>Behind the proxy (forwarded headers on) each client address has its own budget.</summary>
    [Fact]
    public async Task Behind_the_proxy_each_client_address_has_its_own_budget()
    {
        await using var api = await StartAsync(("ForwardedHeaders__Enabled", "true"));

        for (var i = 0; i < 60; i++)
            Assert.Equal(HttpStatusCode.OK, (await GetAsync(api, $"{Base}/options", forwardedFor: "203.0.113.1")).Status);

        Assert.Equal(HttpStatusCode.TooManyRequests, (await GetAsync(api, $"{Base}/options", forwardedFor: "203.0.113.1")).Status);
        Assert.Equal(HttpStatusCode.OK, (await GetAsync(api, $"{Base}/options", forwardedFor: "203.0.113.2")).Status);
        // Only the last hop, the one the proxy wrote, is read.
        Assert.Equal(HttpStatusCode.TooManyRequests,
            (await GetAsync(api, $"{Base}/options", forwardedFor: "198.51.100.7, 203.0.113.1")).Status);
    }

    // ── Tenancy and statements ────────────────────────────────────────────────

    /// <summary>
    /// The list and the profile send the same number of statements however many gyms there are, and the tenancy bypass
    /// is closed again when the read returns.
    /// </summary>
    [Fact]
    public async Task Reads_use_a_fixed_number_of_statements_and_close_the_bypass()
    {
        var area = Token();
        var first = await SeedGymAsync(area);
        var counter = new SqlCommandCounter();
        var scope = new TenantScope(NullLogger<TenantScope>.Instance);
        await using var db = new CoreDbContext(
            new DbContextOptionsBuilder<CoreDbContext>().UseNpgsql(pg.ConnectionString).AddInterceptors(counter).Options, scope);
        var repository = new GymDirectoryRepository(db, scope);

        async Task<int> CountAsync(Func<Task> read)
        {
            var before = counter.Count;
            await read();
            Assert.False(scope.IsBypassed);
            return counter.Count - before;
        }

        Task List() => repository.ListAsync(null, [], null, area, PageRequest.From(1, 100));

        var one = await CountAsync(List);
        for (var i = 0; i < 4; i++) await SeedGymAsync(area);

        Assert.Equal(2, one);
        Assert.Equal(one, await CountAsync(List));
        Assert.Equal(3, await CountAsync(() => repository.GetAsync(first.Gym.Id)));
        Assert.Equal(1, await CountAsync(() => repository.GetAsync(Guid.NewGuid())));
    }
}
