using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace ConteoPhysic
{
    public partial class FormMain : Form
    {
        public FormMain()
        {
            InitializeComponent();
            Text = $"Módulo Principal - {Session.LogonName} (Planta {Session.Sucursal}, Tipo {Session.TypeAut})";
        }

        private void btnSalir_Click(object sender, EventArgs e)
        {
            this.Hide();
            using (var login = new FormLogin())
            {
                var result = login.ShowDialog();
                if (result == DialogResult.OK)
                {
                    // usuario válido → reabrir FormMain
                    this.Show();
                }
                else
                {
                    // cancelar → salir de la app
                    this.Close();
                }
            }
        }
    }
}
