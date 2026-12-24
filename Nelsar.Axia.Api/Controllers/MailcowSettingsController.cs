using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Nelsar.Axia.Contracts.Common;
using Nelsar.Axia.Contracts.Modules;
using Nelsar.Axia.Contracts.Requests;
using Nelsar.Axia.Domain.Authorization;

namespace Nelsar.Axia.Api.Controllers;

[ApiController]
[Route("api/v1/mailcow/settings")]
[Authorize(Policy = Permissions.MailcowManage)]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
[ProducesResponseType(StatusCodes.Status403Forbidden)]
public class MailcowSettingsController : ControllerBase
{
    private readonly IMailcowSettingsModule _mailcow;

    public MailcowSettingsController(IMailcowSettingsModule mailcow)
    {
        _mailcow = mailcow;
    }

    [HttpGet]
    [ProducesResponseType(typeof(MailcowSettingsDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> Get()
    {
        return Ok(await _mailcow.GetAsync());
    }

    [HttpPut]
    [ProducesResponseType(typeof(MailcowSettingsDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Update([FromBody] MailcowSettingsUpdateRequest request)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);

        return Ok(await _mailcow.UpdateAsync(request));
    }

    /// <summary>
    /// Calls Mailcow with the given or stored settings. Does not save. A failed probe is still
    /// 200, with <c>success: false</c> and a reason the settings page can show.
    /// </summary>
    [HttpPost("test")]
    [ProducesResponseType(typeof(MailcowConnectionTestDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Test([FromBody] MailcowConnectionTestRequest? request)
    {
        request ??= new MailcowConnectionTestRequest();
        if (!ModelState.IsValid) return BadRequest(ModelState);

        return Ok(await _mailcow.TestAsync(request));
    }
}
