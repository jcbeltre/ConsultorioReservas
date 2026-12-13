namespace Consultorio.Entidades
{
    public static class Roles
    {
        public const string Administrador = "Administrador";
        public const string Cliente = "Cliente";
        public static readonly string[] Todos = { Administrador, Cliente };
    }

    public static class EstadosReserva
    {
        public const string Confirmada = "Confirmada";
        public const string Cancelada = "Cancelada";
        public const string Completada = "Completada";
        public static readonly string[] Todos = { Confirmada, Cancelada, Completada };
    }
}
