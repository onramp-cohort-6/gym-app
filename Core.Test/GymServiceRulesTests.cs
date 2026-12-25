using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Core.Api.Controllers.Gym;
using Core.Application.Common.Features;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Common.Paging;
using Core.Application.Features.Booking.Commands.CreateService;
using Core.Application.Features.Booking.Commands.UpdateService;
using Core.Application.Features.Booking.Contracts;
using Core.Application.Features.Booking.Queries.GetService;
using Core.Application.Features.Booking.Queries.GetServices;
using Core.Domain.Identity;
using Core.Infrastructure.Persistence;
using Core.Infrastructure.Persistence.Repositories;
using Xunit;
using ServiceKind = Core.Application.Features.Booking.Contracts.ServiceKind;

namespace Core.Test;

/// <summary>M3.1-B rules that need no database: input checks, the list cursor, the gates and the SQL translation.</summary>
public sealed class GymServiceRulesTests
{
    private static SaveServiceRequest Valid() => new("Yoga", ServiceKind.Class, "Mats provided", 60, 12, true, false, 10.50m, true);

    private static string[] ErrorFields(SaveServiceRequest body) =>
        new CreateServiceCommandValidator().Validate(new CreateServiceCommand(body)).Errors.Select(e => e.PropertyName).Distinct().ToArray();

    /// <summary>A normal body passes, and so do a free service (price null or 0) and the longest duration.</summary>
    [Fact]
    public void Valid_bodies_pass()
    {
        Assert.Empty(ErrorFields(Valid()));
        Assert.Empty(ErrorFields(Valid() with { Price = null, Description = null }));
        Assert.Empty(ErrorFields(Valid() with { Price = 0m, DurationMinutes = 1440 }));
    }

    /// <summary>Each broken field is reported under its own name, for create and for update.</summary>
    [Theory]
    [InlineData("Name")]
    [InlineData("Kind")]
    [InlineData("Description")]
    [InlineData("DurationMinutes")]
    [InlineData("DefaultCapacity")]
    [InlineData("Price")]
    public void A_broken_field_is_named(string field)
    {
        var body = field switch
        {
            "Name" => Valid() with { Name = "   " },
            "Kind" => Valid() with { Kind = (ServiceKind)7 },
            "Description" => Valid() with { Description = new string('x', 2001) },
            "DurationMinutes" => Valid() with { DurationMinutes = 0 },
            "DefaultCapacity" => Valid() with { DefaultCapacity = 1001 },
            _ => Valid() with { Price = 1.005m },
        };

        Assert.Equal([field], ErrorFields(body));
        Assert.False(new UpdateServiceCommandValidator().Validate(new UpdateServiceCommand(Guid.NewGuid(), body)).IsValid);
    }

    /// <summary>A cursor reads back as written, and anything else is refused by the list query.</summary>
    [Fact]
    public void Cursor_round_trips_and_rejects_other_text()
    {
        var createdAt = new DateTimeOffset(2026, 12, 24, 10, 30, 0, TimeSpan.Zero).AddTicks(1234560);
        var id = Guid.NewGuid();

        Assert.True(CursorCodec.TryDecode(CursorCodec.Encode(createdAt, id), out var readAt, out var readId));
        Assert.Equal(createdAt, readAt);
        Assert.Equal(id, readId);

        var validator = new GetServicesQueryValidator();
        Assert.True(validator.Validate(new GetServicesQuery()).IsValid);
        foreach (var bad in new[] { "nonsense!", "YWJj", "OTk5OTk5OTk5OTk5OTk5OTk5OXx4" })
            Assert.False(validator.Validate(new GetServicesQuery(Cursor: bad)).IsValid, bad);
    }

    /// <summary>All four requests are behind the <c>gym.services</c> feature key.</summary>
    [Theory]
    [InlineData(typeof(GetServicesQuery))]
    [InlineData(typeof(GetServiceQuery))]
    [InlineData(typeof(CreateServiceCommand))]
    [InlineData(typeof(UpdateServiceCommand))]
    public void Requests_need_the_services_feature(Type request) =>
        Assert.Equal(FeatureRegistry.Keys.GymServices, request.GetCustomAttribute<RequiresFeatureAttribute>()?.Key);

    /// <summary>Create and update need <c>services.manage</c>; the reads are open to any member.</summary>
    [Fact]
    public void Writes_need_services_manage()
    {
        string? Policy(string action) => typeof(ServicesController).GetMethod(action)!.GetCustomAttribute<AuthorizeAttribute>()?.Policy;

        Assert.Equal(PermissionCatalog.Policies.ServicesManage, Policy(nameof(ServicesController.Create)));
        Assert.Equal(PermissionCatalog.Policies.ServicesManage, Policy(nameof(ServicesController.Update)));
        Assert.Null(Policy(nameof(ServicesController.GetServices)));
        Assert.Null(Policy(nameof(ServicesController.GetService)));
    }

    /// <summary>The repository queries translate to PostgreSQL (building the SQL opens no connection).</summary>
    [Fact]
    public void Repository_queries_translate_to_sql()
    {
        var options = new DbContextOptionsBuilder<CoreDbContext>().UseNpgsql("Host=localhost;Database=model-only").Options;
        using var context = new CoreDbContext(options);
        var repository = new GymServiceRepository(context);
        var now = DateTimeOffset.UtcNow;

        var list = repository.ListQuery(new ServiceListFilter(
            false, Core.Domain.Bookings.ServiceKind.Class, now, now.AddDays(1), new ServiceCursor(now, Guid.NewGuid()), 21)).ToQueryString();
        var sessions = repository.UpcomingSessionsQuery([Guid.NewGuid()], now).ToQueryString();

        Assert.Contains("\"Services\"", list);
        Assert.Contains("\"Bookings\"", sessions);
    }
}
