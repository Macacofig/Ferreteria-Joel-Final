using System.Text.RegularExpressions;

namespace FERRETERIA__Joel.Ayudantes
{
    /// <summary>
    /// Normaliza el texto que llega de los formularios: elimina los espacios
    /// de los extremos y deja un único espacio entre palabras.
    /// </summary>
    public static class NormalizadorTexto
    {
        public static string Colapsar(string? texto) =>
            Regex.Replace((texto ?? string.Empty).Trim(), @"\s+", " ");
    }
}
