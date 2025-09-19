using System.Windows.Forms;
using System.Drawing;

namespace ConteoPhysic
{
    partial class ucReportes
    {
        private System.ComponentModel.IContainer components = null;

        // Controles de UI (creados por el diseñador)
        private FlowLayoutPanel topPanel;
        private Label lblMaster;
        private ComboBox cboConteo;
        private Label lblTipo;
        private ComboBox cboTipo;
        private Button btnGenerar;
        private DataGridView dgv;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
                components.Dispose();
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            this.topPanel = new System.Windows.Forms.FlowLayoutPanel();
            this.lblMaster = new System.Windows.Forms.Label();
            this.cboConteo = new System.Windows.Forms.ComboBox();
            this.lblTipo = new System.Windows.Forms.Label();
            this.cboTipo = new System.Windows.Forms.ComboBox();
            this.btnGenerar = new System.Windows.Forms.Button();
            this.dgv = new System.Windows.Forms.DataGridView();
            this.btnExportar = new System.Windows.Forms.Button();
            this.topPanel.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dgv)).BeginInit();
            this.SuspendLayout();
            // 
            // topPanel
            // 
            this.topPanel.AutoScroll = true;
            this.topPanel.Controls.Add(this.lblMaster);
            this.topPanel.Controls.Add(this.cboConteo);
            this.topPanel.Controls.Add(this.lblTipo);
            this.topPanel.Controls.Add(this.cboTipo);
            this.topPanel.Controls.Add(this.btnGenerar);
            this.topPanel.Controls.Add(this.btnExportar);
            this.topPanel.Dock = System.Windows.Forms.DockStyle.Top;
            this.topPanel.Location = new System.Drawing.Point(0, 0);
            this.topPanel.Name = "topPanel";
            this.topPanel.Padding = new System.Windows.Forms.Padding(8);
            this.topPanel.Size = new System.Drawing.Size(1855, 44);
            this.topPanel.TabIndex = 1;
            this.topPanel.WrapContents = false;
            // 
            // lblMaster
            // 
            this.lblMaster.AutoSize = true;
            this.lblMaster.Location = new System.Drawing.Point(11, 8);
            this.lblMaster.Name = "lblMaster";
            this.lblMaster.Padding = new System.Windows.Forms.Padding(0, 10, 8, 0);
            this.lblMaster.Size = new System.Drawing.Size(105, 26);
            this.lblMaster.TabIndex = 0;
            this.lblMaster.Text = "Master Conteo:";
            // 
            // cboConteo
            // 
            this.cboConteo.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboConteo.Location = new System.Drawing.Point(122, 11);
            this.cboConteo.Name = "cboConteo";
            this.cboConteo.Size = new System.Drawing.Size(220, 24);
            this.cboConteo.TabIndex = 1;
            // 
            // lblTipo
            // 
            this.lblTipo.AutoSize = true;
            this.lblTipo.Location = new System.Drawing.Point(348, 8);
            this.lblTipo.Name = "lblTipo";
            this.lblTipo.Padding = new System.Windows.Forms.Padding(16, 10, 8, 0);
            this.lblTipo.Size = new System.Drawing.Size(133, 26);
            this.lblTipo.TabIndex = 2;
            this.lblTipo.Text = "Tipo de Reporte:";
            // 
            // cboTipo
            // 
            this.cboTipo.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboTipo.Location = new System.Drawing.Point(487, 11);
            this.cboTipo.Name = "cboTipo";
            this.cboTipo.Size = new System.Drawing.Size(380, 24);
            this.cboTipo.TabIndex = 3;
            // 
            // btnGenerar
            // 
            this.btnGenerar.Location = new System.Drawing.Point(873, 11);
            this.btnGenerar.Name = "btnGenerar";
            this.btnGenerar.Size = new System.Drawing.Size(75, 23);
            this.btnGenerar.TabIndex = 4;
            this.btnGenerar.Text = "Generar";
            // 
            // dgv
            // 
            this.dgv.AutoSizeColumnsMode = System.Windows.Forms.DataGridViewAutoSizeColumnsMode.Fill;
            this.dgv.ColumnHeadersHeight = 29;
            this.dgv.Dock = System.Windows.Forms.DockStyle.Fill;
            this.dgv.Location = new System.Drawing.Point(0, 44);
            this.dgv.Name = "dgv";
            this.dgv.ReadOnly = true;
            this.dgv.RowHeadersWidth = 51;
            this.dgv.Size = new System.Drawing.Size(1855, 881);
            this.dgv.TabIndex = 0;
            // 
            // btnExportar
            // 
            this.btnExportar.Location = new System.Drawing.Point(954, 11);
            this.btnExportar.Name = "btnExportar";
            this.btnExportar.Size = new System.Drawing.Size(75, 23);
            this.btnExportar.TabIndex = 5;
            this.btnExportar.Text = "export";
            this.btnExportar.Click += new System.EventHandler(this.btnExportar_Click);
            // 
            // ucReportes
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(8F, 16F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.Controls.Add(this.dgv);
            this.Controls.Add(this.topPanel);
            this.Name = "ucReportes";
            this.Size = new System.Drawing.Size(1855, 925);
            this.topPanel.ResumeLayout(false);
            this.topPanel.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dgv)).EndInit();
            this.ResumeLayout(false);

        }

        private Button btnExportar;
    }
}
