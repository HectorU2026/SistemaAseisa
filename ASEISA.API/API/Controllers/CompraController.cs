using System.Security.Claims;
using Abstracciones.Interfaces.Flujo;
using Abstracciones.Modelos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Data.SqlClient;

namespace API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    [FiltroErroresCompra]

    public class CompraController : ControllerBase
    {
        private readonly ICompraFlujo _compraFlujo;


        public CompraController(ICompraFlujo compraFlujo)
        {
            _compraFlujo = compraFlujo;

        }

        #region "Operaciones"

        [HttpPost]
        public async Task<IActionResult> Agregar([FromBody] CompraRequest compra)
        {
            var contexto = ObtenerContextoUsuario();
            if (contexto == null)
                return Forbid();

            var (idEmpresa, idUsuario) = contexto.Value;
            var resultado = await _compraFlujo.Agregar(idEmpresa, idUsuario, compra);

            return CreatedAtAction(nameof(ObtenerDetalle),
                new { idCompra = resultado.IdCompra }, resultado);
        }

        [HttpPut("{idCompra:int}")]
        public async Task<IActionResult> Editar(
            [FromRoute] int idCompra, [FromBody] CompraRequest compra)
        {
            var contexto = ObtenerContextoUsuario();
            if (contexto == null)
                return Forbid();

            var (idEmpresa, idUsuario) = contexto.Value;
            var resultado = await _compraFlujo.Editar(idEmpresa, idUsuario, idCompra, compra);

            return Ok(resultado);
        }

        [HttpGet]
        public async Task<IActionResult> Obtener([FromQuery] CompraFiltro filtro)
        {
            var contexto = ObtenerContextoUsuario();
            if (contexto == null)
                return Forbid();

            var (idEmpresa, idUsuario) = contexto.Value;
            var resultado = await _compraFlujo.Obtener(idEmpresa, idUsuario, filtro);

            return Ok(resultado);
        }

        [HttpGet("{idCompra:int}")]
        public async Task<IActionResult> ObtenerDetalle([FromRoute] int idCompra)
        {
            var contexto = ObtenerContextoUsuario();
            if (contexto == null)
                return Forbid();

            var (idEmpresa, idUsuario) = contexto.Value;
            var resultado = await _compraFlujo.Obtener(idEmpresa, idUsuario, idCompra);

            if (resultado == null)
                return NotFound("La compra no existe");

            return Ok(resultado);
        }

        [HttpGet("catalogos")]
        public async Task<IActionResult> ObtenerCatalogos()
        {
            var contexto = ObtenerContextoUsuario();
            if (contexto == null)
                return Forbid();

            var (idEmpresa, idUsuario) = contexto.Value;
            var resultado = await _compraFlujo.ObtenerCatalogos(idEmpresa, idUsuario);
            if(!ASEISA.Autorizacion.PermisosSistema.Tiene(User,"compras.gestionar"))resultado.Productos=[];

            return Ok(resultado);
        }

        [HttpPut("{idCompra:int}/anular")]
        [Authorize(Roles = "Administrador,Contador")]
        public async Task<IActionResult> Anular([FromRoute] int idCompra)
        {
            var contexto = ObtenerContextoUsuario();
            if (contexto == null)
                return Forbid();

            var (idEmpresa, idUsuario) = contexto.Value;
            var resultado = await _compraFlujo.Anular(idEmpresa, idUsuario, idCompra);

            return Ok(resultado);
        }

        [HttpPut("{idCompra:int}/estado")]
        public async Task<IActionResult> CambiarEstado(int idCompra, CompraCambioEstadoRequest datos)
        {
            var contexto = ObtenerContextoUsuario();
            if(contexto==null)return Forbid();
            return Ok(await _compraFlujo.CambiarEstado(contexto.Value.IdEmpresa,contexto.Value.IdUsuario,idCompra,datos));
        }

        [HttpPost("FacturarOrdenCompra")]
        [Authorize(Roles = "Administrador,Contador,Comprador")]
        public async Task<IActionResult> FacturarOrdenCompra([FromBody] ComprasFacturarRequest compra)
        {
            var contexto = ObtenerContextoUsuario();
            if (contexto == null)
                return Forbid();

            var (idEmpresa, idUsuario) = contexto.Value;

            compra ??= new ComprasFacturarRequest();
            var orden = await _compraFlujo.Obtener(idEmpresa,idUsuario,compra.IdOrdenCompra);
            if(orden==null)return NotFound("La compra no existe en esta empresa.");
            compra.IdProveedor = orden.IdProveedor;
            compra.IdTerminoPago = orden.IdTerminoPago ?? 0;
            compra.IdEmpresa = idEmpresa;
            compra.IdUsuario = idUsuario;

            var resultado = await _compraFlujo.FacturarOrdenCompra(compra);
            return Ok(resultado);
        }

        #endregion

        #region "Helpers"

        private (int IdEmpresa, int IdUsuario)? ObtenerContextoUsuario()
        {
            if (User.IsInRole("Superadministrador") || !User.Claims.Any(c => c.Type == ClaimTypes.Role && c.Value != "Cliente")) return null;
            if (!int.TryParse(User.FindFirst("Empresa")?.Value, out var empresaAutorizada) || empresaAutorizada <= 0) return null;
            var valor = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (!int.TryParse(valor, out var idUsuario) || idUsuario <= 0)
                return null;

            // Claims reconstruidos por la revalidación central de JWT de esta solicitud.
            return (empresaAutorizada, idUsuario);
        }

        public class FiltroErroresCompraAttribute : ExceptionFilterAttribute
        {
            public override void OnException(ExceptionContext context)
            {
                if (context.Exception is ValidationException validacion)
                {
                    context.Result = new BadRequestObjectResult(
                        validacion.Message);

                    context.ExceptionHandled = true;
                    return;
                }

                if (context.Exception is not SqlException error)
                    return;

                if(error.Number is >=51221 and <=51226){var mensaje=error.Number switch{51221=>"Indique el número y la fecha de la factura del proveedor.",51222=>"Los datos no coinciden con la orden. Vuelva a consultarla.",51223=>"La orden o el número del proveedor ya tiene una factura u obligación.",51224=>"La facturación de contado permanece bloqueada.",51225=>"Complete la recepción verificable de todos los productos antes de facturar.",_=>"La recepción vinculada requiere un proceso de reversión coordinado."};context.Result=new ObjectResult(mensaje){StatusCode=error.Number is 51221 or 51222?400:409};context.ExceptionHandled=true;return;}
                int? codigoHttp = error.Number switch
                {
                    51201 => StatusCodes.Status403Forbidden,

                    51209 => StatusCodes.Status404NotFound,

                    51210 or 51211 => StatusCodes.Status409Conflict,

                    >= 51202 and <= 51208
                        => StatusCodes.Status400BadRequest,

                    >= 51213 and <= 51218
                        => StatusCodes.Status400BadRequest,

                    51220 => StatusCodes.Status400BadRequest,

                    _ => null
                };

                if (!codigoHttp.HasValue && (error.Procedure??"").Split('.').Last().Trim('[',']').Equals("RegistrarFacturaCompraManual",StringComparison.OrdinalIgnoreCase))
                    codigoHttp=error.Number switch {50010=>503,50020=>404,50021 or 50022 or 50025=>400,50023 or 50024 or 50026 or 50027=>409,_=>null};
                if (!codigoHttp.HasValue) return;

                if(error.Number==51210 && error.Message.Contains("Vuelva a",StringComparison.OrdinalIgnoreCase))
                {
                    context.Result=new ConflictObjectResult(new { codigoCompra="VERSION_OBSOLETA" });
                    context.ExceptionHandled=true;
                    return;
                }
                if(error.Number is 51210 or 51211)
                {
                    context.Result=new ConflictObjectResult(new { codigoCompra=error.Number==51211?"OPERACIONES_ASOCIADAS":"ESTADO_NO_PERMITIDO" });
                    context.ExceptionHandled=true;
                    return;
                }
                context.Result = new ObjectResult(codigoHttp.Value>=500 ? "El servicio de compras no está disponible temporalmente." : error.Message)
                {
                    StatusCode = codigoHttp.Value
                };

                context.ExceptionHandled = true;
            }
        }

        #endregion
    }
}
