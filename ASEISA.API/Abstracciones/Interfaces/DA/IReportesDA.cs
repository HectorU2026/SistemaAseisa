using Abstracciones.Modelos;
using System;
using System.Collections.Generic;
using System.Text;

namespace Abstracciones.Interfaces.DA
{
    public interface IReportesDA
    {
        Task<BalanceGeneralResponse> ObtenerBalanceGeneral(int idEmpresa, BalanceGeneralFiltro filtro);
        Task<LibroMayorResponse> ObtenerLibroMayor(int idEmpresa, LibroMayorRequest request);
        Task<ReporteCuentaPorPagarResponse> ObtenerReporteCuentaPorPagar(int idEmpresa, ReporteCuentaPorPagarRequest request);
        Task<List<Dictionary<string, object>>> EjecutarSP(string nombreSP, Dictionary<string, object> parametros);
        Task<List<DiccionarioVista>> ObtenerDiccionarioAsync();
        Task<List<Dictionary<string, object>>> EjecutarAsync(int idEmpresa, AdHocRequest request);
        Task<FlujoEfectivoResponse> ObtenerFlujoEfectivo(int idEmpresa, FlujoEfectivoRequest request);

    }
}
