using EcoTransform.Fase1.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EcoTransform.Fase1.Api.Controllers;

[ApiController]
[Route("api/perfiles")]
[Authorize]
public class PerfilesController : ControllerBase
{
    [HttpGet]
    public ActionResult<List<Perfil>> Listar()
    {
        return Ok(CatalogoPerfiles.Todos);
    }
}
