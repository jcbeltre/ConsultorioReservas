using Consultorio.Datos.Repositorios;

namespace Consultorio.Datos
{
    /// <summary>
    /// PATRÓN FACTORY: punto único donde se crean los repositorios.
    /// La capa de negocio pide repositorios aquí y trabaja contra las interfaces.
    /// </summary>
    public static class RepositorioFactory
    {
        private static IConexionFactory _conexiones;

        private static IConexionFactory Conexiones =>
            _conexiones ?? (_conexiones = new SqlConexionFactory());

        /// <summary>Permite sustituir la fábrica de conexiones (por ejemplo, para pruebas).</summary>
        public static void Configurar(IConexionFactory conexiones) => _conexiones = conexiones;

        public static IUsuarioRepository CrearUsuarioRepository() => new UsuarioRepository(Conexiones);
        public static IServicioRepository CrearServicioRepository() => new ServicioRepository(Conexiones);
        public static IReservaRepository CrearReservaRepository() => new ReservaRepository(Conexiones);
    }
}
