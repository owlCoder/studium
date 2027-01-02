using Domain.Results;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers;

public abstract class GroupControllerBase : ControllerBase
{
    /// <summary>Greška pravila grupe → HTTP odgovor (400/403/404/409), bez izuzetaka.</summary>
    protected IActionResult Failure(Error error)
    {
        var status = GroupHttp.StatusOf(error);

        if (status == StatusCodes.Status403Forbidden)
        {
            return StatusCode(status);
        }

        return StatusCode(status, error.Message);
    }
}
