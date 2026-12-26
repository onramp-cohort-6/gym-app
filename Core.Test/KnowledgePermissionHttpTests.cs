using System.Net;
using System.Net.Http.Headers;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.Gyms;
using Core.Domain.Identity;
using Core.Test.Infrastructure;
using Xunit;

namespace Core.Test;

/// <summary>
/// <c>knowledge.manage</c> through the real <c>Core.Api</c> pipeline (see <see cref="ApiHost"/>), with the seeded gym
/// roles and tokens issued by the real token service, so each token carries the permissions its role really has.
/// </summary>
[Collection("Integration")]
public sealed class KnowledgePermissionHttpTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    /// <summary>A Manager may list the knowledge documents; a Coach and a Member are refused.</summary>
    [Theory]
    [InlineData("Manager", HttpStatusCode.OK)]
    [InlineData("Coach", HttpStatusCode.Forbidden)]
    [InlineData("Member", HttpStatusCode.Forbidden)]
    public async Task Knowledge_documents_need_knowledge_manage(string roleName, HttpStatusCode expected)
    {
        await using var api = await ApiHost.StartAsync(pg.ConnectionString, ("Stubs__Enabled", "true"));
        var token = await SeedUserAndTokenAsync(GymRoles.All.Single(r => r.Name == roleName).Id);

        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/knowledge/documents");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var response = await api.Client.SendAsync(request);

        Assert.Equal(expected, response.StatusCode);
    }

    private async Task<string> SeedUserAndTokenAsync(Guid roleId)
    {
        var id = Guid.NewGuid();
        var workspace = new Workspace { Id = Guid.NewGuid(), Name = $"ws-{Uid()}", Kind = WorkspaceKind.Managed };
        await using (var db = SeedDb())
        {
            db.Workspaces.Add(workspace);
            db.Users.Add(new User
            {
                Id = id, Email = $"knowledge-{Uid()}@test.local", FirstName = "Knowledge User", PasswordHash = "not-used",
                IsActive = true, EmailVerified = true, LastWorkspaceId = workspace.Id,
                Mfa = new MfaSettings { UserId = id },
                Notifications = new NotificationSettings { UserId = id },
            });
            db.WorkspaceMemberships.Add(new WorkspaceMembership
            {
                Id = Guid.NewGuid(), UserId = id, WorkspaceId = workspace.Id, RoleId = roleId,
                IsActive = true, JoinedAt = DateTimeOffset.UtcNow,
            });
            await db.SaveChangesAsync();
        }

        await using var ctx = AsAnon();
        var user = await ctx.Get<IUserRepository>().GetByIdWithRoleAsync(id) ?? throw new InvalidOperationException("seeded user missing");
        return (await ctx.Get<ITokenIssuanceService>().IssueAsync(user, workspace.Id)).AccessToken;
    }
}
