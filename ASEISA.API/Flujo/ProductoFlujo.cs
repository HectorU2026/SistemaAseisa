using Abstracciones.Interfaces.DA;
using Abstracciones.Interfaces.Flujo;
using Abstracciones.Modelos;
using System;
using System.Collections.Generic;
using System.Text;

namespace Flujo
{
    public class ProductoFlujo : IProductoFlujo
    {
        private static readonly string[] TiposPermitidos = { "bienes", "servicios", "combo" };
        private static readonly string[] PoliticasPermitidas = { "cantidad ordenada", "cantidad entregada" };

        private IProductoDA _productoDA;

        public ProductoFlujo(IProductoDA productoDA)
        {
            _productoDA = productoDA;
        }

        public Task<IReadOnlyList<ImpuestoContable>> ObtenerImpuestosProducto(int empresa)=>_productoDA.ObtenerImpuestosProducto(empresa);
        public async Task<int> RegistrarProducto(Producto producto, int idEmpresa)
        {
            if (producto == null
                || idEmpresa <= 0
                || !producto.IdEmpresa.HasValue
                || producto.IdEmpresa <= 0
                || string.IsNullOrWhiteSpace(producto.Codigo)
                || string.IsNullOrWhiteSpace(producto.Nombre)
                || string.IsNullOrWhiteSpace(producto.TipoProducto)
                || string.IsNullOrWhiteSpace(producto.PoliticaFacturacion)
                || !producto.PrecioVenta.HasValue
                || !producto.PorcentajeImpuestoVenta.HasValue
                || !producto.CostoPromedio.HasValue
                || !producto.PorcentajeImpuestoCompra.HasValue
                || !producto.TiempoEntrega.HasValue
                || !producto.IdCuentaIngreso.HasValue
                || producto.IdCuentaIngreso <= 0
                || !producto.IdCuentaGasto.HasValue
                || producto.IdCuentaGasto <= 0
                || !producto.IdBodega.HasValue
                || producto.IdBodega <= 0
                || !producto.Cantidad.HasValue
                || !producto.IdEstado.HasValue
                || producto.IdEstado <= 0)
            {
                return 0;
            }

            var tipo = producto.TipoProducto.Trim();
            var politica = producto.PoliticaFacturacion.Trim();

            if (!TiposPermitidos.Contains(tipo, StringComparer.OrdinalIgnoreCase)
                || !PoliticasPermitidas.Contains(politica, StringComparer.OrdinalIgnoreCase))
            {
                return 0;
            }

            if (producto.PrecioVenta < 0
                || producto.PorcentajeImpuestoVenta < 0
                || producto.CostoPromedio < 0
                || producto.PorcentajeImpuestoCompra < 0
                || producto.TiempoEntrega < 0
                || producto.Cantidad < 0
                || (producto.Peso.HasValue && producto.Peso < 0)
                || (producto.Volumen.HasValue && producto.Volumen < 0))
            {
                return 2;
            }

            producto.TipoProducto = tipo;
            producto.PoliticaFacturacion = politica;

            return await _productoDA.RegistrarProducto(producto, idEmpresa);
        }

        public async Task<int> EditarProducto(Producto producto, int idEmpresa)
        {
            if (producto == null
                || idEmpresa <= 0
                || !producto.IdProducto.HasValue
                || producto.IdProducto <= 0
                || string.IsNullOrWhiteSpace(producto.Nombre)
                || string.IsNullOrWhiteSpace(producto.TipoProducto)
                || string.IsNullOrWhiteSpace(producto.PoliticaFacturacion)
                || !producto.PrecioVenta.HasValue
                || !producto.PorcentajeImpuestoVenta.HasValue
                || !producto.CostoPromedio.HasValue
                || !producto.PorcentajeImpuestoCompra.HasValue
                || !producto.TiempoEntrega.HasValue
                || !producto.IdCuentaIngreso.HasValue
                || producto.IdCuentaIngreso <= 0
                || !producto.IdCuentaGasto.HasValue
                || producto.IdCuentaGasto <= 0
                || !producto.IdBodega.HasValue
                || producto.IdBodega <= 0
                || !producto.IdEstado.HasValue
                || producto.IdEstado <= 0)
            {
                return 0;
            }

            var tipo = producto.TipoProducto.Trim();
            var politica = producto.PoliticaFacturacion.Trim();

            if (!TiposPermitidos.Contains(tipo, StringComparer.OrdinalIgnoreCase)
                || !PoliticasPermitidas.Contains(politica, StringComparer.OrdinalIgnoreCase))
            {
                return 0;
            }

            if (producto.PrecioVenta < 0
                || producto.PorcentajeImpuestoVenta < 0
                || producto.CostoPromedio < 0
                || producto.PorcentajeImpuestoCompra < 0
                || producto.TiempoEntrega < 0
                || (producto.Peso.HasValue && producto.Peso < 0)
                || (producto.Volumen.HasValue && producto.Volumen < 0))
            {
                return 2;
            }

            producto.TipoProducto = tipo;
            producto.PoliticaFacturacion = politica;

            return await _productoDA.EditarProducto(producto, idEmpresa);
        }

        public async Task<int> InhabilitarProducto(ProductoInhabilitar producto, int idEmpresa)
        {
            if (producto == null
                || !producto.IdProducto.HasValue
                || producto.IdProducto <= 0
                || idEmpresa <= 0)
            {
                return 0;
            }

            return await _productoDA.InhabilitarProducto(producto.IdProducto.Value, idEmpresa);
        }

        public async Task<ProductoCatalogoRespuesta> ObtenerProductos(ProductoFiltro filtro)
        {
            var pagina = 1;
            var tamanoPagina = 10;

            if (filtro != null)
            {
                if (filtro.Pagina.HasValue && filtro.Pagina.Value >= 1)
                {
                    pagina = filtro.Pagina.Value;
                }

                if (filtro.TamanoPagina.HasValue && filtro.TamanoPagina.Value >= 1)
                {
                    tamanoPagina = filtro.TamanoPagina.Value;
                }
            }

            if (tamanoPagina > 100)
            {
                tamanoPagina = 100;
            }

            if (filtro == null
                || !filtro.IdEmpresa.HasValue
                || filtro.IdEmpresa <= 0)
            {
                return new ProductoCatalogoRespuesta
                {
                    Pagina = pagina,
                    TamanoPagina = tamanoPagina,
                    Total = 0,
                    Items = Enumerable.Empty<ProductoCatalogoItem>()
                };
            }

            filtro.Pagina = pagina;
            filtro.TamanoPagina = tamanoPagina;
            filtro.Nombre = string.IsNullOrWhiteSpace(filtro.Nombre) ? null : filtro.Nombre.Trim();

            return await _productoDA.ObtenerProductos(filtro);
        }

        public async Task<IReadOnlyList<EstadoProductoItem>?> ObtenerEstadosProducto()
        {
            var estados = await _productoDA.ObtenerEstadosProducto();
            var activos = estados.Count(estado =>
                string.Equals(estado.NombreEstado?.Trim(), "Activo", StringComparison.OrdinalIgnoreCase));
            var inactivos = estados.Count(estado =>
                string.Equals(estado.NombreEstado?.Trim(), "Inactivo", StringComparison.OrdinalIgnoreCase));

            if (activos != 1 || inactivos != 1 || estados.Count != 2)
            {
                return null;
            }

            return estados;
        }

        public async Task<IReadOnlyList<CuentaContableResponse>> ObtenerCuentasProducto(int idEmpresa)
        {
            if (idEmpresa <= 0)
            {
                return Array.Empty<CuentaContableResponse>();
            }

            return await _productoDA.ObtenerCuentasProducto(idEmpresa);
        }

        public Task<ProductoDetalle?> ObtenerProducto(int idProducto, int idEmpresa)
        {
            if (idProducto <= 0 || idEmpresa <= 0)
            {
                return Task.FromResult<ProductoDetalle?>(null);
            }

            return _productoDA.ObtenerProducto(idProducto, idEmpresa);
        }
    }
}
