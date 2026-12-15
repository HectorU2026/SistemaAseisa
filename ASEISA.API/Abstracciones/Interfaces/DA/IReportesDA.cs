using Abstracciones.Modelos;
using System;
using System.Collections.Generic;
using System.Text;

namespace Abstracciones.Interfaces.DA
{
    public interface IReportesDA
    {
        Task<string> EmpresaAdHoc(int empresa) => Task.FromResult("Empresa no documentada");
        Task<BalanceGeneralResponse> ObtenerBalanceGeneral(int idEmpresa, BalanceGeneralFiltro filtro);
        Task<LibroMayorResponse> ObtenerLibroMayor(int idEmpresa, LibroMayorRequest request);
        Task<ReporteCuentaPorPagarResponse> ObtenerReporteCuentaPorPagar(int idEmpresa, ReporteCuentaPorPagarRequest request);
        Task<List<Dictionary<string, object>>> EjecutarSP(string nombreSP, Dictionary<string, object> parametros);
        Task<List<DiccionarioVista>> ObtenerDiccionarioAsync();
        Task<List<Dictionary<string, object>>> EjecutarAsync(int idEmpresa, AdHocRequest request);
        Task<FlujoEfectivoResponse> ObtenerFlujoEfectivo(int idEmpresa, FlujoEfectivoRequest request);
        Task<EstadoResultadosResponse> ObtenerEstadoResultados(int idEmpresa, EstadoResultadosFiltro filtro);
        Task<BalanceComprobacionResponse> ObtenerBalanceComprobacion(int idEmpresa, BalanceComprobacionFiltro filtro);
        Task<ReporteCuentaPorCobrarResponse> ObtenerReporteCuentaPorCobrar(int idEmpresa, ReporteCuentaPorCobrarRequest request);

    }
}
