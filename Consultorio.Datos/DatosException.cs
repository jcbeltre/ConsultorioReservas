using System;

namespace Consultorio.Datos
{
    /// <summary>Error controlado proveniente de la base de datos (THROW de los SP o fallo de conexión).</summary>
    public class DatosException : Exception
    {
        /// <summary>Número de error de SQL Server (50001, 50003...). 0 si no aplica.</summary>
        public int Codigo { get; }

        public DatosException(string mensaje, int codigo = 0, Exception interna = null)
            : base(mensaje, interna)
        {
            Codigo = codigo;
        }
    }
}
