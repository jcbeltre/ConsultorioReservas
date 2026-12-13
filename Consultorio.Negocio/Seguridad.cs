using System;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Consultorio.Entidades;

namespace Consultorio.Negocio
{
    public static class Seguridad
    {
        /// <summary>Devuelve el hash SHA-256 (hex en minúsculas) de la contraseña.</summary>
        public static string HashSha256(string texto)
        {
            using (var sha = SHA256.Create())
            {
                var bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(texto ?? string.Empty));
                var sb = new StringBuilder(bytes.Length * 2);
                foreach (var b in bytes) sb.Append(b.ToString("x2"));
                return sb.ToString();
            }
        }

        public static bool CorreoValido(string correo) =>
            !string.IsNullOrWhiteSpace(correo) &&
            Regex.IsMatch(correo.Trim(), @"^[^@\s]+@[^@\s]+\.[^@\s]+$");

        /// <summary>Mínimo 6 caracteres, al menos una letra y un número.</summary>
        public static bool ContrasenaSegura(string c) =>
            !string.IsNullOrEmpty(c) && c.Length >= 6 &&
            Regex.IsMatch(c, "[A-Za-z]") && Regex.IsMatch(c, "[0-9]");

        /// <summary>Control de acceso por rol: lanza excepción si el usuario actual no es administrador.</summary>
        public static void ExigirAdministrador()
        {
            ExigirSesion();
            if (!SesionActiva.Instancia.EsAdministrador)
                throw new NegocioException("Acceso denegado: esta acción solo está permitida para administradores.");
        }

        public static void ExigirSesion()
        {
            if (!SesionActiva.Instancia.HaySesion)
                throw new NegocioException("Debe iniciar sesión.");
        }

        public static Usuario UsuarioActual => SesionActiva.Instancia.Usuario;

        internal static Exception Traducir(Exception ex)
        {
            if (ex is NegocioException) return ex;
            if (ex is Datos.DatosException) return new NegocioException(ex.Message, ex);
            return new NegocioException("Ocurrió un error inesperado: " + ex.Message, ex);
        }
    }
}
