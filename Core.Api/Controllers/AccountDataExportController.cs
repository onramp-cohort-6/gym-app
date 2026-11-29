using System.Text.Json;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Core.Api.Common.Mapping;
using Core.Application.Features.Account.Queries.ExportMyData;

namespace Core.Api.Controllers;

[ApiController]
[Route("api/v1/account")]
[Authorize]
public sealed class AccountDataExportController(IMediator mediator) : ControllerBase
{
    [HttpGet("export")]
    public async Task<IActionResult> ExportMyData(CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new ExportMyDataQuery(), cancellationToken);
        if (!result.IsSuccess)
            return this.ToActionResult(result);

        var json = JsonSerializer.Serialize(result.Value, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            WriteIndented = true
        });

        return File(
            System.Text.Encoding.UTF8.GetBytes(json),
            "application/json",
            $"account-export-{DateTimeOffset.UtcNow:yyyyMMdd}.json");
    }
}
