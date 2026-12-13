using System.Configuration;
using System.Data.SqlClient;

namespace Consultorio.Datos
{
    public interface IConexionFactory
    {
        SqlConnection CrearConexion();
    }

    /// <summary>
    /// PATRÓN FACTORY: crea una conexión NUEVA cada vez que se necesita (se abre y se cierra
    /// con using). No se mantiene una conexión global abierta.
    /// </summary>
    public class SqlConexionFactory : IConexionFactory
    {
        private readonly string _cadena;

        public SqlConexionFactory(string nombreCadena = "ConsultorioDB")
        {
            var cfg = ConfigurationManager.ConnectionStrings[nombreCadena];
            if (cfg == null)
                throw new DatosException("No se encontró la cadena de conexión '" + nombreCadena + "' en App.config.");
            _cadena = cfg.ConnectionString;
        }

        public SqlConnection CrearConexion() => new SqlConnection(_cadena);
    }
}
