using System;
using System.Drawing;
using System.Windows.Forms;
using Consultorio.Negocio;

namespace Consultorio.Presentacion.Formularios
{
    /// <summary>Registro rápido de pacientes (rol Cliente).</summary>
    public class FrmRegistro : Form
    {
        private readonly UsuarioService _usuarios = new UsuarioService();
        private readonly TextBox txtNombre, txtCorreo, txtContrasena, txtConfirmar;
        private readonly ErrorProvider errores = new ErrorProvider { BlinkStyle = ErrorBlinkStyle.NeverBlink };

        public string CorreoRegistrado { get; private set; }

        public FrmRegistro()
        {
            Tema.AplicarFormulario(this);
            Text = "Crear cuenta de paciente";
            ClientSize = new Size(420, 470);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;

            var tarjeta = Tema.CrearTarjeta();
            tarjeta.Padding = new Padding(40, 24, 30, 16);
            var col = Tema.ColumnaCampos();
            tarjeta.Controls.Add(col);

            col.Controls.Add(new Label { Text = "Nueva cuenta", Font = Tema.Titulo, ForeColor = Tema.Texto, AutoSize = true });
            txtNombre = Tema.Campo(col, "Nombre completo", Tema.Texto_(100), 320);
            txtCorreo = Tema.Campo(col, "Correo electrónico", Tema.Texto_(120), 320);
            txtContrasena = Tema.Campo(col, "Contraseña (mín. 6, letras y números)", Tema.Texto_(50), 320);
            txtConfirmar = Tema.Campo(col, "Confirmar contraseña", Tema.Texto_(50), 320);
            txtContrasena.UseSystemPasswordChar = txtConfirmar.UseSystemPasswordChar = true;

            var botones = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0, 18, 0, 0) };
            var btnGuardar = Tema.Boton("Registrarme", Tema.Primario, Guardar, 155);
            botones.Controls.Add(btnGuardar);
            botones.Controls.Add(Tema.BotonSecundario("Cancelar", (s, e) => Close(), 155));
            col.Controls.Add(botones);

            Controls.Add(tarjeta);
            AcceptButton = btnGuardar;
        }

        private void Guardar(object sender, EventArgs e)
        {
            errores.Clear();
            bool ok = true;
            if (txtNombre.Text.Trim().Length < 3) { errores.SetError(txtNombre, "Mínimo 3 caracteres"); ok = false; }
            if (!Seguridad.CorreoValido(txtCorreo.Text)) { errores.SetError(txtCorreo, "Correo no válido"); ok = false; }
            if (!Seguridad.ContrasenaSegura(txtContrasena.Text)) { errores.SetError(txtContrasena, "Mínimo 6 caracteres con letras y números"); ok = false; }
            if (txtConfirmar.Text != txtContrasena.Text) { errores.SetError(txtConfirmar, "No coincide"); ok = false; }
            if (!ok) return;

            try
            {
                _usuarios.RegistrarCliente(txtNombre.Text, txtCorreo.Text, txtContrasena.Text, txtConfirmar.Text);
                CorreoRegistrado = txtCorreo.Text.Trim().ToLowerInvariant();
                Tema.Exito_(this, "Cuenta creada correctamente. Ya puede iniciar sesión.");
                DialogResult = DialogResult.OK;
                Close();
            }
            catch (Exception ex) { Tema.MostrarError(this, ex); }
        }
    }
}
