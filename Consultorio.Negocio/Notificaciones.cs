using System;
using System.Configuration;
using System.Net;
using System.Net.Mail;
using System.Text;
using System.Threading.Tasks;
using Consultorio.Entidades;

namespace Consultorio.Negocio
{
    public interface INotificador
    {
        /// <summary>Envía la notificación. Devuelve null si todo salió bien o el mensaje de error.</summary>
        Task<string> EnviarAsync(Reserva reserva, string accion);
    }

    /// <summary>
    /// PATRÓN FACTORY: decide qué notificador usar según App.config
    /// (correo real por SMTP o uno vacío si el envío está deshabilitado).
    /// </summary>
    public static class NotificadorFactory
    {
        public static INotificador Crear()
        {
            bool habilitado;
            bool.TryParse(ConfigurationManager.AppSettings["Smtp.Habilitado"], out habilitado);
            return habilitado ? (INotificador)new CorreoNotificador() : new NotificadorDeshabilitado();
        }
    }

    public class NotificadorDeshabilitado : INotificador
    {
        public Task<string> EnviarAsync(Reserva reserva, string accion) =>
            Task.FromResult("El envío de correos está deshabilitado (Smtp.Habilitado=false en App.config).");
    }

    /// <summary>Envía correos con System.Net.Mail.SmtpClient leyendo credenciales de App.config.</summary>
    public class CorreoNotificador : INotificador
    {
        public async Task<string> EnviarAsync(Reserva r, string accion)
        {
            if (r == null || string.IsNullOrWhiteSpace(r.Correo)) return "La reserva no tiene correo de destino.";
            try
            {
                var cfg = ConfigurationManager.AppSettings;
                int puerto;
                int.TryParse(cfg["Smtp.Puerto"], out puerto);
                bool ssl;
                bool.TryParse(cfg["Smtp.Ssl"], out ssl);

                using (var cliente = new SmtpClient(cfg["Smtp.Servidor"], puerto == 0 ? 587 : puerto))
                using (var msg = new MailMessage())
                {
                    cliente.EnableSsl = ssl;
                    cliente.DeliveryMethod = SmtpDeliveryMethod.Network;
                    if (!string.IsNullOrEmpty(cfg["Smtp.Usuario"]))
                    {
                        cliente.UseDefaultCredentials = false;
                        cliente.Credentials = new NetworkCredential(cfg["Smtp.Usuario"], cfg["Smtp.Contrasena"]);
                    }

                    msg.From = new MailAddress(cfg["Smtp.Remitente"] ?? cfg["Smtp.Usuario"], cfg["Smtp.NombreRemitente"] ?? "Consultorio");
                    msg.To.Add(new MailAddress(r.Correo, r.Usuario));
                    msg.Subject = "Reserva #" + r.IdReserva + " " + accion.ToLower() + " - " + r.Servicio;
                    msg.IsBodyHtml = true;
                    msg.BodyEncoding = Encoding.UTF8;
                    msg.SubjectEncoding = Encoding.UTF8;
                    msg.Body = CrearCuerpo(r, accion);

                    await cliente.SendMailAsync(msg);
                }
                return null;
            }
            catch (Exception ex)
            {
                return "No se pudo enviar el correo: " + ex.Message;
            }
        }

        private static string CrearCuerpo(Reserva r, string accion)
        {
            var color = r.Estado == EstadosReserva.Cancelada ? "#c0392b" : "#0f766e";
            return
                "<div style='font-family:Segoe UI,Arial;max-width:520px;border:1px solid #ddd;border-radius:8px;overflow:hidden'>" +
                "<div style='background:" + color + ";color:#fff;padding:16px 20px;font-size:18px'>Reserva " + WebUtilityEncode(accion.ToLower()) + "</div>" +
                "<div style='padding:20px;color:#222'>" +
                "<p>Hola <b>" + WebUtilityEncode(r.Usuario) + "</b>, estos son los detalles de su cita:</p>" +
                "<table style='border-collapse:collapse;width:100%'>" +
                Fila("N.º de reserva", "#" + r.IdReserva) +
                Fila("Servicio", r.Servicio) +
                Fila("Fecha", r.FechaHora.ToString("dddd dd/MM/yyyy")) +
                Fila("Hora", r.FechaHora.ToString("hh:mm tt") + " - " + r.FechaHoraFin.ToString("hh:mm tt")) +
                Fila("Duración", r.Duracion + " minutos") +
                Fila("Precio", "RD$ " + r.Precio.ToString("N2")) +
                Fila("Estado", r.Estado) +
                "</table><p style='color:#666;font-size:12px;margin-top:18px'>Este es un mensaje automático del sistema de reservas del consultorio.</p>" +
                "</div></div>";
        }

        private static string Fila(string k, string v) =>
            "<tr><td style='padding:6px 0;color:#666;width:40%'>" + k + "</td><td style='padding:6px 0'><b>" + WebUtilityEncode(v) + "</b></td></tr>";

        private static string WebUtilityEncode(string s) => WebUtility.HtmlEncode(s ?? "");
    }
}
