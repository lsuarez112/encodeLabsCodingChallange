using Microsoft.AspNetCore.Mvc;
using WCV.Models;
using WCV.Tenant;

namespace WCV.Controllers;

// Frontera HTTP: valida (vía [ApiController]), delega en los servicios y traduce
// las excepciones de dominio a códigos HTTP. No contiene lógica de negocio.
// Errores no previstos (p. ej. falla de firma) llegan al manejador global → 500.
[ApiController]
[Route("api/credentials")]
public class CredentialsController(AltaService altaService, ListadoService listadoService) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType<VerifiableCredential>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Crear(AltaSocioRequest request, CancellationToken ct)
    {
        try
        {
            var credential = await altaService.CrearAsync(request, ct);
            // 201 sin Location: no hay GET por id (fuera de alcance).
            return StatusCode(StatusCodes.Status201Created, credential);
        }
        catch (DniDuplicadoException)
        {
            return Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "DNI duplicado",
                detail: "Ya existe una credencial emitida para ese DNI.");
        }
    }

    [HttpGet]
    [ProducesResponseType<IReadOnlyList<VerifiableCredential>>(StatusCodes.Status200OK)]
    public async Task<IReadOnlyList<VerifiableCredential>> Listar(CancellationToken ct)
        => await listadoService.ListarAsync(ct);
}
