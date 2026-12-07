'--------------------------------------------------------------------------------------------------
' OSI: modWindows: frmEnvironment
'    © Remus Rigo
'       v1.1.20261201
'
' Win32_Environment: https://learn.microsoft.com/en-us/windows/win32/cimwin32prov/win32-environment
'--------------------------------------------------------------------------------------------------

Imports System.ComponentModel
Imports System.Management
Imports SharedInterfaces

Public Class frmEnvironment
   Implements IModuleForm
   <DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)>
   Public Property MainForm As IMainForm Implements IModuleForm.MainForm
   <DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)>
   Public Property remoteHost As String Implements IModuleForm.RemoteHost
   <DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)>
   Public Property remoteUser As String Implements IModuleForm.RemoteUser
   <DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)>
   Public Property remotePass As String Implements IModuleForm.RemotePass

   Private Sub BackgroundWorker_DoWork(sender As Object, e As System.ComponentModel.DoWorkEventArgs)
      Dim items1 As New List(Of ListViewItem)
      Dim items2 As New List(Of ListViewItem)

      ' filter for one user (Method 2 / WMI only) / all users (Nothing)
      Dim filter As InstanceFilter = TryCast(e.Argument, InstanceFilter)

      ' Method 1: Local environment variables
      If (remoteHost = "" And remoteUser = "") Then
         Dim envVars As IDictionary = Environment.GetEnvironmentVariables()
         For Each key As String In envVars.Keys
            Dim item1 As New ListViewItem(key)
            item1.SubItems.Add(envVars(key))
            items1.Add(item1)
         Next
      End If

      'Dim dictEntry As System.Collections.DictionaryEntry
      'For Each dictEntry In Environment.GetEnvironmentVariables()
      '   li = lvEnv.Items.Add("")
      '   li.Text = dictEntry.Key.ToString()
      '   li.SubItems.Add(dictEntry.Value.ToString())
      'Next

      ' Method 2: Local/Remote environment variables via WMI   
      Dim scope As ManagementScope = GetWmiScope(remoteHost, remoteUser, remotePass)

      Try
         scope.Connect()
         Dim myQuery As New ObjectQuery("SELECT * FROM Win32_Environment" & WqlWhere("UserName", filter?.Key))
         Dim searcher As New ManagementObjectSearcher(scope, myQuery)
         Dim cnt As Integer = 0

         For Each obj As ManagementObject In searcher.Get()
            Dim item2 As New ListViewItem(obj("UserName").ToString())
            item2.SubItems.Add(obj("Name").ToString())
            item2.SubItems.Add(obj("VariableValue").ToString())
            items2.Add(item2)
         Next
      Catch ex As Exception
         MsgBox(ex.Message)
      End Try

      e.Result = Tuple.Create(items1, items2)
   End Sub

   ' Update ListView when background work is completed
   Private Sub BackgroundWorker_RunWorkerCompleted(sender As Object, e As System.ComponentModel.RunWorkerCompletedEventArgs)
      If sender IsNot currentWorker Then Return   ' an older scan, replaced when another pill was clicked
      lvEnv.LoadComplete()
      If e.Error IsNot Nothing Then
         MessageBox.Show("Error: " & e.Error.Message, "BackgroundWorker Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
         Return
      End If

      If e.Cancelled Then
         MessageBox.Show("Operation was cancelled.", "BackgroundWorker Cancelled", MessageBoxButtons.OK, MessageBoxIcon.Information)
         Return
      End If

      ' result is valid (RunWorkerCompleted already runs on the UI thread)
      If e.Result IsNot Nothing Then
         Dim resultTuple = CType(e.Result, Tuple(Of List(Of ListViewItem), List(Of ListViewItem)))

         ' Method 1: this process's variables (only for "All"; the user pills filter the WMI list)
         If currentFilter Is Nothing AndAlso resultTuple.Item1.Count > 0 Then
            lvEnv.AddRow("", "This process (OSI)", "")
            For Each item In resultTuple.Item1.OrderBy(Function(i) i.Text, StringComparer.OrdinalIgnoreCase)
               lvEnv.AddRow("", item.Text, item.SubItems(1).Text)
            Next
         End If

         ' Method 2: one card per user (<SYSTEM>, each profile): UserName | Name | VariableValue
         For Each user In resultTuple.Item2.GroupBy(Function(i) i.Text)
            lvEnv.AddRow("", user.Key, "")
            For Each item In user.OrderBy(Function(i) i.SubItems(1).Text, StringComparer.OrdinalIgnoreCase)
               lvEnv.AddRow("", item.SubItems(1).Text, item.SubItems(2).Text)
            Next
         Next
      End If
   End Sub

   '-----------------------------------------------------------------------------------------------
   ' BackgroundScan (filter = one user's variables, Nothing = all)
   Private currentFilter As InstanceFilter

   ' the newest scan; events from older ones are ignored (see the handlers above)
   Private currentWorker As System.ComponentModel.BackgroundWorker

   Private Sub BackgroundScan(Optional filter As InstanceFilter = Nothing)
      currentFilter = filter
      lvEnv.Clear()

      Dim backgroundWorker As New System.ComponentModel.BackgroundWorker()
      currentWorker = backgroundWorker
      AddHandler backgroundWorker.DoWork, AddressOf BackgroundWorker_DoWork
      AddHandler backgroundWorker.RunWorkerCompleted, AddressOf BackgroundWorker_RunWorkerCompleted
      backgroundWorker.RunWorkerAsync(filter)
   End Sub

   '-----------------------------------------------------------------------------------------------
   ' frmEnvironment: OnLoad
   Private Sub frmEnv_Load(sender As Object, e As EventArgs) Handles MyBase.Load

      If MainForm IsNot Nothing Then
         MainForm.SetTitle("Remus Rigo OSI: Environment variables v1.0.20260621" & If(remoteHost <> "", " on [" & remoteHost & "]", ""))
      End If

      ' device pills on top: "All" + one per user (<SYSTEM>, each user profile); then show All
      BuildInstanceButtons(Me, GetWmiScope(remoteHost, remoteUser, remotePass), "Win32_Environment", "UserName",
                           Function(obj, n) obj("UserName").ToString().Split("\"c).Last(), Nothing, Sub(f) BackgroundScan(f),
                           Function(obj) obj("UserName").ToString())
      BackgroundScan()
   End Sub

End Class