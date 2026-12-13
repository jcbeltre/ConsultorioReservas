namespace Consultorio.Entidades
{
    /// <summary>Entidad POCO que representa a un usuario del sistema.</summary>
    public class Usuario
    {
        public int IdUsuario { get; set; }
        public string Nombre { get; set; }
        public string Correo { get; set; }
        /// <summary>Hash SHA-256 de la contraseña (nunca texto plano).</summary>
        public string Contrasena { get; set; }
        public string Rol { get; set; }
        public bool Estado { get; set; }

        public bool EsAdministrador => Rol == Roles.Administrador;
        public string EstadoTexto => Estado ? "Activo" : "Inactivo";

        public override string ToString() => Nombre + " (" + Correo + ")";
    }
}
