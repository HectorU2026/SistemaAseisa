using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.ComponentModel.DataAnnotations;
using System.Net;
using Web.Servicios;
using static Web.Servicios.CuentaContableApiService;

namespace Web.Pages.Contabilidad;

[Authorize(Roles = "Administrador,Contador,Auxiliar")]
public class Formulario_CuentaContableModel(CuentaContableApiService servicio) : PageModel
{
    [BindProperty(SupportsGet=true)] public string? Volver {get;set;}
    public string Retorno=>Web.Errores.RutasError.Local(Volver) is string local&&local.Split('?','#')[0].Equals("/Contabilidad/Listado_CuentaContable",StringComparison.OrdinalIgnoreCase)?local:"/Contabilidad/Listado_CuentaContable";
    [BindProperty]
    public CuentaDatos Datos { get; set; } = new();
    public int? Id { get; private set; }
    public bool EsRaiz { get; private set; }
    public bool RequierePrincipal { get; private set; }
    public bool PuedeGuardar { get; private set; }
    public List<Abstracciones.Modelos.OpcionContable> Estados {get;set;}=[];
    public List<SelectListItem> Principales { get; private set; } = new();

    public Task<IActionResult> OnGetAsync(int? id, bool raiz, CancellationToken ct) => ProcesarAsync(id, raiz, false, ct);
    public Task<IActionResult> OnPostAsync(int? id, bool raiz, CancellationToken ct) => ProcesarAsync(id, raiz, true, ct);

    private async Task<IActionResult> ProcesarAsync(int? id, bool raiz, bool guardar, CancellationToken ct)
    {
        Id = id;
        if (raiz && id.HasValue) return BadRequest();
        if (raiz && !User.IsInRole("Administrador") && !User.IsInRole("Contador")) return Forbid();
        EsRaiz = raiz;
        var token = User.FindFirst("Token")?.Value;
        if (string.IsNullOrWhiteSpace(token)) return RedirectToPage("/Seguridad/Login");
        try
        {
            Estados=await servicio.EstadosAsync(token,ct);
            if(!guardar&&!id.HasValue)Datos.IdEstado=Estados.FirstOrDefault(e=>e.Nombre=="Activo")?.Id;
            var actual = id is int valor ? await servicio.ObtenerDetalleAsync(valor, token, ct) : null;
            RequierePrincipal = actual?.IdCuentaPrincipal is not null;
            if (actual is not null) Datos.Codigo = actual.Codigo;
            if (!guardar && actual is not null)
                Datos = new CuentaDatos
                {
                    Codigo = actual.Codigo,
                    Nombre = actual.Nombre,
                    IdCuentaPrincipal = actual.IdCuentaPrincipal,
                    ConciliacionPagos = actual.ConciliacionPagos,
                    IdEstado = actual.IdEstado,
                    Impuestos = actual.Impuestos,
                    Descripcion = actual.Descripcion, CategoriaFlujo = actual.CategoriaFlujo,Version=actual.Version
                };

            var cuentas = EsRaiz ? new List<CuentaFila>() : await servicio.ObtenerAsync(token, ct);
            Principales = cuentas.Where(c => c.IdCuentaContable != id &&
                (c.IdCuentaContable == actual?.IdCuentaPrincipal ||
                (c.Estado == "Activo" && (actual is null ||
                    (string.Equals(c.TipoCuenta, actual.TipoCuenta, StringComparison.OrdinalIgnoreCase) &&
                     string.Equals(c.Naturaleza, actual.Naturaleza, StringComparison.OrdinalIgnoreCase))))))
                .Select(c => new SelectListItem($"{c.Codigo} — {c.Nombre}", c.IdCuentaContable.ToString()))
                .ToList();
            PuedeGuardar = EsRaiz || id.HasValue || Principales.Count > 0;
            if (!guardar) return Page();

            if (actual is null)
            {
                if (string.IsNullOrWhiteSpace(Datos.Codigo))
                    ModelState.AddModelError("Datos.Codigo", "Escriba el código de la cuenta.");
                if (!Estados.Any(e=>e.Id==Datos.IdEstado))
                    ModelState.AddModelError("Datos.IdEstado", "Seleccione el estado inicial.");
            }
            if (!EsRaiz && Datos.IdCuentaPrincipal is null && (actual is null || actual.IdCuentaPrincipal.HasValue))
                ModelState.AddModelError("Datos.IdCuentaPrincipal", "Seleccione una cuenta principal.");

            if (EsRaiz)
            {
                if (Datos.TipoCuenta is not ("Activo" or "Pasivo" or "Patrimonio" or "Ingreso" or "Gasto"))
                    ModelState.AddModelError("Datos.TipoCuenta", "Seleccione el tipo de cuenta.");
                if (Datos.Naturaleza is not ("Deudora" or "Acreedora"))
                    ModelState.AddModelError("Datos.Naturaleza", "Seleccione la naturaleza.");
            }
            if(EsRaiz&&!Abstracciones.Modelos.MonedaContable.NaturalezaValida(Datos.TipoCuenta,Datos.Naturaleza)) ModelState.AddModelError("Datos.Naturaleza","Activo y Gasto requieren naturaleza Deudora; Pasivo, Patrimonio e Ingreso requieren Acreedora.");
            if (!ModelState.IsValid || !PuedeGuardar) return Page();

            var datosEditar = new
            {
                Datos.Nombre,
                Datos.IdCuentaPrincipal,
                Datos.ConciliacionPagos,
                Datos.Impuestos,
                Datos.Descripcion, Datos.CategoriaFlujo, Datos.Version
            };
            object datos = id.HasValue ? datosEditar : new
            {
                Datos.Codigo,
                Datos.Nombre,
                Datos.IdCuentaPrincipal,
                Datos.ConciliacionPagos,
                Datos.IdEstado,
                Datos.Impuestos,
                Datos.Descripcion, Datos.CategoriaFlujo, Datos.Version
            };

            var error = EsRaiz
                ? await servicio.AgregarRaizAsync(new
                {
                    Datos.Codigo,
                    Datos.Nombre,
                    Datos.TipoCuenta,
                    Datos.Naturaleza,
                    Datos.ConciliacionPagos,
                    Datos.IdEstado,
                    Datos.Impuestos,
                    Datos.Descripcion, Datos.CategoriaFlujo, Datos.Version
                }, token, ct)
                : await servicio.GuardarAsync(id, datos, token, ct);
            if (error is not null)
            {
                ModelState.AddModelError(string.Empty, error);
                return Page();
            }
            if (EsRaiz)
            {
                TempData["MensajeCuenta"] = "Cuenta raíz creada con éxito.";
                return LocalRedirect(Retorno);
            }

            TempData["MensajeExito"] = id.HasValue ? "Cuenta contable editada con éxito."
                : "Cuenta contable creada con éxito.";
            return LocalRedirect(Retorno);
        }
        catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.Unauthorized)
        { return RedirectToPage("/Seguridad/Login"); }
        catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.Forbidden)
        { return Forbid(); }
        catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.NotFound && id.HasValue)
        { return NotFound(); }
        catch (Exception ex) when (EsErrorDeCarga(ex, ct))
        { ModelState.AddModelError(string.Empty, "No fue posible completar la solicitud. Intente nuevamente."); }
        return Page();
    }

    public class CuentaDatos : IValidatableObject
    {
        [StringLength(50)] public string? Codigo { get; set; }
        [Required, StringLength(150)] public string? Nombre { get; set; }
        [Range(1, int.MaxValue)] public int? IdCuentaPrincipal { get; set; }
        [Required] public bool? ConciliacionPagos { get; set; }
        public int? IdEstado { get; set; }
        public byte[]? Version {get;set;}
        public string? TipoCuenta { get; set; }
        public string? Naturaleza { get; set; }
        public decimal? Impuestos { get; set; }
        [StringLength(500)] public string? Descripcion { get; set; }
        [StringLength(20)] public string? CategoriaFlujo { get; set; }

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (Impuestos is decimal v && (v < -99999.9999m || v > 99999.9999m || decimal.Round(v, 4) != v))
                yield return new ValidationResult("Ingrese hasta cinco dígitos enteros y cuatro decimales.",
                    new[] { nameof(Impuestos) });
        }
    }
}
