<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()> _
Partial Class frmEnvironment
   Inherits System.Windows.Forms.Form

   'Form overrides dispose to clean up the component list.
   <System.Diagnostics.DebuggerNonUserCode()> _
   Protected Overrides Sub Dispose(ByVal disposing As Boolean)
      Try
         If disposing AndAlso components IsNot Nothing Then
            components.Dispose()
         End If
      Finally
         MyBase.Dispose(disposing)
      End Try
   End Sub

   'Required by the Windows Form Designer
   Private components As System.ComponentModel.IContainer

   'NOTE: The following procedure is required by the Windows Form Designer
   'It can be modified using the Windows Form Designer.  
   'Do not modify it using the code editor.
   <System.Diagnostics.DebuggerStepThrough()> _
   Private Sub InitializeComponent()
      lvEnv = New SharedCommon.InfoView()
      SuspendLayout()
      ' 
      ' lvEnv
      ' 
      lvEnv.Dock = DockStyle.Fill
      lvEnv.Location = New Point(0, 0)
      lvEnv.Name = "lvEnv"
      lvEnv.Size = New Size(800, 450)
      lvEnv.TabIndex = 1
      ' 
      ' frmEnvironment
      ' 
      AutoScaleDimensions = New SizeF(7F, 15F)
      AutoScaleMode = AutoScaleMode.Font
      ClientSize = New Size(800, 450)
      Controls.Add(lvEnv)
      Name = "frmEnvironment"
      Text = "Environment"
      ResumeLayout(False)
   End Sub

   Friend WithEvents lvEnv As SharedCommon.InfoView
End Class