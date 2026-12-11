using System.Reflection;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.Extensions.Logging;
using Core.Api.Controllers;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.ActivityLog.Queries.GetActivityLog;
using Core.Application.Features.Notifications.Commands.SendNotification;
using Core.Application.Features.Roles.Commands.CreateRole;
using Core.Application.Features.Roles.Commands.UpdateRole;
using Core.Application.Features.Roles.Queries.GetRoles;
using Core.Application.Features.Users.Commands.CreateUser;
using Core.Application.Features.Users.Commands.UpdateUser;
using Core.Application.Features.Users.Queries.GetUsers;
using Core.Domain.Identity;
using Core.Domain.Notifications;
using Core.Test.Infrastructure;
using Xunit;

namespace Core.Test;

/// <summary>
/// Stage C contract tests — pure reflection/serialization checks, no database needed, so this
/// class deliberately does not join the <c>"Integration"</c> collection.
///
/// The Tenant → Workspace rename is a wire-contract change: clients must see
/// <c>workspaceId</c>/<c>workspaceIds</c> everywhere and <c>tenantId</c> nowhere. These tests
/// pin the new surface so a stray leftover property or a dropped route fails loudly.
/// </summary>
public sealed class WorkspaceRenameContractTests
{
    // Serializing with the web defaults (camelCase) mirrors what ASP.NET emits on the wire.
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    // ── Routes ────────────────────────────────────────────────────────────────

    /// <summary>Every route the spec requires under <c>/api/v1/workspaces</c> — method + verb.</summary>
    public static TheoryData<string, string> WorkspaceRoutes => new()
    {
        { "GET",    "api/v1/workspaces" },
        { "POST",   "api/v1/workspaces" },
        { "PUT",    "api/v1/workspaces/{workspaceId:guid}" },
        { "DELETE", "api/v1/workspaces/{workspaceId:guid}" },
        { "POST",   "api/v1/workspaces/{workspaceId:guid}/leave" },
        { "GET",    "api/v1/workspaces/{workspaceId:guid}/members" },
        { "POST",   "api/v1/workspaces/{workspaceId:guid}/members" },
        { "PUT",    "api/v1/workspaces/{workspaceId:guid}/members/{userId:guid}" },
        { "DELETE", "api/v1/workspaces/{workspaceId:guid}/members/{userId:guid}" },
        { "GET",    "api/v1/workspaces/{workspaceId:guid}/assignable-roles" },
        { "POST",   "api/v1/workspaces/{workspaceId:guid}/invites" },
    };

    [Theory]
    [MemberData(nameof(WorkspaceRoutes))]
    public void WorkspacesController_exposes_the_stage_C_route(string verb, string route)
    {
        Assert.Contains((route, verb), GetRoutes(typeof(WorkspacesController)));
    }

    /// <summary>The <c>/api/v1/tenants</c> alias routes were removed in step 10 — no controller
    /// may answer under that prefix again.</summary>
    [Fact]
    public void No_controller_exposes_a_legacy_tenants_route()
    {
        var controllers = typeof(WorkspacesController).Assembly.GetTypes()
            .Where(t => t.IsSubclassOf(typeof(ControllerBase)) && !t.IsAbstract
                        && t.GetCustomAttribute<RouteAttribute>() is not null);

        foreach (var controller in controllers)
            Assert.DoesNotContain(GetRoutes(controller), r => r.Route.StartsWith("api/v1/tenants"));
    }

    // ── Query parameters ──────────────────────────────────────────────────────

    /// <summary><c>GET /api/v1/users</c> and the three <c>GET /api/v1/activity*</c> endpoints
    /// filter on <c>?workspaceId=</c> now. Asserting the parameter name itself — not just the
    /// type — is what catches a leftover <c>tenantId</c> binding.</summary>
    [Theory]
    [InlineData(typeof(UsersController), "Get")]
    [InlineData(typeof(ActivityController), "Get")]
    [InlineData(typeof(ActivityController), "GetUserTimeline")]
    [InlineData(typeof(ActivityController), "GetEntityHistory")]
    public void Workspace_filter_query_parameter_is_named_workspaceId(Type controller, string action)
    {
        var method = controller.GetMethod(action)!;

        var workspaceParam = method.GetParameters()
            .SingleOrDefault(p => p.Name == "workspaceId");
        Assert.NotNull(workspaceParam);
        Assert.Equal(typeof(Guid?), workspaceParam.ParameterType);
        Assert.NotNull(workspaceParam.GetCustomAttribute<FromQueryAttribute>());

        Assert.DoesNotContain(method.GetParameters(), p => p.Name!.Contains("tenant", StringComparison.OrdinalIgnoreCase));
    }

    // ── Request/response property names ───────────────────────────────────────

    /// <summary>Commands bound from request bodies must expose <c>workspaceId</c> on the wire
    /// and nothing named <c>tenantId</c>. Property names are asserted (not just serialized
    /// output) so the check also covers properties a caller might legitimately leave null.</summary>
    [Theory]
    [InlineData(typeof(CreateUserCommand))]
    [InlineData(typeof(UpdateUserCommand))]
    [InlineData(typeof(CreateRoleCommand))]
    [InlineData(typeof(UpdateRoleCommand))]
    public void Request_records_expose_workspaceId_and_never_tenantId(Type recordType)
    {
        Assert.NotNull(recordType.GetProperty("WorkspaceId"));
        Assert.DoesNotContain(recordType.GetProperties(),
            p => p.Name.Contains("tenant", StringComparison.OrdinalIgnoreCase));

        var json = JsonSerializer.Serialize(Activator.CreateInstance(
            recordType, recordType.GetConstructors()[0].GetParameters()
                .Select(p => p.ParameterType == typeof(string) ? "" :
                             p.ParameterType == typeof(List<string>) ? new List<string>() :
                             p.ParameterType == typeof(List<Guid>) ? new List<Guid>() :
                             p.ParameterType == typeof(List<AddressDto>) ? new List<AddressDto>() :
                             p.ParameterType == typeof(List<SocialLinkDto>) ? new List<SocialLinkDto>() :
                             p.ParameterType == typeof(List<PhoneNumberDto>) ? new List<PhoneNumberDto>() :
                             (object?)null).ToArray()), JsonOptions);

        Assert.Contains("\"workspaceId\"", json);
        Assert.DoesNotContain("tenantId", json, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Response rows serialize <c>workspaceId</c> — the field the frontend reads —
    /// and must not carry a <c>tenantId</c> twin.</summary>
    [Fact]
    public void Response_rows_serialize_workspaceId_and_never_tenantId()
    {
        var workspaceId = Guid.NewGuid();

        var userJson = JsonSerializer.Serialize(new UserResponse(
            Guid.NewGuid(), "u@test.local", "F", "L", Guid.NewGuid(), 2, workspaceId,
            true, false, false, 1, null, null, null, [], [], []), JsonOptions);
        Assert.Contains("\"workspaceId\"", userJson);
        Assert.DoesNotContain("tenantId", userJson, StringComparison.OrdinalIgnoreCase);

        var roleJson = JsonSerializer.Serialize(
            new RoleResponse(Guid.NewGuid(), "R", null, 2, workspaceId), JsonOptions);
        Assert.Contains("\"workspaceId\"", roleJson);
        Assert.DoesNotContain("tenantId", roleJson, StringComparison.OrdinalIgnoreCase);

        var activityJson = JsonSerializer.Serialize(new ActivityLogRowResponse(
            Guid.NewGuid(), Guid.NewGuid(), "a@test.local", "A", workspaceId, "Workspace",
            Guid.NewGuid(), "Updated", null, null, null, DateTimeOffset.UnixEpoch), JsonOptions);
        Assert.Contains("\"workspaceId\"", activityJson);
        Assert.DoesNotContain("tenantId", activityJson, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary><c>POST /notifications/send</c> takes <c>targeting.workspaceIds</c> — the
    /// plural form is easy to miss in a find/replace, so it gets its own assertion.</summary>
    [Fact]
    public void Notification_targeting_serializes_workspaceIds_and_never_tenantIds()
    {
        var json = JsonSerializer.Serialize(
            new NotificationTargeting(TargetScope.ByWorkspace, [Guid.NewGuid()], null), JsonOptions);

        Assert.Contains("\"workspaceIds\"", json);
        Assert.DoesNotContain("tenantIds", json, StringComparison.OrdinalIgnoreCase);
    }

    // ── Enum values ───────────────────────────────────────────────────────────

    /// <summary>Enums travel as numbers on the wire — the member rename must not shift the
    /// stored/sent values.</summary>
    [Fact]
    public void Renamed_enum_members_keep_their_numeric_values()
    {
        Assert.Equal(1, (int)TargetScope.ByWorkspace);
        Assert.Equal(1, (int)RecipientType.Workspace);
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    /// <summary>Full (route, verb) pairs with the <c>[controller]</c> token expanded —
    /// what a client actually calls.</summary>
    private static IEnumerable<(string Route, string Verb)> GetRoutes(Type controllerType)
    {
        var baseRoute = controllerType.GetCustomAttribute<RouteAttribute>()!.Template
            .Replace("[controller]", controllerType.Name[..^"Controller".Length])
            .ToLowerInvariant();

        foreach (var (template, verb) in ActionTemplates(controllerType))
            yield return (template.Length == 0 ? baseRoute : $"{baseRoute}/{template}", verb);
    }

    private static IEnumerable<(string Template, string Verb)> ActionTemplates(Type controllerType)
    {
        foreach (var method in controllerType.GetMethods(
                     BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
        {
            foreach (var attr in method.GetCustomAttributes().OfType<HttpMethodAttribute>())
                foreach (var verb in attr.HttpMethods)
                    yield return (attr.Template ?? "", verb);
        }
    }
}

/// <summary>
/// Integration coverage for the renamed error codes. <c>Users.RoleWorkspaceMismatch</c>
/// (<see cref="WorkspaceScopingTests"/>, <see cref="RoleLevelConstraintTests"/>) and
/// <c>Roles.WorkspaceImmutable</c> (<see cref="RoleManagementTests"/>) are already asserted
/// elsewhere; this class pins the rest.
/// </summary>
[Collection("Integration")]
public sealed class WorkspaceRenameErrorCodeTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    /// <summary>A platform admin still can't mint an account with no workspace. The validator
    /// is the single gate (step 10 removed the handler's unreachable <c>Users.WorkspaceRequired</c>
    /// branch): the pipeline answers 422 <c>Validation.Failed</c> naming <c>WorkspaceId</c>.</summary>
    [Fact]
    public async Task CreateUser_without_workspaceId_fails_validation_on_WorkspaceId()
    {
        var admin = MakePlatformAdmin();

        await using var db = SeedDb();
        db.Users.Add(admin);
        await db.SaveChangesAsync();

        await using var ctx = As(admin.Id, admin.Email);
        var result = await ctx.Sender.Send(new CreateUserCommand(
            $"new-{Uid()}@test.local", "SecurePass@123", "New", "User", UserRoleId, null));

        Assert.False(result.IsSuccess);
        Assert.Equal("Validation.Failed", result.Error.Code);
        Assert.Equal(ErrorType.Validation, result.Error.Type);
        Assert.NotNull(result.Error.FieldErrors);
        Assert.Contains(result.Error.FieldErrors!.Keys, k => k.Contains("WorkspaceId"));
    }

    /// <summary><c>roleId</c> and <c>workspaceId</c> must still travel together on
    /// <c>PUT /users/{id}</c> — sending only <c>roleId</c> fails with
    /// <c>Users.RoleWorkspacePairRequired</c>.</summary>
    [Fact]
    public async Task UpdateUser_with_roleId_but_no_workspaceId_returns_Users_RoleWorkspacePairRequired()
    {
        var admin = MakePlatformAdmin();
        var target = MakeUser();

        await using var db = SeedDb();
        db.Users.Add(admin);
        db.Users.Add(target);
        await db.SaveChangesAsync();

        await using var ctx = As(admin.Id, admin.Email);
        var result = await ctx.Sender.Send(new UpdateUserCommand(
            target.Id, null, null, UserRoleId, null,
            null, null, null, null, null, null, null));

        Assert.False(result.IsSuccess);
        Assert.Equal("Users.RoleWorkspacePairRequired", result.Error.Code);
        Assert.Equal(ErrorType.Validation, result.Error.Type);
    }

    /// <summary>A workspace Admin (non-platform) updating a role must still say which
    /// workspace the update is scoped to — omitting it returns
    /// <c>Roles.WorkspaceRequired</c>.</summary>
    [Fact]
    public async Task UpdateRole_without_workspaceId_returns_Roles_WorkspaceRequired()
    {
        var workspace = new Workspace { Id = Guid.NewGuid(), Name = $"W-{Uid()}" };
        var adminId = Guid.NewGuid();
        var admin = new User
        {
            Id = adminId, Email = $"admin-{Uid()}@test.local", FirstName = "Admin",
            PasswordHash = "x", LastWorkspaceId = workspace.Id, IsActive = true,
            Mfa = new MfaSettings { UserId = adminId },
            Notifications = new NotificationSettings { UserId = adminId }
        };
        // Level 3 — below the caller's Level-1 Admin role, so the level checks pass and the
        // missing-workspace check is what fires.
        var role = new Role
        {
            Id = Guid.NewGuid(), Name = $"Role-{Uid()}", Level = 3, WorkspaceId = workspace.Id
        };

        await using var db = SeedDb();
        db.Workspaces.Add(workspace);
        db.Users.Add(admin);
        db.Roles.Add(role);
        db.WorkspaceMemberships.Add(new WorkspaceMembership
        {
            Id = Guid.NewGuid(), UserId = adminId, WorkspaceId = workspace.Id,
            RoleId = AdminRoleId, IsActive = true, JoinedAt = DateTimeOffset.UtcNow,
        });
        await db.SaveChangesAsync();

        // Role management is off by default; this test is about the workspace check, not the switch.
        await EnableRoleManagementForAsync(admin.Id);

        await using var ctx = As(admin.Id, admin.Email);
        var result = await ctx.Sender.Send(
            new UpdateRoleCommand(role.Id, $"Renamed-{Uid()}", null, 4, null));

        Assert.False(result.IsSuccess);
        Assert.Equal("Roles.WorkspaceRequired", result.Error.Code);
    }

    private static User MakePlatformAdmin()
    {
        var id = Guid.NewGuid();
        return new User
        {
            Id = id, Email = $"sa-{Uid()}@test.local", FirstName = "Admin",
            PasswordHash = "x", IsPlatformAdmin = true, IsActive = true,
            Mfa = new MfaSettings { UserId = id },
            Notifications = new NotificationSettings { UserId = id }
        };
    }

    private static User MakeUser()
    {
        var id = Guid.NewGuid();
        return new User
        {
            Id = id, Email = $"u-{Uid()}@test.local", FirstName = "Target",
            PasswordHash = "x", IsActive = true,
            Mfa = new MfaSettings { UserId = id },
            Notifications = new NotificationSettings { UserId = id }
        };
    }
}
