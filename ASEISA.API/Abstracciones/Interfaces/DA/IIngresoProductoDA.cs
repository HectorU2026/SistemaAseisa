using Abstracciones.Modelos;
using System;
using System.Collections.Generic;
using System.Text;

namespace Abstracciones.Interfaces.DA
{
    public interface IIngresoProductoDA
    {
        Task<int> RegistrarIngresoProducto(IngresoProducto ingreso);

        Task<IngresoProductoListadoRespuesta> ObtenerIngresosProducto(
            int idEmpresa,
            IngresoProductoFiltro filtro);

        Task<IngresoProductoDetalle?> ObtenerIngresoProducto(
            int idIngresoProducto,
            int idEmpresa);

        Task<int> ConfirmarIngresoProducto(
            int idIngresoProducto,
            int idEmpresa,
            int idUsuario);
    }
}
