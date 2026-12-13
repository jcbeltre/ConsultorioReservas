using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using Consultorio.Entidades;

namespace Consultorio.Datos.Repositorios
{
    public class ServicioRepository : EjecutorSP, IServicioRepository
    {
        public ServicioRepository(IConexionFactory factory) : base(factory) { }

        private static Servicio Mapear(SqlDataReader dr) => new Servicio
        {
            IdServicio = (int)dr["IdServicio"],
            Nombre = Texto(dr, "Nombre"),
            Descripcion = Texto(dr, "Descripcion"),
            Precio = (decimal)dr["Precio"],
            Duracion = (int)dr["Duracion"],
            Estado = (bool)dr["Estado"]
        };

        public List<Servicio> Listar(bool soloActivos = false, string filtro = null) =>
            ConsultarLista("dbo.sp_Servicio_Listar", Mapear,
                P("@SoloActivos", SqlDbType.Bit, soloActivos),
                P("@Filtro", SqlDbType.NVarChar, string.IsNullOrWhiteSpace(filtro) ? null : filtro.Trim(), 100));

        public Servicio ObtenerPorId(int idServicio) =>
            ConsultarUno("dbo.sp_Servicio_ObtenerPorId", Mapear, P("@IdServicio", SqlDbType.Int, idServicio));

        public int Insertar(Servicio s)
        {
            var id = Salida("@IdServicio", SqlDbType.Int);
            EjecutarSinResultado("dbo.sp_Servicio_Insertar", Parametros(s, id));
            return (int)id.Value;
        }

        public void Actualizar(Servicio s) =>
            EjecutarSinResultado("dbo.sp_Servicio_Actualizar",
                P("@IdServicio", SqlDbType.Int, s.IdServicio),
                P("@Nombre", SqlDbType.NVarChar, s.Nombre, 100),
                P("@Descripcion", SqlDbType.NVarChar, s.Descripcion, 250),
                Precio(s.Precio),
                P("@Duracion", SqlDbType.Int, s.Duracion),
                P("@Estado", SqlDbType.Bit, s.Estado));

        public void Eliminar(int idServicio) =>
            EjecutarSinResultado("dbo.sp_Servicio_Eliminar", P("@IdServicio", SqlDbType.Int, idServicio));

        private static SqlParameter[] Parametros(Servicio s, SqlParameter salida) => new[]
        {
            P("@Nombre", SqlDbType.NVarChar, s.Nombre, 100),
            P("@Descripcion", SqlDbType.NVarChar, s.Descripcion, 250),
            Precio(s.Precio),
            P("@Duracion", SqlDbType.Int, s.Duracion),
            P("@Estado", SqlDbType.Bit, s.Estado),
            salida
        };

        private static SqlParameter Precio(decimal valor) =>
            new SqlParameter("@Precio", SqlDbType.Decimal) { Precision = 10, Scale = 2, Value = valor };
    }
}
