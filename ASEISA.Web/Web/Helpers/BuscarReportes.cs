using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Text;

namespace Web.Helpers
{
    public static class BuscarReportes
    {
        public static List<T> Filtrar<T>(IEnumerable<T>? lista, string? termino, params string[] propiedades)
        {
            if (lista == null) return new List<T>();
            var items = lista.ToList();

            if (string.IsNullOrWhiteSpace(termino))
                return items;

            string busquedaNormalizada = Normalizar(termino);

            var props = typeof(T)
                .GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Where(p => p.CanRead && (propiedades == null || propiedades.Length == 0 ||
                            propiedades.Contains(p.Name, StringComparer.OrdinalIgnoreCase)))
                .ToList();

            return items.Where(item =>
            {
                if (item == null) return false;

                foreach (var prop in props)
                {
                    var valor = prop.GetValue(item)?.ToString();
                    if (!string.IsNullOrWhiteSpace(valor) &&
                        Normalizar(valor).Contains(busquedaNormalizada, StringComparison.Ordinal))
                    {
                        return true;
                    }
                }
                return false;
            }).ToList();
        }

        private static string Normalizar(string texto)
        {
            var formD = texto.Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD);
            var sb = new StringBuilder();

            foreach (var ch in formD)
            {
                if (CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark)
                    sb.Append(ch);
            }

            return sb.ToString().Normalize(NormalizationForm.FormC);
        }
    }
}