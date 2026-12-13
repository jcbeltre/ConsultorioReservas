using System;
using System.Configuration;
using System.Drawing;
using System.Windows.Forms;
using Consultorio.Negocio;

namespace Consultorio.Presentacion.Formularios
{
    /// <summary>Autenticación. Solo captura datos y delega en UsuarioService (sin SQL aquí).</summary>
    public class FrmLogin : Form
    {
        private readonly UsuarioService _usuarios = new UsuarioService();
        private readonly TextBox txtCorreo, txtContrasena;
        private readonly ErrorProvider errores = new ErrorProvider { BlinkStyle = ErrorBlinkStyle.NeverBlink };
        private readonly Button btnIngresar;

        public FrmLogin()
        {
            Tema.AplicarFormulario(this);
            Text = "Iniciar sesión";
            ClientSize = new Size(820, 480);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;

            // ---- Panel de marca (izquierda) ----
            var marca = new Panel { Dock = DockStyle.Left, Width = 340, BackColor = Tema.PrimarioOscuro };
            marca.Paint += (s, e) =>
            {
                var g = e.Graphics;
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                using (var b = new SolidBrush(Tema.Primario)) g.FillEllipse(b, 120, 70, 100, 100);
                using (var b = new SolidBrush(Color.White))
                {
                    g.FillRectangle(b, 160, 92, 20, 56);   // cruz médica
                    g.FillRectangle(b, 142, 110, 56, 20);
                }
            };
            var nombre = ConfigurationManager.AppSettings["Consultorio.Nombre"] ?? "Consultorio Médico";
            marca.Controls.Add(new Label
            {
                Text = nombre, ForeColor = Color.White, Font = Tema.Subtitulo, TextAlign = ContentAlignment.MiddleCenter,
                Bounds = new Rectangle(20, 190, 300, 50)
            });
            marca.Controls.Add(new Label
            {
                Text = "Sistema de reservas de citas.\nAgende, reprograme o cancele sus consultas\nsin choques de horario.",
                ForeColor = Tema.PrimarioClaro, Font = Tema.Normal, TextAlign = ContentAlignment.TopCenter,
                Bounds = new Rectangle(20, 245, 300, 80)
            });

            // ---- Formulario (derecha) ----
            var cuerpo = new Panel { Dock = DockStyle.Fill, BackColor = Tema.Tarjeta, Padding = new Padding(60, 50, 60, 20) };
            var col = Tema.ColumnaCampos();
            col.AutoScroll = false;
            cuerpo.Controls.Add(col);

            col.Controls.Add(new Label { Text = "Bienvenido", Font = Tema.Titulo, ForeColor = Tema.Texto, AutoSize = true });
            col.Controls.Add(new Label { Text = "Ingrese sus credenciales para continuar", ForeColor = Tema.TextoSuave, AutoSize = true, Margin = new Padding(2, 0, 0, 16) });

            txtCorreo = Tema.Campo(col, "Correo electrónico", Tema.Texto_(120), 330);
            txtContrasena = Tema.Campo(col, "Contraseña", Tema.Texto_(50), 330);
            txtContrasena.UseSystemPasswordChar = true;

            var chkVer = new CheckBox { Text = "Mostrar contraseña", AutoSize = true, ForeColor = Tema.TextoSuave, Margin = new Padding(0, 4, 0, 14) };
            chkVer.CheckedChanged += (s, e) => txtContrasena.UseSystemPasswordChar = !chkVer.Checked;
            col.Controls.Add(chkVer);

            btnIngresar = Tema.Boton("Iniciar sesión", Tema.Primario, Ingresar, 330);
            btnIngresar.Height = 42;
            col.Controls.Add(btnIngresar);

            var lnk = new LinkLabel { Text = "¿Paciente nuevo? Crear una cuenta", AutoSize = true, LinkColor = Tema.Primario, Margin = new Padding(70, 12, 0, 0) };
            lnk.LinkClicked += (s, e) => Registrar();
            col.Controls.Add(lnk);

            col.Controls.Add(new Label
            {
                Text = "Demo: admin@consultorio.com / Admin123*\n",
                ForeColor = Tema.TextoSuave, Font = Tema.Pequena, AutoSize = true, Margin = new Padding(0, 26, 0, 0)
            });

            Controls.Add(cuerpo);
            Controls.Add(marca);
            AcceptButton = btnIngresar;
        }

        private void Ingresar(object sender, EventArgs e)
        {
            errores.Clear();
            if (string.IsNullOrWhiteSpace(txtCorreo.Text)) { errores.SetError(txtCorreo, "Ingrese su correo"); txtCorreo.Focus(); return; }
            if (string.IsNullOrEmpty(txtContrasena.Text)) { errores.SetError(txtContrasena, "Ingrese su contraseña"); txtContrasena.Focus(); return; }

            try
            {
                Cursor = Cursors.WaitCursor;
                btnIngresar.Enabled = false;
                _usuarios.IniciarSesion(txtCorreo.Text, txtContrasena.Text);
                DialogResult = DialogResult.OK;
                Close();
            }
            catch (Exception ex)
            {
                Tema.MostrarError(this, ex);
                txtContrasena.SelectAll();
                txtContrasena.Focus();
            }
            finally
            {
                Cursor = Cursors.Default;
                btnIngresar.Enabled = true;
            }
        }

        private void InitializeComponent()
        {
            this.SuspendLayout();
            // 
            // FrmLogin
            // 
            this.ClientSize = new System.Drawing.Size(282, 253);
            this.Name = "FrmLogin";
            this.Load += new System.EventHandler(this.FrmLogin_Load);
            this.ResumeLayout(false);

        }

        private void FrmLogin_Load(object sender, EventArgs e)
        {

        }

        private void Registrar()
        {
            using (var frm = new FrmRegistro())
            {
                if (frm.ShowDialog(this) == DialogResult.OK)
                {
                    txtCorreo.Text = frm.CorreoRegistrado;
                    txtContrasena.Clear();
                    txtContrasena.Focus();
                }
            }
        }
    }
}
