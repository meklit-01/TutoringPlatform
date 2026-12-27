using Microsoft.AspNetCore.Mvc;

namespace TutoringApi.Controllers;

/// <summary>Shared setup: the "api/..." route and one error format.</summary>
[ApiController]
[Route("api/[controller]")]
public abstract class ApiControllerBase : ControllerBase
{
    protected IActionResult Fail(string message) => BadRequest(new { error = message });
    protected IActionResult Clash(string message) => Conflict(new { error = message });
}
