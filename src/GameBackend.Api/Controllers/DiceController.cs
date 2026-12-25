using Microsoft.AspNetCore.Mvc;

namespace GameBackend.Api.Controllers;

public record RollResult(int Value);

[ApiController]
[Route("api/dice")]
public class DiceController : ControllerBase
{
    [HttpPost("roll")]
    public RollResult Roll()
    {
        int value = Random.Shared.Next(1, 7);
        return new RollResult(value);
    }
}
