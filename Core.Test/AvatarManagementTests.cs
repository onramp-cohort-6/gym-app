using Core.Application.Features.Profile.Commands.DeleteAvatar;
using Core.Application.Features.Profile.Commands.UploadAvatar;
using Core.Domain.Identity;
using Core.Test.Infrastructure;
using SkiaSharp;
using Xunit;

namespace Core.Test;

/// <summary>
/// Integration tests for avatar upload and delete.
///
/// Covers authentication, self-management, admin-managing-other-user, workspace scoping,
/// and idempotent delete. Image processing is exercised end-to-end via
/// <c>LocalFileStorageService</c> (writes to the OS temp directory).
/// </summary>
[Collection("Integration")]
public sealed class AvatarManagementTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    // ── UploadAvatar ──────────────────────────────────────────────────────────

    /// <summary>
    /// When an authenticated user submits a valid JPEG for their own profile,
    /// the handler should process the image through <c>ImageProcessor</c>,
    /// store it via <c>LocalFileStorageService</c>, and return a non-empty URL.
    /// This exercises the self-upload path where <c>caller.UserId == request.TargetUserId</c>,
    /// which bypasses the scope authorizer entirely.
    /// </summary>
    [Fact]
    public async Task User_can_upload_own_avatar()
    {
        var user = MakeUser(UserRoleId, null);
        await using var db = SeedDb();
        db.Users.Add(user);
        await db.SaveChangesAsync();

        await using var stream = JpegStream();
        await using var ctx = As(user.Id, user.Email);
        var result = await ctx.Sender.Send(new UploadAvatarCommand(user.Id, stream, "image/jpeg", stream.Length));

        Assert.True(result.IsSuccess, $"Expected success but got: {result.Error.Message}");
        Assert.NotEmpty(result.Value!);
    }

    /// <summary>
    /// After a successful upload the handler must call <c>SaveChangesAsync</c> with the new
    /// URL written to <c>User.ProfilePicUrl</c>. This test reads the entity back from the database
    /// after the command completes to confirm persistence, not just the in-memory return value.
    /// </summary>
    [Fact]
    public async Task Upload_avatar_stores_url_on_user()
    {
        var user = MakeUser(UserRoleId, null);
        await using var db = SeedDb();
        db.Users.Add(user);
        await db.SaveChangesAsync();

        await using var stream = JpegStream();
        await using var ctx = As(user.Id, user.Email);
        await ctx.Sender.Send(new UploadAvatarCommand(user.Id, stream, "image/jpeg", stream.Length));

        await using var verify = SeedDb();
        var stored = await verify.Users.FindAsync(user.Id);
        Assert.NotNull(stored!.ProfilePicUrl);
    }

    /// <summary>
    /// An unauthenticated request has no <c>UserId</c> in <c>ICurrentUserService</c>, so
    /// <c>CallerContextService.GetAsync</c> throws <c>UnauthorizedAccessException</c>.
    /// The handler catches this and returns <c>Auth.Unauthorized</c> before touching the database.
    /// </summary>
    [Fact]
    public async Task Upload_avatar_unauthenticated_returns_unauthorized()
    {
        await using var stream = JpegStream();
        await using var ctx = AsAnon();
        var result = await ctx.Sender.Send(
            new UploadAvatarCommand(Guid.NewGuid(), stream, "image/jpeg", stream.Length));

        Assert.False(result.IsSuccess);
        Assert.Equal("Auth.Unauthorized", result.Error.Code);
    }

    /// <summary>
    /// An admin can manage users in their own workspace, including uploading avatars on their behalf.
    /// This exercises the cross-user upload path (<c>caller.UserId != request.TargetUserId</c>)
    /// where <c>IUserScopeAuthorizer.EnsureCanManageUserAsync</c> confirms the target is in scope.
    /// </summary>
    [Fact]
    public async Task PlatformAdmin_can_upload_avatar_for_user_in_own_workspace()
    {
        var workspace = new Workspace { Id = Guid.NewGuid(), Name = $"T-{Uid()}" };
        var admin  = MakeUser(SuperAdminRoleId, workspace.Id);
        var target = MakeUser(UserRoleId,  workspace.Id);

        await using var db = SeedDb();
        db.Workspaces.Add(workspace);
        db.Users.AddRange(admin, target);
        await db.SaveChangesAsync();

        await using var stream = JpegStream();
        await using var ctx = As(admin.Id, admin.Email);
        var result = await ctx.Sender.Send(
            new UploadAvatarCommand(target.Id, stream, "image/jpeg", stream.Length));

        Assert.True(result.IsSuccess, $"Expected success but got: {result.Error.Message}");
    }

    /// <summary>
    /// Post-A3, managing another user's avatar is platform-admin only — a workspace Admin
    /// uploading an avatar for even a member of their own workspace gets
    /// <c>Users.PlatformAdminOnly</c>.
    /// </summary>
    [Fact]
    public async Task Admin_upload_avatar_for_member_returns_platform_admin_only()
    {
        var workspace = new Workspace { Id = Guid.NewGuid(), Name = $"T-{Uid()}" };
        var admin  = MakeUser(AdminRoleId, workspace.Id);
        var target = MakeUser(UserRoleId,  workspace.Id);

        await using var db = SeedDb();
        db.Workspaces.Add(workspace);
        db.Users.AddRange(admin, target);
        await db.SaveChangesAsync();

        await using var stream = JpegStream();
        await using var ctx = As(admin.Id, admin.Email);
        var result = await ctx.Sender.Send(
            new UploadAvatarCommand(target.Id, stream, "image/jpeg", stream.Length));

        Assert.False(result.IsSuccess);
        Assert.Equal("Users.PlatformAdminOnly", result.Error.Code);
    }

    /// <summary>
    /// A stream of all-zero bytes has no valid image magic header for any format.
    /// <c>ImageProcessor.ProcessAvatarAsync</c> returns a failed <c>Result</c> with
    /// <c>Avatar.InvalidImage</c>, preventing corrupt data from reaching file storage.
    /// </summary>
    [Fact]
    public async Task Upload_invalid_image_returns_avatar_validation_error()
    {
        var user = MakeUser(UserRoleId, null);
        await using var db = SeedDb();
        db.Users.Add(user);
        await db.SaveChangesAsync();

        var fake = new MemoryStream(new byte[200]);
        await using var ctx = As(user.Id, user.Email);
        var result = await ctx.Sender.Send(
            new UploadAvatarCommand(user.Id, fake, "image/jpeg", fake.Length));

        Assert.False(result.IsSuccess);
        Assert.Equal("Avatar.InvalidImage", result.Error.Code);
    }

    /// <summary>
    /// <c>UploadAvatarCommandValidator</c> enforces file length constraints before the handler
    /// is invoked. A <c>FileLength</c> of 0 fails the <c>GreaterThan(0)</c> rule; a length of
    /// 6 MB exceeds the configured 5 MB <c>MaxFileSizeBytes</c> limit. Both must produce a
    /// <c>Validation.Failed</c> error with the field error keyed on <c>FileLength</c>.
    /// </summary>
    [Theory]
    [InlineData(0,         "FileLength")]
    [InlineData(6_000_000, "FileLength")]
    public async Task Upload_with_invalid_file_length_returns_validation_error(
        long fileLength, string expectedField)
    {
        await using var stream = JpegStream();
        await using var ctx = As(Guid.NewGuid(), "any@test.local");
        var result = await ctx.Sender.Send(
            new UploadAvatarCommand(Guid.NewGuid(), stream, "image/jpeg", fileLength));

        Assert.False(result.IsSuccess);
        Assert.Equal("Validation.Failed", result.Error.Code);
        Assert.True(result.Error.FieldErrors!.ContainsKey(expectedField));
    }

    /// <summary>
    /// The validator's <c>Must(ct => policy.AllowedMimeTypes.Contains(ct))</c> rule rejects any
    /// content type not in the configured allow-list (image/jpeg, image/png, image/webp, image/gif).
    /// An empty string, <c>text/plain</c>, and <c>application/pdf</c> must all fail at validation
    /// with a field error on <c>ContentType</c>, never reaching the image processor.
    /// </summary>
    [Theory]
    [InlineData("")]
    [InlineData("text/plain")]
    [InlineData("application/pdf")]
    public async Task Upload_with_disallowed_content_type_returns_validation_error(string contentType)
    {
        await using var stream = JpegStream();
        await using var ctx = As(Guid.NewGuid(), "any@test.local");
        var result = await ctx.Sender.Send(
            new UploadAvatarCommand(Guid.NewGuid(), stream, contentType, stream.Length));

        Assert.False(result.IsSuccess);
        Assert.Equal("Validation.Failed", result.Error.Code);
        Assert.True(result.Error.FieldErrors!.ContainsKey("ContentType"));
    }

    // ── DeleteAvatar ──────────────────────────────────────────────────────────

    /// <summary>
    /// When a user deletes their own avatar, the handler should call
    /// <c>IFileStorageService.DeleteAsync</c> for the old file and then set
    /// <c>User.ProfilePicUrl = null</c> before saving. The test verifies both the
    /// success result and that the database field is cleared.
    /// </summary>
    [Fact]
    public async Task User_can_delete_own_avatar()
    {
        var user = MakeUser(UserRoleId, null, avatarUrl: "/uploads/avatars/existing.webp");
        await using var db = SeedDb();
        db.Users.Add(user);
        await db.SaveChangesAsync();

        await using var ctx = As(user.Id, user.Email);
        var result = await ctx.Sender.Send(new DeleteAvatarCommand(user.Id));

        Assert.True(result.IsSuccess, $"Expected success but got: {result.Error.Message}");

        await using var verify = SeedDb();
        var stored = await verify.Users.FindAsync(user.Id);
        Assert.Null(stored!.ProfilePicUrl);
    }

    /// <summary>
    /// Without authentication, <c>CallerContextService.GetAsync</c> throws
    /// <c>UnauthorizedAccessException</c> and the handler returns <c>Auth.Unauthorized</c>.
    /// Mirrors the upload unauthorized test to confirm both paths protect against anonymous use.
    /// </summary>
    [Fact]
    public async Task Delete_avatar_unauthenticated_returns_unauthorized()
    {
        await using var ctx = AsAnon();
        var result = await ctx.Sender.Send(new DeleteAvatarCommand(Guid.NewGuid()));

        Assert.False(result.IsSuccess);
        Assert.Equal("Auth.Unauthorized", result.Error.Code);
    }

    /// <summary>
    /// If the user's <c>AvatarUrl</c> is already <c>null</c>, the handler returns
    /// <c>Result.Success()</c> immediately without attempting any file deletion.
    /// This ensures delete is idempotent — calling it multiple times is safe.
    /// </summary>
    [Fact]
    public async Task Delete_avatar_when_none_set_still_returns_success()
    {
        var user = MakeUser(UserRoleId, null, avatarUrl: null);
        await using var db = SeedDb();
        db.Users.Add(user);
        await db.SaveChangesAsync();

        await using var ctx = As(user.Id, user.Email);
        var result = await ctx.Sender.Send(new DeleteAvatarCommand(user.Id));

        Assert.True(result.IsSuccess);
    }

    /// <summary>
    /// An admin can delete the avatar of a user within their own workspace.
    /// Exercises the cross-user delete path where <c>IUserScopeAuthorizer</c>
    /// confirms the target is within the caller's workspace scope before proceeding.
    /// </summary>
    [Fact]
    public async Task PlatformAdmin_can_delete_avatar_for_user_in_own_workspace()
    {
        var workspace = new Workspace { Id = Guid.NewGuid(), Name = $"T-{Uid()}" };
        var admin  = MakeUser(SuperAdminRoleId, workspace.Id);
        var target = MakeUser(UserRoleId,  workspace.Id, avatarUrl: "/uploads/avatars/old.webp");

        await using var db = SeedDb();
        db.Workspaces.Add(workspace);
        db.Users.AddRange(admin, target);
        await db.SaveChangesAsync();

        await using var ctx = As(admin.Id, admin.Email);
        var result = await ctx.Sender.Send(new DeleteAvatarCommand(target.Id));

        Assert.True(result.IsSuccess, $"Expected success but got: {result.Error.Message}");
    }

    /// <summary>
    /// Post-A3, deleting another user's avatar is platform-admin only — a workspace Admin
    /// deleting a member's avatar gets <c>Users.PlatformAdminOnly</c>.
    /// </summary>
    [Fact]
    public async Task Admin_delete_avatar_for_member_returns_platform_admin_only()
    {
        var workspace = new Workspace { Id = Guid.NewGuid(), Name = $"T-{Uid()}" };
        var admin  = MakeUser(AdminRoleId, workspace.Id);
        var target = MakeUser(UserRoleId,  workspace.Id, avatarUrl: "/uploads/avatars/old.webp");

        await using var db = SeedDb();
        db.Workspaces.Add(workspace);
        db.Users.AddRange(admin, target);
        await db.SaveChangesAsync();

        await using var ctx = As(admin.Id, admin.Email);
        var result = await ctx.Sender.Send(new DeleteAvatarCommand(target.Id));

        Assert.False(result.IsSuccess);
        Assert.Equal("Users.PlatformAdminOnly", result.Error.Code);
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private static User MakeUser(Guid roleId, Guid? workspaceId, string? avatarUrl = null)
    {
        var id = Guid.NewGuid();
        return new User
        {
            Id          = id,
            Email       = $"u-{Guid.NewGuid():N}@test.local",
            FirstName   = "Test",
            PasswordHash = "x",
            IsPlatformAdmin = roleId == SuperAdminRoleId,
            LastWorkspaceId = workspaceId,
            IsActive    = true,
            ProfilePicUrl = avatarUrl,
            Mfa         = new MfaSettings { UserId = id },
            Notifications = new NotificationSettings { UserId = id }
        };
    }

    private static MemoryStream JpegStream()
    {
        using var bitmap = new SKBitmap(10, 10);
        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(SKEncodedImageFormat.Jpeg, 90);

        var ms = new MemoryStream();
        data.SaveTo(ms);
        ms.Position = 0;
        return ms;
    }
}
