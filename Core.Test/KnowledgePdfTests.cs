using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Common.Options;
using Core.Application.Features.Ai.Contracts;
using Core.Application.Features.Ai.Knowledge;
using Core.Application.Features.Gyms.Contracts;
using Core.Application.Features.Media.Commands.CreateMediaUpload;
using Core.Application.Features.Media.Commands.MarkMediaUploaded;
using Core.Application.Features.Media.Processing;
using Core.Application.Features.Social.Commands.CreatePost;
using Core.Application.Features.Social.Contracts;
using Core.Domain.Gyms;
using Core.Domain.Identity;
using Core.Domain.Media;
using Core.Infrastructure.BackgroundJobs;
using Core.Test.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using UglyToad.PdfPig.Content;
using UglyToad.PdfPig.Core;
using UglyToad.PdfPig.Fonts.Standard14Fonts;
using UglyToad.PdfPig.Writer;
using Xunit;

namespace Core.Test;

/// <summary>PDF knowledge documents (#647): upload, check, text extraction and indexing. The object store is a fake.</summary>
[Collection("Integration")]
public sealed class KnowledgePdfTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    private const string Sentence = "The sauna opens at seven.";

    private sealed class FakeStorage : IMediaStorage
    {
        public Dictionary<string, byte[]> Objects { get; } = [];
        public bool IsAvailable => true;

        public Task<PresignedUpload> CreatePresignedPutAsync(string objectKey, string contentType, TimeSpan lifetime, CancellationToken cancellationToken = default) =>
            Task.FromResult(new PresignedUpload($"https://r2.test/{objectKey}", new Dictionary<string, string>(), DateTimeOffset.UtcNow.Add(lifetime)));

        public Task<StoredObjectInfo?> HeadAsync(string objectKey, CancellationToken cancellationToken = default) =>
            Task.FromResult(Objects.TryGetValue(objectKey, out var content) ? new StoredObjectInfo(content.Length, MediaOptions.DocumentType) : null);

        public Task<byte[]?> DownloadAsync(string objectKey, long maxBytes, CancellationToken cancellationToken = default) =>
            Task.FromResult(Objects.GetValueOrDefault(objectKey));

        public Task UploadAsync(string objectKey, byte[] content, string contentType, CancellationToken cancellationToken = default)
        {
            Objects[objectKey] = content;
            return Task.CompletedTask;
        }

        public Task DeleteObjectAsync(string objectKey, CancellationToken cancellationToken = default)
        {
            Objects.Remove(objectKey);
            return Task.CompletedTask;
        }

        public Task<Func<string, string>?> GetPublicUrlBuilderAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<Func<string, string>?>(null);

        public Task<bool> DownloadToFileAsync(string objectKey, string filePath, long maxBytes, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task UploadFileAsync(string objectKey, string filePath, string contentType, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
    }

    private sealed record Person(Guid GymId, Guid UserId, string Email);

    private readonly FakeStorage _storage = new();
    private readonly FakeEmbeddingClient _embeddings = new();

    private async Task<Person> SeedAsync(Guid roleId)
    {
        var id = Guid.NewGuid();
        var gym = new Workspace { Id = Guid.NewGuid(), Name = $"pdf-{Uid()}", Kind = WorkspaceKind.Managed, TimeZone = "Asia/Beirut" };
        var email = $"pdf-{Uid()}@test.local";
        await using var db = SeedDb();
        db.Workspaces.Add(gym);
        db.Users.Add(new User
        {
            Id = id, Email = email, PasswordHash = "x", IsActive = true, EmailVerified = true, LastWorkspaceId = gym.Id,
            Mfa = new MfaSettings { UserId = id }, Notifications = new NotificationSettings { UserId = id },
        });
        db.WorkspaceMemberships.Add(new WorkspaceMembership
        {
            Id = Guid.NewGuid(), UserId = id, WorkspaceId = gym.Id, RoleId = roleId, IsActive = true, JoinedAt = DateTimeOffset.UtcNow,
        });
        await db.SaveChangesAsync();
        return new Person(gym.Id, id, email);
    }

    private TestContext As(Person person) => As(person.UserId, person.Email, workspaceId: person.GymId);

    /// <summary>One page per entry; an empty entry is a page without text.</summary>
    private static byte[] Pdf(params string[] pages)
    {
        var builder = new PdfDocumentBuilder();
        var font = builder.AddStandard14Font(Standard14Font.Helvetica);
        foreach (var text in pages)
        {
            var page = builder.AddPage(PageSize.A4);
            if (text.Length > 0)
                page.AddText(text, 12, new PdfPoint(50, 700), font);
        }
        return builder.Build();
    }

    private static CreateMediaUploadCommand Declare(long size) => new(MediaKind.Document, MediaOptions.DocumentType, size, 0, 0);

    private CreateMediaUploadCommandHandler UploadHandler(TestContext ctx) =>
        new(ctx.Get<ICallerContextService>(), _storage, ctx.Get<IMediaAssetRepository>(), Options.Create(new MediaOptions()));

    /// <summary>Uploads the bytes as a document and lets the processing worker check them.</summary>
    private async Task<MediaAsset> UploadAsync(Person person, byte[] content)
    {
        await using var ctx = As(person);
        var created = await UploadHandler(ctx).Handle(Declare(content.Length), default);
        Assert.True(created.IsSuccess, created.Error.Code);
        var id = created.Value!.Id;
        _storage.Objects[created.Value.UploadUrl["https://r2.test/".Length..]] = content;
        var marked = await new MarkMediaUploadedCommandHandler(ctx.Get<ICallerContextService>(), _storage,
            ctx.Get<IMediaAssetRepository>(), ctx.Get<IMediaProcessingScheduler>()).Handle(new MarkMediaUploadedCommand(id), default);
        Assert.True(marked.IsSuccess, marked.Error.Code);

        await using var worker = AsAnon();
        await new MediaProcessor(worker.Get<IMediaAssetRepository>(), _storage, worker.Get<IImageProcessor>(), worker.Get<IVideoProcessor>(),
            worker.Get<IPdfReader>(), worker.Get<IMediaEventPublisher>(), worker.Get<ITenantScope>(), Options.Create(new MediaOptions()),
            NullLogger<MediaProcessor>.Instance).ProcessAsync(id);

        await using var db = SeedDb();
        return await db.MediaAssets.IgnoreQueryFilters().AsNoTracking().SingleAsync(a => a.Id == id);
    }

    private async Task<Core.Application.Common.Result<KnowledgeDocumentDto>> AddAsync(Person person, Guid assetId, int maxPages = 100)
    {
        await using var ctx = As(person);
        var handler = new CreateKnowledgeDocumentCommandHandler(ctx.Get<ICallerContextService>(),
            ctx.Get<IKnowledgeDocumentRepository>(), ctx.Get<IKnowledgeIndexRepository>(), ctx.Get<IKnowledgeIndexScheduler>(),
            ctx.Get<IActivityLogService>(), ctx.Get<IMediaAssetRepository>(), _storage, ctx.Get<IPdfReader>(),
            Options.Create(new MediaOptions { MaxDocumentPages = maxPages }));
        return await handler.Handle(new CreateKnowledgeDocumentCommand(
            new CreateKnowledgeDocumentRequest("Rules", KnowledgeSourceType.Upload, "en", null, assetId)), default);
    }

    /// <summary>A real PDF becomes Ready under a new key, its text is indexed and found, and the text stays editable.</summary>
    [Fact]
    public async Task A_real_pdf_becomes_searchable()
    {
        var manager = await SeedAsync(GymRoles.ManagerId);
        var asset = await UploadAsync(manager, Pdf(Sentence));
        Assert.Equal(MediaStatus.Ready, asset.Status);
        Assert.EndsWith(".pdf", asset.ObjectKey);
        Assert.Equal(asset.ObjectKey, Assert.Single(_storage.Objects).Key);

        var added = await AddAsync(manager, asset.Id);
        Assert.True(added.IsSuccess, added.Error.Code);
        Assert.Equal((KnowledgeDocumentStatus.Indexing, asset.Id), (added.Value!.Status, added.Value.MediaAssetId));
        Assert.Contains("sauna", added.Value.Content);

        await using (var job = AsAnon())
        {
            var repository = job.Get<IKnowledgeIndexRepository>();
            await new KnowledgeIndexJob(job.Get<ITenantScope>(),
                    new KnowledgeIndexer(repository, _embeddings, NullLogger<KnowledgeIndexer>.Instance),
                    repository, NullLogger<KnowledgeIndexJob>.Instance)
                .IndexAsync(manager.GymId, added.Value.Id, default);
        }

        await using var ctx = As(manager);
        var search = new KnowledgeSearch(ctx.Get<IKnowledgeIndexRepository>(), _embeddings, ctx.Get<ITenantScope>(),
            NullLogger<KnowledgeSearch>.Instance);
        var hits = await new SearchKnowledgeQueryHandler(ctx.Get<ICallerContextService>(), search)
            .Handle(new SearchKnowledgeQuery(new KnowledgeSearchRequest("sauna", 5)), default);
        Assert.Equal(added.Value.Id, Assert.Single(hits.Value!.Items).DocumentId);

        var edited = await ctx.Sender.Send(new UpdateKnowledgeDocumentCommand(added.Value.Id,
            new UpdateKnowledgeDocumentRequest("House rules", KnowledgeSourceType.Upload, "en", "Opens at eight.", asset.Id)));
        Assert.True(edited.IsSuccess, edited.Error.Code);
        var swapped = await ctx.Sender.Send(new UpdateKnowledgeDocumentCommand(added.Value.Id,
            new UpdateKnowledgeDocumentRequest("House rules", KnowledgeSourceType.Upload, "en", "Opens at eight.", Guid.NewGuid())));
        Assert.Equal("Knowledge.FileNotChangeable", swapped.Error.Code);
    }

    /// <summary>A file that only claims to be a PDF fails the check, is deleted and cannot be added.</summary>
    [Theory]
    [InlineData("This is not a PDF.")]
    [InlineData("%PDF-1.7 and then nothing useful")]
    public async Task A_fake_pdf_is_refused(string content)
    {
        var manager = await SeedAsync(GymRoles.ManagerId);

        var asset = await UploadAsync(manager, System.Text.Encoding.ASCII.GetBytes(content));

        Assert.Equal(MediaStatus.Failed, asset.Status);
        Assert.Empty(_storage.Objects);
        Assert.Equal("Media.Rejected", (await AddAsync(manager, asset.Id)).Error.Code);
    }

    /// <summary>Over the size limit, or another type, is refused before anything is stored; so is an upload without knowledge.manage.</summary>
    [Fact]
    public async Task A_large_file_or_a_member_is_refused()
    {
        var validator = new CreateMediaUploadCommandValidator(Options.Create(new MediaOptions()));
        Assert.True(validator.Validate(Declare(10_485_760)).IsValid);
        Assert.False(validator.Validate(Declare(10_485_761)).IsValid);
        Assert.False(validator.Validate(Declare(100) with { MimeType = "image/png" }).IsValid);

        var member = await SeedAsync(GymRoles.MemberId);
        await using var ctx = As(member);
        var result = await UploadHandler(ctx).Handle(Declare(100), default);
        Assert.Equal("Media.DocumentNotAllowed", result.Error.Code);
    }

    /// <summary>No text, too many pages or too many characters leave a Failed document without partial text.</summary>
    [Theory]
    [InlineData("blank")]
    [InlineData("pages")]
    [InlineData("characters")]
    public async Task A_pdf_without_usable_text_is_Failed(string problem)
    {
        var manager = await SeedAsync(GymRoles.ManagerId);
        var content = problem switch
        {
            "blank" => Pdf(""),
            "pages" => Pdf(Sentence, Sentence),
            _ => Pdf([.. Enumerable.Repeat(new string('a', 2_000), 60)]),
        };
        var asset = await UploadAsync(manager, content);

        var added = await AddAsync(manager, asset.Id, maxPages: problem == "pages" ? 1 : 100);

        Assert.True(added.IsSuccess, added.Error.Code);
        Assert.Equal((KnowledgeDocumentStatus.Failed, (string?)null), (added.Value!.Status, added.Value.Content));
    }

    /// <summary>Another gym's file is 404, and a document is never a post image or a shop photo.</summary>
    [Fact]
    public async Task A_document_stays_in_its_gym_and_is_never_an_image()
    {
        var owner = await SeedAsync(GymRoles.ManagerId);
        var outsider = await SeedAsync(GymRoles.ManagerId);
        var asset = await UploadAsync(owner, Pdf(Sentence));

        Assert.Equal("Media.NotFound", (await AddAsync(outsider, asset.Id)).Error.Code);

        await using var ctx = As(owner);
        var post = await ctx.Sender.Send(new CreatePostCommand(new CreatePostRequest(
            Core.Application.Features.Social.Contracts.PostType.Post, "Rules", asset.Id)));
        Assert.Equal("Media.NotFound", post.Error.Code);
        Assert.Null(await ctx.Get<IShopRepository>().GetUsableImageAsync(asset.Id, default));
    }
}
