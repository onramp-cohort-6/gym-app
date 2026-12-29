using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Ai.Contracts;
using Core.Application.Features.Ai.Knowledge;
using Core.Application.Features.Gyms.Contracts;
using Core.Domain.Gyms;
using Core.Domain.Identity;
using Core.Infrastructure.BackgroundJobs;
using Core.Test.Infrastructure;
using MediatR;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Core.Test;

/// <summary>
/// Text knowledge documents (#645): create, index and read, on the real database with a fake embedding model.
/// </summary>
[Collection("Integration")]
public sealed class KnowledgeDocumentsTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    private readonly FakeEmbeddingClient _embeddings = new();

    private sealed record Staff(Guid GymId, Guid UserId, string Email);

    private async Task<Staff> SeedManagerAsync()
    {
        var id = Guid.NewGuid();
        var gym = new Workspace { Id = Guid.NewGuid(), Name = $"kd-{Uid()}", Kind = WorkspaceKind.Managed };
        var email = $"kd-{Uid()}@test.local";
        await using var db = SeedDb();
        db.Workspaces.Add(gym);
        db.Users.Add(new User
        {
            Id = id, Email = email, PasswordHash = "x", IsActive = true, EmailVerified = true, LastWorkspaceId = gym.Id,
            Mfa = new MfaSettings { UserId = id }, Notifications = new NotificationSettings { UserId = id },
        });
        db.WorkspaceMemberships.Add(new WorkspaceMembership
        {
            Id = Guid.NewGuid(), UserId = id, WorkspaceId = gym.Id, RoleId = GymRoles.ManagerId, IsActive = true,
            JoinedAt = DateTimeOffset.UtcNow,
        });
        await db.SaveChangesAsync();
        return new Staff(gym.Id, id, email);
    }

    private TestContext As(Staff staff) => As(staff.UserId, staff.Email, workspaceId: staff.GymId);

    private static CreateKnowledgeDocumentRequest Text(string title = "Sauna rules") =>
        new(title, KnowledgeSourceType.Text, "en", "The sauna opens at seven.", null);

    private async Task<KnowledgeDocumentDto> CreateAsync(Staff staff, string title = "Sauna rules")
    {
        await using var ctx = As(staff);
        var result = await ctx.Get<ISender>().Send(new CreateKnowledgeDocumentCommand(Text(title)));
        Assert.True(result.IsSuccess, result.Error.Code);
        return result.Value!;
    }

    private async Task RunJobAsync(Guid gymId, Guid documentId)
    {
        await using var ctx = AsAnon();
        var repository = ctx.Get<IKnowledgeIndexRepository>();
        var job = new KnowledgeIndexJob(
            ctx.Get<ITenantScope>(),
            new KnowledgeIndexer(repository, _embeddings, NullLogger<KnowledgeIndexer>.Instance),
            repository,
            NullLogger<KnowledgeIndexJob>.Instance);
        await job.IndexAsync(gymId, documentId, default);
    }

    private async Task<KnowledgeDocumentDto> GetAsync(Staff staff, Guid id)
    {
        await using var ctx = As(staff);
        var result = await ctx.Get<ISender>().Send(new GetKnowledgeDocumentQuery(id));
        Assert.True(result.IsSuccess, result.Error.Code);
        return result.Value!;
    }

    private async Task<List<KnowledgeDocumentRowDto>> ListAsync(
        Staff staff, string? search = null, KnowledgeDocumentStatus? status = null)
    {
        await using var ctx = As(staff);
        var result = await ctx.Get<ISender>().Send(new GetKnowledgeDocumentsQuery(1, 50, search, status));
        Assert.True(result.IsSuccess, result.Error.Code);
        return result.Value!.Items;
    }

    /// <summary>A new document is queued for indexing and, once the job ran, is Indexed with its chunk.</summary>
    [Fact]
    public async Task A_created_document_is_queued_then_indexed()
    {
        var staff = await SeedManagerAsync();
        TestKnowledgeIndexScheduler scheduler;
        KnowledgeDocumentDto created;
        await using (var ctx = As(staff))
        {
            var result = await ctx.Get<ISender>().Send(new CreateKnowledgeDocumentCommand(Text()));
            Assert.True(result.IsSuccess, result.Error.Code);
            created = result.Value!;
            scheduler = ctx.Get<TestKnowledgeIndexScheduler>();
        }

        Assert.Equal(KnowledgeDocumentStatus.Indexing, created.Status);
        Assert.Equal((staff.GymId, created.Id), Assert.Single(scheduler.Enqueued));

        await RunJobAsync(staff.GymId, created.Id);

        var document = await GetAsync(staff, created.Id);
        Assert.Equal((KnowledgeDocumentStatus.Indexed, 1), (document.Status, document.ChunkCount));
        Assert.NotNull(document.IndexedAt);
        Assert.Equal("The sauna opens at seven.", document.Content);
    }

    /// <summary>The list filters by title, ignoring case and taking wildcards literally, and by status.</summary>
    [Fact]
    public async Task The_list_filters_by_title_and_status()
    {
        var staff = await SeedManagerAsync();
        var sauna = await CreateAsync(staff);
        var pool = await CreateAsync(staff, "Pool 100%");
        await RunJobAsync(staff.GymId, sauna.Id);

        Assert.Equal([pool.Id, sauna.Id], (await ListAsync(staff)).Select(d => d.Id));
        Assert.Equal([sauna.Id], (await ListAsync(staff, search: "SAUNA")).Select(d => d.Id));
        Assert.Equal([pool.Id], (await ListAsync(staff, search: "%")).Select(d => d.Id));
        Assert.Equal([sauna.Id], (await ListAsync(staff, status: KnowledgeDocumentStatus.Indexed)).Select(d => d.Id));
    }

    /// <summary>Another gym's document is 404 and never listed, and its job cannot index it.</summary>
    [Fact]
    public async Task Another_gym_never_sees_the_document()
    {
        var gymA = await SeedManagerAsync();
        var gymB = await SeedManagerAsync();
        var document = await CreateAsync(gymA);

        await RunJobAsync(gymB.GymId, document.Id);

        await using (var ctx = As(gymB))
        {
            var result = await ctx.Get<ISender>().Send(new GetKnowledgeDocumentQuery(document.Id));
            Assert.Equal("Knowledge.NotFound", result.Error.Code);
        }
        Assert.Empty(await ListAsync(gymB));
        Assert.Equal(KnowledgeDocumentStatus.Indexing, (await GetAsync(gymA, document.Id)).Status);
    }

    /// <summary>A file, the Upload source, an unknown language or no text is refused and nothing is saved.</summary>
    [Fact]
    public async Task Only_text_documents_are_accepted()
    {
        var staff = await SeedManagerAsync();
        CreateKnowledgeDocumentRequest[] bad =
        [
            Text() with { MediaAssetId = Guid.NewGuid() },
            Text() with { SourceType = KnowledgeSourceType.Upload },
            Text() with { Language = "fr" },
            Text() with { Content = " " },
        ];

        foreach (var request in bad)
        {
            await using var ctx = As(staff);
            var result = await ctx.Get<ISender>().Send(new CreateKnowledgeDocumentCommand(request));
            Assert.Equal("Validation.Failed", result.Error.Code);
        }

        Assert.Empty(await ListAsync(staff));
    }

    /// <summary>A job that could not be queued leaves the document Failed, not Indexing.</summary>
    [Fact]
    public async Task A_document_that_cannot_be_queued_is_Failed()
    {
        var staff = await SeedManagerAsync();
        await using var ctx = As(staff);
        ctx.Get<TestKnowledgeIndexScheduler>().Refuses = true;

        var result = await ctx.Get<ISender>().Send(new CreateKnowledgeDocumentCommand(Text()));

        Assert.Equal(KnowledgeDocumentStatus.Failed, result.Value!.Status);
        Assert.Equal(KnowledgeDocumentStatus.Failed, (await GetAsync(staff, result.Value.Id)).Status);
    }

    /// <summary>
    /// Through the real API and Hangfire: the queued job runs in the document's gym. With no embedding key it ends
    /// Failed, which only a job that found the document can do.
    /// </summary>
    [Fact]
    public async Task The_posted_document_is_picked_up_by_the_job_server()
    {
        var staff = await SeedManagerAsync();
        await using var api = await ApiHost.StartAsync(pg.ConnectionString, ("OpenRouter__ApiKey", ""));
        await using (var ctx = AsAnon())
        {
            var user = await ctx.Get<IUserRepository>().GetByIdWithRoleAsync(staff.UserId);
            var token = (await ctx.Get<ITokenIssuanceService>().IssueAsync(user!, staff.GymId)).AccessToken;
            api.Client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        var response = await api.Client.PostAsJsonAsync("/api/v1/knowledge/documents",
            new { title = "Sauna", sourceType = "Text", language = "en", content = "The sauna opens at seven." });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var id = body.RootElement.GetProperty("payload").GetProperty("id").GetGuid();

        var status = "Indexing";
        for (var attempt = 0; attempt < 240 && status == "Indexing"; attempt++)
        {
            await Task.Delay(250);
            using var read = JsonDocument.Parse(await api.Client.GetStringAsync($"/api/v1/knowledge/documents/{id}"));
            status = read.RootElement.GetProperty("payload").GetProperty("status").GetString()!;
        }

        Assert.Equal("Failed", status);
    }

    /// <summary>A failed embedding call and a crash inside the job both end in Failed.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A_failed_or_crashed_run_is_Failed(bool crash)
    {
        var staff = await SeedManagerAsync();
        var document = await CreateAsync(staff);
        if (crash)
            _embeddings.DuringCall = () => throw new InvalidOperationException("boom");
        else
            _embeddings.FailOnCall = 1;

        await RunJobAsync(staff.GymId, document.Id);

        Assert.Equal(KnowledgeDocumentStatus.Failed, (await GetAsync(staff, document.Id)).Status);
    }
}
