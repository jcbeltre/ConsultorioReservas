using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using Consultorio.Entidades;

namespace Consultorio.Datos.Repositorios
{
    public class UsuarioRepository : EjecutorSP, IUsuarioRepository
    {
        public UsuarioRepository(IConexionFactory factory) : base(factory) { }

        private static Usuario Mapear(SqlDataReader dr) => new Usuario
        {
            IdUsuario = (int)dr["IdUsuario"],
            Nombre = Texto(dr, "Nombre"),
            Correo = Texto(dr, "Correo"),
            Rol = Texto(dr, "Rol"),
            Estado = (bool)dr["Estado"]
        };

        public Usuario Login(string correo, string hashContrasena) =>
            ConsultarUno("dbo.sp_Usuario_Login", Mapear,
                P("@Correo", SqlDbType.NVarChar, correo, 120),
                P("@Contrasena", SqlDbType.NVarChar, hashContrasena, 256));

        public List<Usuario> Listar(string filtro = null) =>
            ConsultarLista("dbo.sp_Usuario_Listar", Mapear,
                P("@Filtro", SqlDbType.NVarChar, string.IsNullOrWhiteSpace(filtro) ? null : filtro.Trim(), 100));

        public Usuario ObtenerPorId(int idUsuario) =>
            ConsultarUno("dbo.sp_Usuario_ObtenerPorId", Mapear, P("@IdUsuario", SqlDbType.Int, idUsuario));

        public int Insertar(Usuario u)
        {
            var id = Salida("@IdUsuario", SqlDbType.Int);
            EjecutarSinResultado("dbo.sp_Usuario_Insertar",
                P("@Nombre", SqlDbType.NVarChar, u.Nombre, 100),
                P("@Correo", SqlDbType.NVarChar, u.Correo, 120),
                P("@Contrasena", SqlDbType.NVarChar, u.Contrasena, 256),
                P("@Rol", SqlDbType.NVarChar, u.Rol, 20),
                id);
            return (int)id.Value;
        }

        public void Actualizar(Usuario u, string nuevoHash = null) =>
            EjecutarSinResultado("dbo.sp_Usuario_Actualizar",
                P("@IdUsuario", SqlDbType.Int, u.IdUsuario),
                P("@Nombre", SqlDbType.NVarChar, u.Nombre, 100),
                P("@Correo", SqlDbType.NVarChar, u.Correo, 120),
                P("@Rol", SqlDbType.NVarChar, u.Rol, 20),
                P("@Estado", SqlDbType.Bit, u.Estado),
                P("@Contrasena", SqlDbType.NVarChar, nuevoHash, 256));

        public void CambiarEstado(int idUsuario, bool estado) =>
            EjecutarSinResultado("dbo.sp_Usuario_CambiarEstado",
                P("@IdUsuario", SqlDbType.Int, idUsuario),
                P("@Estado", SqlDbType.Bit, estado));
    }
}
