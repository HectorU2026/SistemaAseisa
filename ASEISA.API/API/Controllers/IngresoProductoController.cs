using Abstracciones.Interfaces.Flujo;
using Abstracciones.Modelos;
using API.Filters;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(Roles = "Administrador,Contador,Comprador")]
    [IngresoProductoModelStateFilter]
    public class IngresoProductoController : Controller
    {
        private IIngresoProductoFlujo ingresoProductoFlujo;
        private IContactoFlujo contactoFlujo;
        private IUsuarioFlujo usuarioFlujo;

        public IngresoProductoController(
            IIngresoProductoFlujo ingresoProductoFlujo,
            IContactoFlujo contactoFlujo,
            IUsuarioFlujo usuarioFlujo)
        {
            this.ingresoProductoFlujo = ingresoProductoFlujo;
            this.contactoFlujo = contactoFlujo;
            this.usuarioFlujo = usuarioFlujo;
        }

        [HttpGet("ObtenerContactos")]
        public async Task<ActionResult<IReadOnlyList<ContactoIngresoItem>>> ObtenerContactos()
        {
            var valor = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (!int.TryParse(valor, out var idUsuario) || idUsuario <= 0)
                return Unauthorized();

            var idEmpresa = await usuarioFlujo.ObtenerEmpresaUsuarioActivo(idUsuario);

            if (!idEmpresa.HasValue || idEmpresa.Value <= 0)
                return Forbid();

            var contactos = await contactoFlujo.Obtener(idEmpresa.Value, new ContactoFiltro());
            var lista = contactos
                .Select(contacto => new ContactoIngresoItem
                {
                    IdContacto = contacto.IdContacto,
                    Nombre = contacto.Nombre ?? string.Empty,
                    RolContacto = contacto.RolContacto ?? string.Empty,
                    Estado = contacto.Estado ?? string.Empty
                })
                .ToList();

            return Ok(lista);
        }

        [HttpPost("RegistrarIngresoProducto")]
        public async Task<ActionResult> RegistrarIngresoProducto(IngresoProducto ingreso)
        {
            var valor = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (!int.TryParse(valor, out var idUsuario) || idUsuario <= 0)
                return Unauthorized();

            var idEmpresa = await usuarioFlujo.ObtenerEmpresaUsuarioActivo(idUsuario);

            if (!idEmpresa.HasValue || idEmpresa.Value <= 0)
                return Forbid();

            if (ingreso == null
                || ingreso.IdEmpresa == 0
                || ingreso.IdUsuario == 0)
            {
                return BadRequest("Complete todos los campos primero");
            }

            if (ingreso.IdEmpresa != idEmpresa.Value
                || ingreso.IdUsuario != idUsuario)
            {
                return Forbid();
            }

            var resultado = await ingresoProductoFlujo.RegistrarIngresoProducto(ingreso);

            if (resultado == 0)
            {
                return BadRequest("Complete todos los campos primero");
            }

            if (resultado == 2)
            {
                return BadRequest("Debe escribir un número positivo");
            }

            if (resultado == 3)
            {
                return NotFound("El producto no existe");
            }

            if (resultado == 4)
            {
                return BadRequest("Bodega, usuario o contacto inválido para la empresa");
            }

            if (resultado == 5)
            {
                return BadRequest("No hay una existencia para ese producto y bodega");
            }

            if (resultado == 8)
            {
                return BadRequest("Los estados requeridos no están configurados correctamente");
            }

            if (resultado == 9)
            {
                return StatusCode(StatusCodes.Status500InternalServerError,
                    "No se pudo actualizar la existencia durante la recepción");
            }

            if (resultado == 10)
            {
                return BadRequest("No hay existencias suficientes");
            }

            if (resultado == 11)
            {
                return BadRequest("Tipo de operación o estado no permitido");
            }

            if (resultado == 12)
            {
                return BadRequest("La cotización de venta no es válida para la empresa");
            }

            if (resultado == 13)
            {
                return BadRequest("La distribución analítica no es válida para la empresa");
            }

            if(resultado is 14 or 15 or 16)return Conflict(resultado switch{14=>"La orden no admite esta recepción o no pertenece a su empresa.",15=>"La solicitud de recepción ya se utilizó con otros datos. Vuelva a consultar la orden.",_=>"La cantidad supera el pendiente de recibir o el producto no pertenece a la orden."});
            if (resultado != 1)
            {
                return StatusCode(StatusCodes.Status500InternalServerError,
                    "No se pudo registrar el ingreso de producto");
            }

            return Ok("Ingreso de producto registrado con éxito");
        }

        [HttpGet("ObtenerIngresosProducto")]
        public async Task<ActionResult<IngresoProductoListadoRespuesta>> ObtenerIngresosProducto(
            [FromQuery] IngresoProductoFiltro filtro)
        {
            var identidad = await ObtenerIdentidadAsync();
            if (identidad.Error != null)
                return identidad.Error;

            filtro ??= new IngresoProductoFiltro();

            if (filtro.FechaEntregaDesde.HasValue
                && filtro.FechaEntregaHasta.HasValue
                && filtro.FechaEntregaDesde.Value.Date > filtro.FechaEntregaHasta.Value.Date)
            {
                return BadRequest("El rango de fechas no es válido");
            }

            if (PaginaDesborda(filtro.Pagina, filtro.TamanoPagina))
                return BadRequest("La página solicitada no es válida");

            var resultado = await ingresoProductoFlujo.ObtenerIngresosProducto(
                identidad.IdEmpresa,
                filtro);

            return Ok(resultado);
        }

        [HttpGet("ObtenerIngresoProducto/{idIngresoProducto:int}")]
        public async Task<ActionResult<IngresoProductoDetalle>> ObtenerIngresoProducto(
            int idIngresoProducto)
        {
            var identidad = await ObtenerIdentidadAsync();
            if (identidad.Error != null)
                return identidad.Error;

            var detalle = await ingresoProductoFlujo.ObtenerIngresoProducto(
                idIngresoProducto,
                identidad.IdEmpresa);

            if (detalle == null)
                return NotFound("El movimiento no existe");

            return Ok(detalle);
        }

        [HttpPost("ConfirmarIngresoProducto/{idIngresoProducto:int}")]
        public async Task<ActionResult> ConfirmarIngresoProducto(int idIngresoProducto)
        {
            var identidad = await ObtenerIdentidadAsync();
            if (identidad.Error != null)
                return identidad.Error;

            var resultado = await ingresoProductoFlujo.ConfirmarIngresoProducto(
                idIngresoProducto,
                identidad.IdEmpresa,
                identidad.IdUsuario);

            if (resultado == 0)
                return BadRequest("Los datos para confirmar el ingreso de producto no son válidos");

            if (resultado == 2)
                return BadRequest("Debe escribir un número positivo");

            if (resultado == 3)
                return NotFound("El producto no existe");

            if (resultado == 4)
                return NotFound("El movimiento no existe");

            if (resultado == 5)
                return BadRequest("No hay una existencia para ese producto y bodega");

            if (resultado == 8)
                return BadRequest("Los estados requeridos no están configurados correctamente");

            if (resultado == 9)
            {
                return StatusCode(StatusCodes.Status500InternalServerError,
                    "No se pudo actualizar la existencia durante la recepción");
            }

            if (resultado == 10)
                return BadRequest("No hay existencias suficientes");

            if (resultado == 11)
                return BadRequest("Tipo de operación o estado no permitido");

            if (resultado == 14)
                return Conflict("El movimiento ya no está en Borrador");

            if (resultado != 1)
            {
                return StatusCode(StatusCodes.Status500InternalServerError,
                    "No se pudo confirmar el ingreso de producto");
            }

            return Ok("Ingreso de producto confirmado con éxito");
        }

        private async Task<(int IdUsuario, int IdEmpresa, ActionResult? Error)> ObtenerIdentidadAsync()
        {
            var valor = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (!int.TryParse(valor, out var idUsuario) || idUsuario <= 0)
                return (0, 0, Unauthorized());

            var idEmpresa = await usuarioFlujo.ObtenerEmpresaUsuarioActivo(idUsuario);

            if (!idEmpresa.HasValue || idEmpresa.Value <= 0)
                return (0, 0, Forbid());

            return (idUsuario, idEmpresa.Value, null);
        }

        private static bool PaginaDesborda(int? pagina, int? tamanoPagina)
        {
            var paginaEfectiva = pagina is null or < 1 ? 1 : pagina.Value;
            var tamanoEfectivo = tamanoPagina is null or < 1
                ? 10
                : Math.Min(tamanoPagina.Value, 100);

            if (paginaEfectiva <= 1)
                return false;

            return paginaEfectiva - 1 > int.MaxValue / tamanoEfectivo;
        }
    }
}
