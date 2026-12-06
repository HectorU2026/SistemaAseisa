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
    }
}
