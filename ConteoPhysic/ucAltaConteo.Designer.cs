using System.Drawing;
using System.Windows.Forms;

namespace ConteoPhysic
{
    partial class ucAltaConteo
    {
        private System.ComponentModel.IContainer components = null;
        private DataGridView dgvConteos;

        private Button btnRefrescar;
        private Button btnFinalizar;
        private CheckBox chkActivoUI;
        private Label label1;
        private TextBox txtDescripcion;
        private Label lblDescripcion;
        private Panel topBar;

        // Declaración (arriba con el resto)
        private Label lblDescripcionHint;


        // NUEVOS / RENOMBRADOS
        private Button btnNuevo;
        private Button btnCrearGuardar;  // ← fusión Crear/Guardar

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null)) components.Dispose();
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            this.dgvConteos = new System.Windows.Forms.DataGridView();
            this.btnRefrescar = new System.Windows.Forms.Button();
            this.btnFinalizar = new System.Windows.Forms.Button();
            this.chkActivoUI = new System.Windows.Forms.CheckBox();
            this.label1 = new System.Windows.Forms.Label();
            this.txtDescripcion = new System.Windows.Forms.TextBox();
            this.lblDescripcion = new System.Windows.Forms.Label();
            this.topBar = new System.Windows.Forms.Panel();
            this.btnNuevo = new System.Windows.Forms.Button();
            this.btnCrearGuardar = new System.Windows.Forms.Button();
            ((System.ComponentModel.ISupportInitialize)(this.dgvConteos)).BeginInit();
            this.topBar.SuspendLayout();
            this.SuspendLayout();
            // 
            // dgvConteos
            // 
            this.dgvConteos.ColumnHeadersHeight = 29;
            this.dgvConteos.Location = new System.Drawing.Point(10, 78);
            this.dgvConteos.Margin = new System.Windows.Forms.Padding(2);
            this.dgvConteos.Name = "dgvConteos";
            this.dgvConteos.RowHeadersWidth = 51;
            this.dgvConteos.Size = new System.Drawing.Size(1344, 648);
            this.dgvConteos.TabIndex = 0;
            // 
            // btnRefrescar
            // 
            this.btnRefrescar.Location = new System.Drawing.Point(810, 13);
            this.btnRefrescar.Margin = new System.Windows.Forms.Padding(2);
            this.btnRefrescar.Name = "btnRefrescar";
            this.btnRefrescar.Size = new System.Drawing.Size(88, 33);
            this.btnRefrescar.TabIndex = 7;
            this.btnRefrescar.Text = "Refrescar";
            // 
            // btnFinalizar
            // 
            this.btnFinalizar.Location = new System.Drawing.Point(698, 12);
            this.btnFinalizar.Margin = new System.Windows.Forms.Padding(2);
            this.btnFinalizar.Name = "btnFinalizar";
            this.btnFinalizar.Size = new System.Drawing.Size(108, 33);
            this.btnFinalizar.TabIndex = 6;
            this.btnFinalizar.Text = "Finalizar Conteo";
            // 



            // lblDescripcionHint (leyenda obligatoria)
            this.lblDescripcionHint = new System.Windows.Forms.Label();
            this.lblDescripcionHint.AutoSize = true;
            this.lblDescripcionHint.ForeColor = System.Drawing.Color.Firebrick;
            this.lblDescripcionHint.Font = new System.Drawing.Font("Segoe UI", 8F, System.Drawing.FontStyle.Regular);
            this.lblDescripcionHint.Location = new System.Drawing.Point(109, 41); // justo debajo del textbox
            this.lblDescripcionHint.Name = "lblDescripcionHint";
            this.lblDescripcionHint.Size = new System.Drawing.Size(180, 13);
            this.lblDescripcionHint.TabIndex = 14;
            this.lblDescripcionHint.Text = "La descripción es obligatoria.";
            this.lblDescripcionHint.Visible = false;

            // Asegúrate de agregarlo al panel topBar
            this.topBar.Controls.Add(this.lblDescripcionHint);




            // chkActivoUI
            // 
            this.chkActivoUI.Location = new System.Drawing.Point(479, 17);
            this.chkActivoUI.Margin = new System.Windows.Forms.Padding(2);
            this.chkActivoUI.Name = "chkActivoUI";
            this.chkActivoUI.Size = new System.Drawing.Size(21, 20);
            this.chkActivoUI.TabIndex = 3;
            // 
            // label1
            // 
            this.label1.Location = new System.Drawing.Point(413, 17);
            this.label1.Margin = new System.Windows.Forms.Padding(2, 0, 2, 0);
            this.label1.Name = "label1";
            this.label1.Size = new System.Drawing.Size(60, 19);
            this.label1.TabIndex = 12;
            this.label1.Text = "ACTIVO:";
            // 
            // txtDescripcion
            // 
            this.txtDescripcion.Location = new System.Drawing.Point(109, 19);
            this.txtDescripcion.Margin = new System.Windows.Forms.Padding(2);
            this.txtDescripcion.Name = "txtDescripcion";
            this.txtDescripcion.Size = new System.Drawing.Size(296, 20);
            this.txtDescripcion.TabIndex = 2;
            // 
            // lblDescripcion
            // 
            this.lblDescripcion.Location = new System.Drawing.Point(10, 21);
            this.lblDescripcion.Margin = new System.Windows.Forms.Padding(2, 0, 2, 0);
            this.lblDescripcion.Name = "lblDescripcion";
            this.lblDescripcion.Size = new System.Drawing.Size(95, 19);
            this.lblDescripcion.TabIndex = 0;
            this.lblDescripcion.Text = "Descripción:";
            // 
            // topBar
            // 
            this.topBar.AutoScroll = true;
            this.topBar.Controls.Add(this.btnNuevo);
            this.topBar.Controls.Add(this.btnCrearGuardar);
            this.topBar.Controls.Add(this.lblDescripcion);
            this.topBar.Controls.Add(this.txtDescripcion);
            this.topBar.Controls.Add(this.label1);
            this.topBar.Controls.Add(this.chkActivoUI);
            this.topBar.Controls.Add(this.btnFinalizar);
            this.topBar.Controls.Add(this.btnRefrescar);
            this.topBar.Dock = System.Windows.Forms.DockStyle.Top;
            this.topBar.Location = new System.Drawing.Point(0, 0);
            this.topBar.Margin = new System.Windows.Forms.Padding(2);
            this.topBar.Name = "topBar";
            this.topBar.Padding = new System.Windows.Forms.Padding(6);
            this.topBar.Size = new System.Drawing.Size(1411, 83);
            this.topBar.TabIndex = 1;
            // 
            // btnNuevo
            // 
            this.btnNuevo.Location = new System.Drawing.Point(603, 13);
            this.btnNuevo.Margin = new System.Windows.Forms.Padding(2);
            this.btnNuevo.Name = "btnNuevo";
            this.btnNuevo.Size = new System.Drawing.Size(88, 33);
            this.btnNuevo.TabIndex = 5;
            this.btnNuevo.Text = "Nuevo";
            // 
            // btnCrearGuardar
            // 
            this.btnCrearGuardar.Location = new System.Drawing.Point(507, 13);
            this.btnCrearGuardar.Margin = new System.Windows.Forms.Padding(2);
            this.btnCrearGuardar.Name = "btnCrearGuardar";
            this.btnCrearGuardar.Size = new System.Drawing.Size(92, 33);
            this.btnCrearGuardar.TabIndex = 4;
            this.btnCrearGuardar.Text = "Crear";
            // 
            // ucAltaConteo
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.Controls.Add(this.dgvConteos);
            this.Controls.Add(this.topBar);
            this.Margin = new System.Windows.Forms.Padding(2);
            this.Name = "ucAltaConteo";
            this.Size = new System.Drawing.Size(1411, 778);
            ((System.ComponentModel.ISupportInitialize)(this.dgvConteos)).EndInit();
            this.topBar.ResumeLayout(false);
            this.topBar.PerformLayout();
            this.ResumeLayout(false);

        }
    }
}
