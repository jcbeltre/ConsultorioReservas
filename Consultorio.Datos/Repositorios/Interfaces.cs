using System;
using System.Collections.Generic;
using Consultorio.Entidades;

namespace Consultorio.Datos.Repositorios
{
    // PATRÓN REPOSITORY: una interfaz por entidad. La capa de negocio solo conoce estas interfaces.

    public interface IUsuarioRepository
    {
        Usuario Login(string correo, string hashContrasena);
        List<Usuario> Listar(string filtro = null);
        Usuario ObtenerPorId(int idUsuario);
        int Insertar(Usuario usuario);
        void Actualizar(Usuario usuario, string nuevoHash = null);
        void CambiarEstado(int idUsuario, bool estado);
    }

    public interface IServicioRepository
    {
        List<Servicio> Listar(bool soloActivos = false, string filtro = null);
        Servicio ObtenerPorId(int idServicio);
        int Insertar(Servicio servicio);
        void Actualizar(Servicio servicio);
        void Eliminar(int idServicio);
    }

    public interface IReservaRepository
    {
        int Registrar(int idUsuario, int idServicio, DateTime fechaHora);
        void Modificar(int idReserva, DateTime? nuevaFechaHora, string nuevoEstado);
        List<Reserva> Listar(int? idUsuario = null, string estado = null, string filtro = null);
        Reserva ObtenerPorId(int idReserva);
        List<Reserva> Conflictos(int idServicio, DateTime fechaHora, int? idUsuario, int? idReservaExcluir);
        List<Reserva> Reporte(int? idUsuario, DateTime fechaInicio, DateTime fechaFin, string estado);
    }
}
