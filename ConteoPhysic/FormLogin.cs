using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.DirectoryServices.AccountManagement;
using System.Windows.Forms;

namespace ConteoPhysic
{
    public partial class FormLogin : Form
    {
        readonly string _cs = ConfigurationManager
            .ConnectionStrings["DBConnectionString"].ConnectionString;

        public FormLogin()
        {
            InitializeComponent();
            txtPass.UseSystemPasswordChar = true;
        }

        private void btnLogin_Click(object sender, EventArgs e)
        {
            var user = txtUser.Text.Trim();
            var pass = txtPass.Text;

            if (string.IsNullOrWhiteSpace(user) || string.IsNullOrWhiteSpace(pass))
            {
                MessageBox.Show("Ingresa usuario y contraseña.");
                return;
            }

            // 1) Validar con Active Directory
            if (!ValidateAdLogin(user, pass))
            {
                MessageBox.Show("Usuario o contraseña incorrectos (Active Directory).");
                return;
            }

            try
            {
                // 2) Llamar SP para verificar permisos y traer datos
                string empId = null;
                using (var con = new SqlConnection(_cs))
                using (var cmd = new SqlCommand("dbo.spGPI_InvInLogIn", con))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    cmd.Parameters.Add("@Logon", SqlDbType.NVarChar, 25).Value = user;
                    cmd.Parameters.Add("@pass", SqlDbType.NVarChar, 25).Value = pass; // el SP no la usa pero la pide

                    con.Open();
                    var o = cmd.ExecuteScalar();
                    empId = o?.ToString();
                }

                if (string.IsNullOrEmpty(empId))
                {
                    MessageBox.Show("No tienes permisos para este módulo o el usuario está inactivo.");
                    return;
                }

                // 3) Traer más info del usuario
                DataRow info;
                using (var con = new SqlConnection(_cs))
                using (var da = new SqlDataAdapter(@"
                    SELECT USU_EmpID, USU_UserLog, USU_TypeAut, USU_Status, USU_UserPLant
                    FROM GPI_InvIn_Usuarios
                    WHERE USU_EmpID = @empId AND USU_Status = 1;", con))
                {
                    da.SelectCommand.Parameters.Add("@empId", SqlDbType.NVarChar, 10).Value = empId;
                    var dt = new DataTable();
                    da.Fill(dt);
                    if (dt.Rows.Count == 0)
                    {
                        MessageBox.Show("No se encontró información del usuario.");
                        return;
                    }
                    info = dt.Rows[0];

                    
                }

                // 4) Guardar sesión
                Session.LogonName = user;
                Session.Sucursal = info["USU_UserPLant"].ToString();
                Session.TypeAut = info["USU_TypeAut"].ToString();

                // 5) Indicar éxito al Program.cs
                this.DialogResult = DialogResult.OK;
                this.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error de login: " + ex.Message);
            }
        }

        private bool ValidateAdLogin(string username, string password)
        {
            var domain = ConfigurationManager.AppSettings["AD_Domain"];
            var container = ConfigurationManager.AppSettings["AD_Container"]; // puede ser null

            try
            {
                using (var context = string.IsNullOrWhiteSpace(container)
                    ? new PrincipalContext(ContextType.Domain, domain)
                    : new PrincipalContext(ContextType.Domain, domain, container))
                {
                    return context.ValidateCredentials(username, password, ContextOptions.Negotiate);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error validando en Active Directory: " + ex.Message);
                return false;
            }
        }

        private void btnSalir_Click(object sender, EventArgs e)
        {
            this.DialogResult = DialogResult.Cancel;
            this.Close();
        }
    }
}
