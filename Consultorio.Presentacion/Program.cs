using System;
using System.Globalization;
using System.Net;
using System.Threading;
using System.Windows.Forms;
using Consultorio.Presentacion.Formularios;

namespace Consultorio.Presentacion
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            // Formato dominicano: fechas dd/MM/yyyy y moneda RD$
            var cultura = new CultureInfo("es-DO");
            cultura.NumberFormat.CurrencySymbol = "RD$";
            Thread.CurrentThread.CurrentCulture = cultura;
            Thread.CurrentThread.CurrentUICulture = cultura;
            CultureInfo.DefaultThreadCurrentCulture = cultura;
            CultureInfo.DefaultThreadCurrentUICulture = cultura;

            // TLS 1.2 para SMTP (Gmail/Outlook)
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += (s, e) => Tema.MostrarError(null, e.Exception);

            // Ciclo: Login -> Principal -> (cerrar sesión) -> Login ...
            while (true)
            {
                using (var login = new FrmLogin())
                {
                    if (login.ShowDialog() != DialogResult.OK) break;
                }
                using (var principal = new FrmPrincipal())
                {
                    principal.ShowDialog();
                    if (!principal.CerroSesion) break;
                }
            }
        }
    }
}
