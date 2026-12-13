using System;
using System.Collections.Generic;
using System.Configuration;
using System.Drawing;
using System.Windows.Forms;
using Consultorio.Entidades;
using Consultorio.Negocio;

namespace Consultorio.Presentacion.Formularios
{
    /// <summary>Menú principal. Muestra el usuario conectado y habilita/oculta opciones según el rol.</summary>
    public class FrmPrincipal : Form
    {
        private readonly Panel contenido;
        private readonly List<Button> menu = new List<Button>();
        private Form actual;

        public bool CerroSesion { get; private set; }

        public FrmPrincipal()
        {
            Tema.AplicarFormulario(this);
            var usuario = SesionActiva.Instancia.Usuario;
            bool admin = SesionActiva.Instancia.EsAdministrador;

            Text = (ConfigurationManager.AppSettings["Consultorio.Nombre"] ?? "Consultorio") + " - " + usuario.Nombre;
            Size = new Size(1320, 800);
            MinimumSize = new Size(1150, 700);
            StartPosition = FormStartPosition.CenterScreen;
            WindowState = FormWindowState.Maximized;

            // ---------- Barra lateral ----------
            var lateral = new Panel { Dock = DockStyle.Left, Width = 230, BackColor = Tema.PrimarioOscuro };
            var logo = new Label
            {
                Text = "✚  Salud Plus", Font = new Font("Segoe UI Semibold", 15f), ForeColor = Color.White,
                Dock = DockStyle.Top, Height = 70, TextAlign = ContentAlignment.MiddleCenter
            };
            var opciones = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false,
                Padding = new Padding(10, 10, 0, 0)
            };

            AgregarMenu(opciones, "🏠   Inicio", () => new FrmInicio());
            AgregarMenu(opciones, "📅   Reservas", () => new FrmReservas());
            if (admin)
            {
                AgregarMenu(opciones, "🩺   Servicios", () => new FrmServicios());
                AgregarMenu(opciones, "👥   Usuarios", () => new FrmUsuarios());
            }
            AgregarMenu(opciones, admin ? "📊   Reportes" : "📊   Mi historial", () => new FrmReportes());

            var salir = new Button
            {
                Text = "↩   Cerrar sesión", Dock = DockStyle.Bottom, Height = 48, FlatStyle = FlatStyle.Flat,
                ForeColor = Color.White, BackColor = Tema.PrimarioOscuro, Font = Tema.Negrita,
                TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(20, 0, 0, 0), Cursor = Cursors.Hand
            };
            salir.FlatAppearance.BorderSize = 0;
            salir.FlatAppearance.MouseOverBackColor = Tema.Peligro;
            salir.Click += (s, e) => CerrarSesion();

            lateral.Controls.Add(opciones);
            lateral.Controls.Add(logo);
            lateral.Controls.Add(salir);

            // ---------- Barra superior con usuario y rol ----------
            var superior = new Panel { Dock = DockStyle.Top, Height = 56, BackColor = Tema.Tarjeta };
            superior.Paint += (s, e) => { using (var p = new Pen(Tema.Borde)) e.Graphics.DrawLine(p, 0, superior.Height - 1, superior.Width, superior.Height - 1); };
            var info = new FlowLayoutPanel { Dock = DockStyle.Right, AutoSize = true, Padding = new Padding(0, 14, 20, 0), WrapContents = false };
            info.Controls.Add(new Label { Text = "👤 " + usuario.Nombre, AutoSize = true, Font = Tema.Negrita, ForeColor = Tema.Texto, Margin = new Padding(0, 3, 10, 0) });
            info.Controls.Add(new Label
            {
                Text = " " + usuario.Rol + " ", AutoSize = true, Font = Tema.Pequena, ForeColor = Color.White,
                BackColor = admin ? Tema.Advertencia : Tema.Primario, Padding = new Padding(6, 3, 6, 3)
            });
            var fecha = new Label
            {
                Text = DateTime.Now.ToString("dddd, dd 'de' MMMM 'de' yyyy"), Dock = DockStyle.Left, AutoSize = false, Width = 400,
                TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(20, 0, 0, 0), ForeColor = Tema.TextoSuave
            };
            superior.Controls.Add(fecha);
            superior.Controls.Add(info);

            contenido = new Panel { Dock = DockStyle.Fill, BackColor = Tema.Fondo };

            Controls.Add(contenido);
            Controls.Add(superior);
            Controls.Add(lateral);

            Load += (s, e) => menu[0].PerformClick();
        }

        private void AgregarMenu(FlowLayoutPanel panel, string texto, Func<Form> crear)
        {
            var b = new Button
            {
                Text = texto, Width = 210, Height = 46, FlatStyle = FlatStyle.Flat, ForeColor = Color.FromArgb(204, 251, 241),
                BackColor = Tema.PrimarioOscuro, Font = new Font("Segoe UI", 10.5f), TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(12, 0, 0, 0), Margin = new Padding(0, 0, 0, 4), Cursor = Cursors.Hand
            };
            b.FlatAppearance.BorderSize = 0;
            b.FlatAppearance.MouseOverBackColor = Color.FromArgb(19, 100, 94);
            b.Click += (s, e) =>
            {
                foreach (var m in menu) { m.BackColor = Tema.PrimarioOscuro; m.ForeColor = Color.FromArgb(204, 251, 241); }
                b.BackColor = Tema.Primario;
                b.ForeColor = Color.White;
                Abrir(crear());
            };
            menu.Add(b);
            panel.Controls.Add(b);
        }

        /// <summary>Muestra un formulario hijo incrustado en el panel de contenido.</summary>
        private void Abrir(Form frm)
        {
            if (actual != null) { actual.Close(); actual.Dispose(); }
            actual = frm;
            frm.TopLevel = false;
            frm.FormBorderStyle = FormBorderStyle.None;
            frm.Dock = DockStyle.Fill;
            contenido.Controls.Clear();
            contenido.Controls.Add(frm);
            frm.Show();
        }

        private void CerrarSesion()
        {
            if (!Tema.Confirmar(this, "¿Desea cerrar la sesión?")) return;
            new UsuarioService().CerrarSesion();
            CerroSesion = true;
            Close();
        }
    }
}
