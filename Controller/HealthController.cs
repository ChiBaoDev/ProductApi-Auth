using Microsoft.AspNetCore.Mvc;

namespace BasicAPI.Controllers;

[ApiController]
[Route("api/[controller]")]
public class HealthController : ControllerBase
{
    [HttpGet]
    public IActionResult Get()
    {
        return Ok(new
        {
            Status = "Success",
            Message = "API is running"
        });
    }
}