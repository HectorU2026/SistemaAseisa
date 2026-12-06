using Abstracciones.Interfaces.DA;
using Abstracciones.Interfaces.Flujo;
using Abstracciones.Modelos;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.Text;

namespace Flujo
{
    public class CuentasPorPagarFlujo : ICuentasPorPagarFlujo   
    {
        private readonly ICuentasPorPagarDA _cuentasPorPagarDA;

        public CuentasPorPagarFlujo(ICuentasPorPagarDA cuentasPorPagarDA)
        {
            _cuentasPorPagarDA = cuentasPorPagarDA;
        }

        public Task<IEnumerable<EstadoCuentaPorPagar>> ObtenerEstados() => _cuentasPorPagarDA.ObtenerEstados();

        public async Task<IEnumerable<CuentaPorPagar>> ObtenerCuentasPorPagar(int idEmpresa, string? busqueda, int? idEstado, DateTime? fechaVencimiento)
        {
            if(idEmpresa<=0)throw new ValidationException("No se pudo identificar la empresa.");
            busqueda=string.IsNullOrWhiteSpace(busqueda)?null:busqueda.Trim();
            if(busqueda?.Length>150)throw new ValidationException("La búsqueda admite hasta 150 caracteres.");
            if(idEstado.HasValue&&(idEstado<=0||!(await ObtenerEstados()).Any(e=>e.IdEstado==idEstado)))throw new ValidationException("Seleccione un estado válido de Cuentas por Pagar.");
            fechaVencimiento=fechaVencimiento?.Date;
            var cuentas = await _cuentasPorPagarDA.ObtenerCuentasPorPagar(idEmpresa, busqueda, idEstado, fechaVencimiento);

            return(cuentas);
        }
    }
}
