using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using Consultorio.Entidades;

namespace Consultorio.Datos.Repositorios
{
    public class ReservaRepository : EjecutorSP, IReservaRepository
    {
        public ReservaRepository(IConexionFactory factory) : base(factory) { }

        private static Reserva Mapear(SqlDataReader dr) => new Reserva
        {
            IdReserva = (int)dr["IdReserva"],
            IdUsuario = (int)dr["IdUsuario"],
            Usuario = Texto(dr, "Usuario"),
            Correo = Texto(dr, "Correo"),
            IdServicio = (int)dr["IdServicio"],
            Servicio = Texto(dr, "Servicio"),
            Precio = (decimal)dr["Precio"],
            Duracion = (int)dr["Duracion"],
            FechaHora = (DateTime)dr["FechaHora"],
            FechaHoraFin = (DateTime)dr["FechaHoraFin"],
            Estado = Texto(dr, "Estado")
        };

        public int Registrar(int idUsuario, int idServicio, DateTime fechaHora)
        {
            var id = Salida("@IdReserva", SqlDbType.Int);
            EjecutarSinResultado("dbo.sp_RegistrarReserva",
                P("@IdUsuario", SqlDbType.Int, idUsuario),
                P("@IdServicio", SqlDbType.Int, idServicio),
                P("@FechaHora", SqlDbType.DateTime, fechaHora),
                id);
            return (int)id.Value;
        }

        public void Modificar(int idReserva, DateTime? nuevaFechaHora, string nuevoEstado) =>
            EjecutarSinResultado("dbo.sp_ModificarReserva",
                P("@IdReserva", SqlDbType.Int, idReserva),
                P("@NuevaFechaHora", SqlDbType.DateTime, nuevaFechaHora),
                P("@NuevoEstado", SqlDbType.NVarChar, nuevoEstado, 20));

        public List<Reserva> Listar(int? idUsuario = null, string estado = null, string filtro = null) =>
            ConsultarLista("dbo.sp_Reserva_Listar", Mapear,
                P("@IdUsuario", SqlDbType.Int, idUsuario),
                P("@Estado", SqlDbType.NVarChar, estado, 20),
                P("@Filtro", SqlDbType.NVarChar, string.IsNullOrWhiteSpace(filtro) ? null : filtro.Trim(), 100));

        public Reserva ObtenerPorId(int idReserva) =>
            ConsultarUno("dbo.sp_Reserva_ObtenerPorId", Mapear, P("@IdReserva", SqlDbType.Int, idReserva));

        public List<Reserva> Conflictos(int idServicio, DateTime fechaHora, int? idUsuario, int? idReservaExcluir) =>
            ConsultarLista("dbo.sp_VerificarDisponibilidad", Mapear,
                P("@IdServicio", SqlDbType.Int, idServicio),
                P("@FechaHora", SqlDbType.DateTime, fechaHora),
                P("@IdUsuario", SqlDbType.Int, idUsuario),
                P("@IdReservaExcluir", SqlDbType.Int, idReservaExcluir));

        public List<Reserva> Reporte(int? idUsuario, DateTime fechaInicio, DateTime fechaFin, string estado) =>
            ConsultarLista("dbo.sp_ReporteReservas", Mapear,
                P("@IdUsuario", SqlDbType.Int, idUsuario),
                P("@FechaInicio", SqlDbType.DateTime, fechaInicio.Date),
                P("@FechaFin", SqlDbType.DateTime, fechaFin.Date),
                P("@Estado", SqlDbType.NVarChar, estado, 20));
    }
}
