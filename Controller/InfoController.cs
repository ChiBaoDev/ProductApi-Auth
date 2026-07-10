using Microsoft.AspNetCore.Mvc;

namespace BasicAPI.Controllers;

[ApiController]
[Route("api/[controller]")]
public class InfoController : ControllerBase
{
    [HttpGet]
    public IActionResult Get()
    {
        return Ok(new
        {
            Project = "BasicAPI",
            Version = "1.0.0",
            Framework = ".NET 9",
            Author = "Nguyen Chi Bao",
            ServerTime = DateTime.Now
        });
    }
}