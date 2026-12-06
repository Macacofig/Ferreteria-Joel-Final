using System.Text.RegularExpressions;

namespace FERRETERIA__Joel.Dominio.Utilidades
{
    /// <summary>
    /// Normalización externa e interna de textos: recorta los extremos y deja
    /// un único espacio entre palabras. Se aplica a los datos que llegan del
    /// front para que la base nunca guarde espacios redundantes.
    /// </summary>
    public static class NormalizadorTexto
    {
        private static readonly Regex EspaciosRepetidos =
            new(@"\s+", RegexOptions.Compiled);

        public static string Colapsar(string? valor) =>
            string.IsNullOrWhiteSpace(valor)
                ? string.Empty
                : EspaciosRepetidos.Replace(valor.Trim(), " ");

        public static string? ColapsarOpcional(string? valor) =>
            string.IsNullOrWhiteSpace(valor) ? null : Colapsar(valor);
    }
}
