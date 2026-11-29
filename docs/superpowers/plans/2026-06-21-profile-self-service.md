# Profile Self-Service Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Allow any authenticated user to change their own password, and allow only SuperAdmin users to change their own email address.

**Architecture:** Two new CQRS command pairs under `Features/Profile/Commands/`, two new endpoints on `UsersController` (`POST /api/v1/users/me/change-password`, `PUT /api/v1/users/me/email`). `ChangeEmail` enforces SuperAdmin-only by checking `caller.RoleLevel == 0`. Bruno and Postman collections updated in the final task.

**Tech Stack:** .NET 10, MediatR, FluentValidation, EF Core, existing `IPasswordHasher`, existing `ICallerContextService`, existing `IUserRepository`, existing `IActivityLogService`.

## Global Constraints
- Never throw across layer boundaries — return `Result.Failure`
- Never read claims directly in handlers — use `ICallerContextService.GetAsync()`
- `AuditableEntity` fields (`CreatedAt/By`, `UpdatedAt/By`) are set by `AuditableEntityInterceptor` — never set manually
- SuperAdmin role level = `0` — checked via `caller.RoleLevel == 0`
- Register nothing in `Program.cs` — use `AddApplication()` or `AddInfrastructure()`
- `IUserRepository.SaveChangesAsync` persists EF-tracked changes — just mutate the entity and call it

---

## File Map

| Action | Path |
|--------|------|
| Create | `Core.Application/Features/Profile/Commands/ChangePassword/ChangePasswordCommand.cs` |
| Create | `Core.Application/Features/Profile/Commands/ChangePassword/ChangePasswordCommandHandler.cs` |
| Create | `Core.Application/Features/Profile/Commands/ChangePassword/ChangePasswordCommandValidator.cs` |
| Create | `Core.Application/Features/Profile/Commands/ChangeEmail/ChangeEmailCommand.cs` |
| Create | `Core.Application/Features/Profile/Commands/ChangeEmail/ChangeEmailCommandHandler.cs` |
| Create | `Core.Application/Features/Profile/Commands/ChangeEmail/ChangeEmailCommandValidator.cs` |
| Modify | `Core.Api/Controllers/UsersController.cs` |
| Create | `bruno/users/change-password.bru` |
| Create | `bruno/users/change-email.bru` |
| Modify | `postman/collection.json` — add two requests to Users folder |

---

## Task 1: ChangePassword Command

**Files:**
- Create: `Core.Application/Features/Profile/Commands/ChangePassword/ChangePasswordCommand.cs`
- Create: `Core.Application/Features/Profile/Commands/ChangePassword/ChangePasswordCommandHandler.cs`
- Create: `Core.Application/Features/Profile/Commands/ChangePassword/ChangePasswordCommandValidator.cs`
- Modify: `Core.Api/Controllers/UsersController.cs`

**Interfaces:**
- Consumes: `ICallerContextService`, `IUserRepository`, `IPasswordHasher`, `IActivityLogService`
- Produces: `POST /api/v1/users/me/change-password` → `Result`

- [ ] **Step 1: Create the command record**

```csharp
// Core.Application/Features/Profile/Commands/ChangePassword/ChangePasswordCommand.cs
using Core.Application.Common.Cqrs;

namespace Core.Application.Features.Profile.Commands.ChangePassword;

public sealed record ChangePasswordCommand(
    string CurrentPassword,
    string NewPassword) : ICommand;
```

- [ ] **Step 2: Create the validator**

```csharp
// Core.Application/Features/Profile/Commands/ChangePassword/ChangePasswordCommandValidator.cs
using FluentValidation;
using Microsoft.Extensions.Options;
using Core.Application.Common.Options;

namespace Core.Application.Features.Profile.Commands.ChangePassword;

public sealed class ChangePasswordCommandValidator : AbstractValidator<ChangePasswordCommand>
{
    public ChangePasswordCommandValidator(IOptions<PasswordPolicyOptions> passwordPolicy)
    {
        var policy = passwordPolicy.Value;

        RuleFor(x => x.CurrentPassword).NotEmpty().WithMessage("Current password is required");

        RuleFor(x => x.NewPassword)
            .NotEmpty().WithMessage("New password is required")
            .MinimumLength(policy.MinLength)
            .WithMessage($"Password must be at least {policy.MinLength} characters");

        if (policy.RequireUppercase)
            RuleFor(x => x.NewPassword).Matches("[A-Z]").WithMessage("Password must contain at least one uppercase letter");

        if (policy.RequireLowercase)
            RuleFor(x => x.NewPassword).Matches("[a-z]").WithMessage("Password must contain at least one lowercase letter");

        if (policy.RequireDigit)
            RuleFor(x => x.NewPassword).Matches("[0-9]").WithMessage("Password must contain at least one digit");

        if (policy.RequireSpecialChar)
            RuleFor(x => x.NewPassword).Matches(@"[^a-zA-Z0-9]").WithMessage("Password must contain at least one special character");
    }
}
```

- [ ] **Step 3: Create the handler**

```csharp
// Core.Application/Features/Profile/Commands/ChangePassword/ChangePasswordCommandHandler.cs
using MediatR;
using Microsoft.Extensions.Logging;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;

namespace Core.Application.Features.Profile.Commands.ChangePassword;

public sealed class ChangePasswordCommandHandler(
    ICallerContextService callerContext,
    IUserRepository userRepository,
    IPasswordHasher passwordHasher,
    IActivityLogService activityLog,
    ILogger<ChangePasswordCommandHandler> logger) : IRequestHandler<ChangePasswordCommand, Result>
{
    public async Task<Result> Handle(ChangePasswordCommand request, CancellationToken cancellationToken)
    {
        var caller = await callerContext.GetAsync(cancellationToken);

        var user = await userRepository.GetByIdAsync(caller.UserId, cancellationToken);
        if (user is null)
            return Result.Failure(Error.NotFound("User.NotFound", "User not found."));

        if (!passwordHasher.VerifyPassword(request.CurrentPassword, user.PasswordHash))
        {
            logger.LogWarning("ChangePassword failed for UserId={UserId} — wrong current password", caller.UserId);
            return Result.Failure(Error.Unauthorized("Auth.InvalidCredentials", "Current password is incorrect."));
        }

        user.PasswordHash = passwordHasher.HashPassword(request.NewPassword);
        await userRepository.SaveChangesAsync(cancellationToken);

        await activityLog.LogAsync(
            userId: caller.UserId,
            tenantId: caller.TenantId,
            entityType: "User",
            entityId: caller.UserId,
            action: "PasswordChanged",
            cancellationToken: cancellationToken);

        logger.LogInformation("Password changed for UserId={UserId}", caller.UserId);
        return Result.Success();
    }
}
```

- [ ] **Step 4: Add endpoint to UsersController**

Add inside `UsersController` class, after the `ResetPassword` action:

```csharp
[HttpPost("me/change-password")]
public async Task<IActionResult> ChangePassword(ChangePasswordCommand command, CancellationToken cancellationToken)
{
    var result = await _mediator.Send(command, cancellationToken);
    return this.ToActionResult(result);
}
```

Add the using at the top of the file:
```csharp
using Core.Application.Features.Profile.Commands.ChangePassword;
```

- [ ] **Step 5: Build and verify no compile errors**

```bash
dotnet build
```

Expected: Build succeeded, 0 errors.

- [ ] **Step 6: Manual smoke test**

Start the API (`dotnet run --project Core.Api`), login as the seeded SuperAdmin, then call:
```
POST /api/v1/users/me/change-password
{ "currentPassword": "Admin@1234", "newPassword": "Admin@5678" }
```
Expected: 200. Login with `Admin@5678` → 200 with token. Login with `Admin@1234` → 401.

- [ ] **Step 7: Commit**

```bash
git add Core.Application/Features/Profile/Commands/ChangePassword/ Core.Api/Controllers/UsersController.cs
git commit -m "feat: add change-password endpoint for authenticated users"
```

---

## Task 2: ChangeEmail Command (SuperAdmin Only)

**Files:**
- Create: `Core.Application/Features/Profile/Commands/ChangeEmail/ChangeEmailCommand.cs`
- Create: `Core.Application/Features/Profile/Commands/ChangeEmail/ChangeEmailCommandHandler.cs`
- Create: `Core.Application/Features/Profile/Commands/ChangeEmail/ChangeEmailCommandValidator.cs`
- Modify: `Core.Api/Controllers/UsersController.cs`

**Interfaces:**
- Consumes: `ICallerContextService`, `IUserRepository`, `IPasswordHasher`, `IActivityLogService`
- Produces: `PUT /api/v1/users/me/email` → `Result`

- [ ] **Step 1: Create the command record**

```csharp
// Core.Application/Features/Profile/Commands/ChangeEmail/ChangeEmailCommand.cs
using Core.Application.Common.Cqrs;

namespace Core.Application.Features.Profile.Commands.ChangeEmail;

public sealed record ChangeEmailCommand(
    string NewEmail,
    string Password) : ICommand;
```

- [ ] **Step 2: Create the validator**

```csharp
// Core.Application/Features/Profile/Commands/ChangeEmail/ChangeEmailCommandValidator.cs
using FluentValidation;

namespace Core.Application.Features.Profile.Commands.ChangeEmail;

public sealed class ChangeEmailCommandValidator : AbstractValidator<ChangeEmailCommand>
{
    public ChangeEmailCommandValidator()
    {
        RuleFor(x => x.NewEmail)
            .NotEmpty().WithMessage("New email is required")
            .EmailAddress().WithMessage("A valid email is required");

        RuleFor(x => x.Password)
            .NotEmpty().WithMessage("Password is required to confirm email change");
    }
}
```

- [ ] **Step 3: Create the handler**

```csharp
// Core.Application/Features/Profile/Commands/ChangeEmail/ChangeEmailCommandHandler.cs
using MediatR;
using Microsoft.Extensions.Logging;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;

namespace Core.Application.Features.Profile.Commands.ChangeEmail;

public sealed class ChangeEmailCommandHandler(
    ICallerContextService callerContext,
    IUserRepository userRepository,
    IPasswordHasher passwordHasher,
    IActivityLogService activityLog,
    ILogger<ChangeEmailCommandHandler> logger) : IRequestHandler<ChangeEmailCommand, Result>
{
    public async Task<Result> Handle(ChangeEmailCommand request, CancellationToken cancellationToken)
    {
        var caller = await callerContext.GetAsync(cancellationToken);

        if (caller.RoleLevel != 0)
        {
            logger.LogWarning("ChangeEmail denied for UserId={UserId} — caller is not SuperAdmin", caller.UserId);
            return Result.Failure(Error.Forbidden("Auth.Forbidden", "Only SuperAdmin can change their email."));
        }

        var user = await userRepository.GetByIdAsync(caller.UserId, cancellationToken);
        if (user is null)
            return Result.Failure(Error.NotFound("User.NotFound", "User not found."));

        if (!passwordHasher.VerifyPassword(request.Password, user.PasswordHash))
        {
            logger.LogWarning("ChangeEmail failed for UserId={UserId} — wrong password", caller.UserId);
            return Result.Failure(Error.Unauthorized("Auth.InvalidCredentials", "Password is incorrect."));
        }

        if (await userRepository.ExistsByEmailAsync(request.NewEmail, cancellationToken))
            return Result.Failure(Error.Conflict("User.EmailTaken", "This email is already in use."));

        var oldEmail = user.Email;
        user.Email = request.NewEmail;
        await userRepository.SaveChangesAsync(cancellationToken);

        await activityLog.LogAsync(
            userId: caller.UserId,
            tenantId: caller.TenantId,
            entityType: "User",
            entityId: caller.UserId,
            action: "EmailChanged",
            metadata: System.Text.Json.JsonSerializer.Serialize(new { oldEmail, newEmail = request.NewEmail }),
            cancellationToken: cancellationToken);

        logger.LogInformation("Email changed for UserId={UserId} from {OldEmail} to {NewEmail}", caller.UserId, oldEmail, request.NewEmail);
        return Result.Success();
    }
}
```

- [ ] **Step 4: Add endpoint to UsersController**

Add after the `ChangePassword` action:

```csharp
[HttpPut("me/email")]
public async Task<IActionResult> ChangeEmail(ChangeEmailCommand command, CancellationToken cancellationToken)
{
    var result = await _mediator.Send(command, cancellationToken);
    return this.ToActionResult(result);
}
```

Add using:
```csharp
using Core.Application.Features.Profile.Commands.ChangeEmail;
```

- [ ] **Step 5: Build and verify**

```bash
dotnet build
```

Expected: Build succeeded, 0 errors.

- [ ] **Step 6: Manual smoke test**

Login as SuperAdmin, then call:
```
PUT /api/v1/users/me/email
{ "newEmail": "superadmin@mycompany.com", "password": "Admin@1234" }
```
Expected: 200. Login with `superadmin@mycompany.com` → 200 with token. Login with `admin@example.com` → 401.

As a non-SuperAdmin user, call the same endpoint → Expected: 403.

- [ ] **Step 7: Commit**

```bash
git add Core.Application/Features/Profile/Commands/ChangeEmail/ Core.Api/Controllers/UsersController.cs
git commit -m "feat: add change-email endpoint restricted to SuperAdmin"
```

---

## Task 3: Update Bruno and Postman Collections

**Files:**
- Create: `bruno/users/change-password.bru`
- Create: `bruno/users/change-email.bru`
- Modify: `postman/collection.json`

- [ ] **Step 1: Create Bruno change-password request**

```
# bruno/users/change-password.bru
meta {
  name: Change My Password
  type: http
  seq: 6
}

post {
  url: {{baseUrl}}/api/v1/users/me/change-password
  body: json
  auth: bearer
}

auth:bearer {
  token: {{accessToken}}
}

body:json {
  {
    "currentPassword": "Admin@1234",
    "newPassword": "Admin@5678"
  }
}
```

- [ ] **Step 2: Create Bruno change-email request**

```
# bruno/users/change-email.bru
meta {
  name: Change My Email
  type: http
  seq: 7
}

put {
  url: {{baseUrl}}/api/v1/users/me/email
  body: json
  auth: bearer
}

auth:bearer {
  token: {{accessToken}}
}

body:json {
  {
    "newEmail": "superadmin@mycompany.com",
    "password": "Admin@1234"
  }
}
```

- [ ] **Step 3: Add both requests to the Postman Users folder**

In `postman/collection.json`, inside the `"Users"` folder `"item"` array, append after `Reset Password`:

```json
{
  "name": "Change My Password",
  "request": {
    "method": "POST",
    "header": [{ "key": "Content-Type", "value": "application/json" }],
    "url": {
      "raw": "{{baseUrl}}/api/v1/users/me/change-password",
      "host": ["{{baseUrl}}"],
      "path": ["api", "v1", "users", "me", "change-password"],
      "query": []
    },
    "body": {
      "mode": "raw",
      "raw": "{\n  \"currentPassword\": \"Admin@1234\",\n  \"newPassword\": \"Admin@5678\"\n}",
      "options": { "raw": { "language": "json" } }
    },
    "description": "Requires authentication. Any user can change their own password."
  }
},
{
  "name": "Change My Email",
  "request": {
    "method": "PUT",
    "header": [{ "key": "Content-Type", "value": "application/json" }],
    "url": {
      "raw": "{{baseUrl}}/api/v1/users/me/email",
      "host": ["{{baseUrl}}"],
      "path": ["api", "v1", "users", "me", "email"],
      "query": []
    },
    "body": {
      "mode": "raw",
      "raw": "{\n  \"newEmail\": \"superadmin@mycompany.com\",\n  \"password\": \"Admin@1234\"\n}",
      "options": { "raw": { "language": "json" } }
    },
    "description": "Requires SuperAdmin role. Confirms with current password."
  }
}
```

- [ ] **Step 4: Commit**

```bash
git add bruno/users/change-password.bru bruno/users/change-email.bru postman/collection.json
git commit -m "chore: update Bruno and Postman collections with profile self-service endpoints"
```
