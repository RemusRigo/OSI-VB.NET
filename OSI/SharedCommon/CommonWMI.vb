'--------------------------------------------------------------------------------------------------
' OSI: SharedCommon: WMI helpers (connection, filters, instance buttons, progress types, WMI code decoders)
'    © Remus Rigo
'--------------------------------------------------------------------------------------------------

Imports System.Management

Public Module CommonWMI

   ''' <summary>Which WMI instance to show: Key is used in the WHERE clause, Caption as the ListView group name.</summary>
   Public Class InstanceFilter
      Public Property Key As String
      Public Property Caption As String
   End Class

   '-----------------------------------------------------------------------------------------------
   ' GetWmiScope
   ''' <summary>WMI scope for the local computer, or for the remote one when host and user are set.</summary>
   Public Function GetWmiScope(remoteHost As String, remoteUser As String, remotePass As String) As ManagementScope
      Dim myConnection As New ConnectionOptions()
      Dim scopePath As String

      If (remoteHost <> "" And remoteUser <> "") Then
         myConnection.Username = remoteUser
         myConnection.Password = remotePass
         myConnection.Impersonation = ImpersonationLevel.Impersonate
         myConnection.Authentication = AuthenticationLevel.PacketPrivacy
         scopePath = $"\\{remoteHost}\root\cimv2"
      Else
         scopePath = "\\.\root\cimv2"
      End If

      Return New ManagementScope(scopePath, myConnection)
   End Function

   '-----------------------------------------------------------------------------------------------
   ' WqlWhere
   ''' <summary>" WHERE prop = 'value'" (escaped), or "" when value is empty (= all instances).</summary>
   Public Function WqlWhere(propertyName As String, value As String) As String
      If String.IsNullOrEmpty(value) Then Return ""
      Return $" WHERE {propertyName} = '{value.Replace("\", "\\").Replace("'", "\'")}'"
   End Function

   '-----------------------------------------------------------------------------------------------
   ' BuildInstanceButtons
   ''' <summary>
   ''' Adds a bar of pills on top of the page: "All" first, then one per WMI instance.
   ''' Clicking a pill calls onSelect with that instance's filter, or with Nothing for "All".
   ''' Instances with the same key get a single pill. With 0 or 1 instance no bar is added.
   ''' </summary>
   ''' <param name="keyProperty">WMI property that identifies an instance (used in the WHERE clause).</param>
   ''' <param name="getCaption">Pill text for an instance: (object, 1-based number) -> caption.</param>
   ''' <param name="image">Not used by the pills (kept so existing calls still compile).</param>
   ''' <param name="getToolTip">Optional tooltip text (default: the instance's Name, or its key).</param>
   Public Sub BuildInstanceButtons(owner As Form, scope As ManagementScope, wmiClass As String, keyProperty As String,
                                   getCaption As Func(Of ManagementObject, Integer, String), image As Image,
                                   onSelect As Action(Of InstanceFilter),
                                   Optional getToolTip As Func(Of ManagementObject, String) = Nothing)
      Dim bar As New InstanceBar With {.Name = "instanceBar", .Dock = DockStyle.Top}
      bar.AddPill("All", "Every " & wmiClass.Replace("Win32_", "") & " instance", Nothing)

      Try
         scope.Connect()
         Dim searcher As New ManagementObjectSearcher(scope, New ObjectQuery($"SELECT * FROM {wmiClass}"))
         Dim seenKeys As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
         Dim n As Integer = 0
         For Each obj As ManagementObject In searcher.Get()
            Dim key As String = obj(keyProperty)?.ToString()
            If String.IsNullOrWhiteSpace(key) OrElse Not seenKeys.Add(key) Then Continue For
            n += 1
            Dim filter As New InstanceFilter With {.Key = key, .Caption = getCaption(obj, n)}
            Dim tip As String = If(getToolTip IsNot Nothing, getToolTip(obj), If(obj("Name")?.ToString(), key))
            bar.AddPill(filter.Caption, tip, filter)
         Next
      Catch ex As Exception
         ' no instance pills; the page still shows everything
      End Try

      ' 0 or 1 instance: "All" shows the same data, so no bar
      If bar.Count <= 2 Then
         bar.Dispose()
         Return
      End If

      AddHandler bar.SelectionChanged, Sub() onSelect(bar.SelectedFilter)
      ' added after the page's InfoView (Dock = Fill), so it is docked first and sits on top
      owner.Controls.Add(bar)
   End Sub

   Public Class ProcListItem
      Public Property Group As String
      Public Property Label As String
      Public Property Value As String
      Public Property ImageIndex As Integer = -1
   End Class

   Public Enum ProgressKind
      SetMax
      SetValue
      AppendItem
   End Enum

   Public Class ProgressInfo
      Public Property Kind As ProgressKind
      Public Property Max As Integer
      Public Property Value As Integer
      Public Property ImageIndex As Integer
      Public Property Item As ProcListItem
   End Class


   '-----------------------------------------------------------------------------------------------
   ' GetWMIAvailability
   Public Function GetWMIAvailability(code As Integer) As String
      Select Case code
         Case 1 : Return "Other"
         Case 2 : Return "Unknown"
         Case 3 : Return "Running/Full Power"
         Case 4 : Return "Warning"
         Case 5 : Return "In Test"
         Case 6 : Return "Not Applicable"
         Case 7 : Return "Power Off"
         Case 8 : Return "Off Line"
         Case 9 : Return "Off Duty"
         Case 10 : Return "Degraded"
         Case 11 : Return "Not Installed"
         Case 12 : Return "Install Error"
         Case 13 : Return "Power Save - Unknown"
         Case 14 : Return "Power Save - Low Power Mode"
         Case 15 : Return "Power Save - Standby"
         Case 16 : Return "Power Cycle"
         Case 17 : Return "Power Save - Warning"
         Case 18 : Return "Paused"
         Case 19 : Return "Not Ready"
         Case 20 : Return "Not Configured"
         Case 21 : Return "Quiesced"
         Case Else
            Return "Unknown / Vendor-specific error"
      End Select
   End Function


   '-----------------------------------------------------------------------------------------------
   ' GetWMIAvailability
   Public Function GetWMIBatteryStatus(code As Integer) As String
      Select Case code
         Case 1 : Return "Other"
         Case 2 : Return "Unknown"
         Case 3 : Return "Fully Charged"
         Case 4 : Return "Low"
         Case 5 : Return "Critical"
         Case 6 : Return "Charging"
         Case 7 : Return "Charging and High"
         Case 8 : Return "Charging and Low"
         Case 9 : Return "Charging and Critical"
         Case 10 : Return "Undefined"
         Case 11 : Return "Partially Charged"
         Case Else : Return $"Not defined / code ({code})"
      End Select
   End Function

   Public Function GetWMIBIOSCharacteristic(code As UInt16) As String
      Select Case code
         Case 0 : Return "Reserved"
         Case 1 : Return "Reserved"
         Case 2 : Return "Unknown"
         Case 3 : Return "BIOS Characteristics Not Supported"
         Case 4 : Return "ISA is supported"
         Case 5 : Return "MCA is supported"
         Case 6 : Return "EISA is supported"
         Case 7 : Return "PCI is supported"
         Case 8 : Return "PC Card (PCMCIA) is supported"
         Case 9 : Return "PNP is supported"
         Case 10 : Return "APM is supported"
         Case 11 : Return "BIOS is Upgradeable (Flash)"
         Case 12 : Return "BIOS shadowing is allowed"
         Case 13 : Return "VL-VESA is supported"
         Case 14 : Return "ESCD support is available"
         Case 15 : Return "Boot from CD is supported"
         Case 16 : Return "Selectable Boot is supported"
         Case 17 : Return "BIOS ROM is socketed"
         Case 18 : Return "Boot From PC Card (PCMCIA) is supported"
         Case 19 : Return "EDD (Enhanced Disk Drive) Specification is supported"
         Case 20 : Return "Int 13h - Japanese Floppy for NEC 9800 1.2mb (3.5\, 1024 bytes/sector, 360 RPM) is supported"
         Case 21 : Return "Int 13h - Japanese Floppy for Toshiba 1.2mb (3.5\, 360 RPM) is supported"
         Case 22 : Return "Int 13h - 5.25\ / 360 KB Floppy Services are supported"
         Case 23 : Return "Int 13h - 5.25\ /1.2MB Floppy Services are supported"
         Case 24 : Return "Int 13h - 3.5\ / 720 KB Floppy Services are supported"
         Case 25 : Return "Int 13h - 3.5\ / 2.88 MB Floppy Services are supported"
         Case 26 : Return "Int 5h, Print Screen Service is supported"
         Case 27 : Return "Int 9h, 8042 Keyboard services are supported"
         Case 28 : Return "Int 14h, Serial Services are supported"
         Case 29 : Return "Int 17h, printer services are supported"
         Case 30 : Return "Int 10h, CGA/Mono Video Services are supported"
         Case 31 : Return "NEC PC-98"
         Case 32 : Return "ACPI supported"
         Case 33 : Return "USB Legacy is supported"
         Case 34 : Return "AGP is supported"
         Case 35 : Return "I2O boot is supported"
         Case 36 : Return "LS-120 boot is supported"
         Case 37 : Return "ATAPI ZIP Drive boot is supported"
         Case 38 : Return "1394 boot is supported"
         Case 39 : Return "Smart Battery supported"
         Case 40 : Return "BIOS Boot Specification supported"
         Case 41 : Return "Function key initiated network service boot supported"
         Case 42 : Return "Targeted content distribution enabled"
         Case 43 : Return "UEFI Specification supported"
         Case 44 : Return "Virtual machine supported"
         Case Else : Return "Reserved/Unassigned"
      End Select
   End Function

   '-----------------------------------------------------------------------------------------------
   ' GetWMIConfigManagerErrorCode
   ''' <summary>Decodes the PnP/Device Manager ConfigManagerErrorCode values </summary>
   Public Function GetWMIConfigManagerErrorCode(code As Integer) As String
      Select Case code
         Case 0 : Return "This device Is working properly."
         Case 1 : Return "This device Is Not configured correctly."
         Case 2 : Return "Windows cannot load the driver For this device."
         Case 3 : Return "The driver For this device might be corrupted, Or your system may be running low On memory Or other resources."
         Case 4 : Return "This device Is Not working properly. One Of its drivers Or the registry might be corrupted."
         Case 5 : Return "The driver For this device needs a resource that Windows cannot manage."
         Case 6 : Return "The boot configuration For this device conflicts With other devices."
         Case 7 : Return "Cannot filter."
         Case 8 : Return "The driver loader For the device Is missing."
         Case 9 : Return "This device Is Not working properly because the controlling firmware Is reporting the resources For the device incorrectly."
         Case 10 : Return "This device cannot start."
         Case 11 : Return "This device failed."
         Case 12 : Return "This device cannot find enough free resources that it can use."
         Case 13 : Return "Windows cannot verify this device's resources."
         Case 14 : Return "This device cannot work properly until you restart your computer."
         Case 15 : Return "This device is not working properly because there is probably a re-enumeration problem."
         Case 16 : Return "Windows cannot identify all the resources this device uses."
         Case 17 : Return "This device is asking for an unknown resource type"
         Case 18 : Return "Reinstall the drivers for this device"
         Case 19 : Return "Failure using the VxD loader"
         Case 20 : Return "Your registry might be corrupted"
         Case 21 : Return "System failure: Try changing the driver for this device. If that does not work, see your hardware documentation. Windows is removing this device"
         Case 22 : Return "This device is disabled"
         Case 23 : Return "System failure: Try changing the driver for this device. If that doesn't work, see your hardware documentation."
         Case 24 : Return "This device is not present, is not working properly, or does not have all its drivers installed"
         Case 25 : Return "Windows is still setting up this device"
         Case 26 : Return "Windows is still setting up this device"
         Case 27 : Return "This device does not have valid log configuration"
         Case 28 : Return "The drivers for this device are not installed"
         Case 29 : Return "This device is disabled because the firmware of the device did not give it the required resources"
         Case 30 : Return "This device is using an IRQ resource that another device is using"
         Case 31 : Return "This device is not working properly because Windows cannot load the drivers required for this device"
         Case Else
            Return "Unknown / Vendor-specific error"
      End Select
   End Function

   ''' <summary>Decodes WMI/CIM/WBEM Status values (ReturnValue or CIM_Status). Handles both WBEM return codes (0–21) and WMI HRESULTs (0x800410xx). </summary>
   Public Function GetWMIStatus(code As Integer) As String
      Select Case code
      ' --- WBEM / CIM return codes (0–21) ---
         Case 0 : Return "Success"
         Case 1 : Return "Not supported"
         Case 2 : Return "Unknown failure"
         Case 3 : Return "Invalid parameter"
         Case 4 : Return "Invalid class"
         Case 5 : Return "Provider not available"
         Case 6 : Return "Out of memory"
         Case 7 : Return "Access denied"
         Case 8 : Return "Invalid operation"
         Case 9 : Return "Invalid query"
         Case 10 : Return "Invalid query type"
         Case 11 : Return "Provider not capable"
         Case 12 : Return "Class already exists"
         Case 13 : Return "Class conflict"
         Case 14 : Return "Invalid namespace"
         Case 15 : Return "Provider load failure"
         Case 16 : Return "Method not found"
         Case 17 : Return "Invalid method parameter"
         Case 18 : Return "System failure"
         Case 19 : Return "Out of disk space"
         Case 20 : Return "Shutdown in progress"
         Case 21 : Return "Request timeout"
      ' --- WMI HRESULTs (0x800410xx) ---
         Case &H80041001 : Return "WBEM_E_FAILED"
         Case &H80041002 : Return "WBEM_E_NOT_FOUND"
         Case &H80041003 : Return "WBEM_E_ACCESS_DENIED"
         Case &H80041004 : Return "WBEM_E_PROVIDER_FAILURE"
         Case &H80041005 : Return "WBEM_E_TYPE_MISMATCH"
         Case &H80041006 : Return "WBEM_E_OUT_OF_MEMORY"
         Case &H80041007 : Return "WBEM_E_INVALID_CONTEXT"
         Case &H80041008 : Return "WBEM_E_INVALID_PARAMETER"
         Case &H80041009 : Return "WBEM_E_NOT_AVAILABLE"
         Case &H8004100A : Return "WBEM_E_CRITICAL_ERROR"
         Case &H8004100B : Return "WBEM_E_INVALID_STREAM"
         Case &H8004100C : Return "WBEM_E_NOT_SUPPORTED"
         Case &H8004100D : Return "WBEM_E_INVALID_SUPERCLASS"
         Case &H8004100E : Return "WBEM_E_INVALID_NAMESPACE"
         Case &H8004100F : Return "WBEM_E_INVALID_OBJECT"
         Case &H80041010 : Return "WBEM_E_INVALID_CLASS"
         Case &H80041011 : Return "WBEM_E_PROVIDER_NOT_FOUND"
         Case &H80041012 : Return "WBEM_E_INVALID_PROVIDER_REGISTRATION"
         Case &H80041013 : Return "WBEM_E_PROVIDER_LOAD_FAILURE"
         Case &H80041014 : Return "WBEM_E_INITIALIZATION_FAILURE"
         Case &H80041015 : Return "WBEM_E_TRANSPORT_FAILURE"
         Case &H80041016 : Return "WBEM_E_INVALID_OPERATION"
         Case &H80041017 : Return "WBEM_E_ALREADY_EXISTS"
         Case &H80041018 : Return "WBEM_E_NO_SUCH_PROPERTY"
         Case &H80041019 : Return "WBEM_E_TYPE_MISMATCH"
         Case &H8004101A : Return "WBEM_E_OUT_OF_RANGE"
         Case &H8004101B : Return "WBEM_E_NULL_REFERENCE"
         Case &H8004101C : Return "WBEM_E_INVALID_PROPERTY"
         Case &H8004101D : Return "WBEM_E_CALL_CANCELLED"
         Case &H8004101E : Return "WBEM_E_SHUTTING_DOWN"
         Case &H8004101F : Return "WBEM_E_PROPAGATED_METHOD"
         Case &H80041020 : Return "WBEM_E_UNEXPECTED"
         Case &H80041021 : Return "WBEM_E_ILLEGAL_OPERATION"
         Case &H80041022 : Return "WBEM_E_CANNOT_BE_KEY"
         Case &H80041023 : Return "WBEM_E_INCOMPLETE_CLASS"
         Case &H80041024 : Return "WBEM_E_INVALID_SYNTAX"
         Case &H80041025 : Return "WBEM_E_NONDECORATED_OBJECT"
         Case &H80041026 : Return "WBEM_E_READ_ONLY"
         Case &H80041027 : Return "WBEM_E_PROVIDER_NOT_CAPABLE"
         Case &H80041028 : Return "WBEM_E_CLASS_HAS_CHILDREN"
         Case &H80041029 : Return "WBEM_E_CLASS_HAS_INSTANCES"
         Case &H8004102A : Return "WBEM_E_QUERY_NOT_IMPLEMENTED"
         Case &H8004102B : Return "WBEM_E_ILLEGAL_NULL"
         Case &H8004102C : Return "WBEM_E_INVALID_QUALIFIER"
         Case &H8004102D : Return "WBEM_E_INVALID_DUPLICATE"
         Case &H8004102E : Return "WBEM_E_INVALID_NAMESPACE"
         Case &H8004102F : Return "WBEM_E_INVALID_PROPERTY_TYPE"
         Case &H80041030 : Return "WBEM_E_VALUE_OUT_OF_RANGE"
         Case &H80041031 : Return "WBEM_E_CANNOT_BE_SINGLETON"
         Case &H80041032 : Return "WBEM_E_INVALID_CIM_TYPE"
         Case &H80041033 : Return "WBEM_E_INVALID_DELETE"
         Case &H80041034 : Return "WBEM_E_INVALID_ASSOCIATION"
         Case &H80041035 : Return "WBEM_E_INVALID_REFERENCE"
         Case &H80041036 : Return "WBEM_E_INVALID_DERIVATION"
         Case &H80041037 : Return "WBEM_E_INVALID_CLASS"
         Case &H80041038 : Return "WBEM_E_PROVIDER_NOT_FOUND"
         Case &H80041039 : Return "WBEM_E_INVALID_PROVIDER_REGISTRATION"
         Case &H8004103A : Return "WBEM_E_PROVIDER_LOAD_FAILURE"
         Case Else
            Return "Unknown / Vendor-specific WMI status"
      End Select
   End Function

End Module
