using FlipFlow.Application.Abstractions.Settings;
using FlipFlow.Application.Contracts.Settings;
using Microsoft.AspNetCore.Mvc;

namespace FlipFlow.Api.Controllers;

[ApiController]
[Route("api/settings")]
public sealed class SettingsController(ISettingsService settings) : ControllerBase
{
    [HttpGet]
    public Task<AppSettingsDto> Get(CancellationToken cancellationToken) =>
        settings.GetAsync(cancellationToken);

    [HttpPut]
    public Task<AppSettingsDto> Update([FromBody] AppSettingsDto request, CancellationToken cancellationToken) =>
        settings.UpdateAsync(request, cancellationToken);
}
