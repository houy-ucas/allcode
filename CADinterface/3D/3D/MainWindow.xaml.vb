Imports System.IO
Imports System.Runtime.InteropServices
Imports Microsoft.Win32
Imports System.Reflection
Imports System.Windows.Forms
Imports System.Linq

Class MainWindow
    ' 使用自定义的 AxHost 包装类，彻底摆脱 AxImp 和 COM 引用地狱
    Private _sePreviewCtrl As SEPreviewCtrl = Nothing

    Public Sub New()
        InitializeComponent()
        AddHandler Me.Loaded, AddressOf Window_Loaded
    End Sub

    Private Sub Window_Loaded(sender As Object, e As RoutedEventArgs)
        InitializeSeControl()
    End Sub

    Private Sub InitializeSeControl()
        Try
            ' 创建我们手写的 ActiveX 包装器实例
            _sePreviewCtrl = New SEPreviewCtrl()
            ' 关键修正：确保控件充满父容器。WinForms 控件默认可能大小为 0 或固定小尺寸。
            _sePreviewCtrl.Dock = System.Windows.Forms.DockStyle.Fill
            _sePreviewCtrl.Visible = True

            ' 添加到 WindowsFormsHost
            hostArea.Child = _sePreviewCtrl

            statusTxt.Text = "控件已挂载。CLSID: " & _sePreviewCtrl.GetCLSID_Public()
        Catch ex As Exception
            statusTxt.Text = "初始化失败: " & ex.Message
            MessageBox.Show("初始化控件出错: " & ex.Message & vbCrLf & "可能是 Solid Edge 未正确安装或 GUID 不匹配。")
        End Try
    End Sub

    Private Sub BtnOpen_Click(sender As Object, e As RoutedEventArgs)
        ' 强制反馈：确认事件被触发
        statusTxt.Text = "按钮已点击，正在打开文件对话框..."

        If _sePreviewCtrl Is Nothing Then
            MessageBox.Show("控件未初始化。")
            Return
        End If

        Dim openFileDialog As New Microsoft.Win32.OpenFileDialog()
        openFileDialog.Filter = "Solid Edge Files (*.asm;*.par;*.psm;*.pwd;*.dft)|*.asm;*.par;*.psm;*.pwd;*.dft"
        openFileDialog.InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments)

        Dim result = openFileDialog.ShowDialog()
        If result.HasValue AndAlso result.Value = True Then
            Try
                statusTxt.Text = "正在加载: " & System.IO.Path.GetFileName(openFileDialog.FileName)

                ' 使用我们封装的属性
                Dim f = openFileDialog.FileName
                _sePreviewCtrl.LoadFile(f)

                statusTxt.Text = "加载指令已发送。句柄: " & _sePreviewCtrl.Handle.ToString()
            Catch ex As Exception
                statusTxt.Text = "加载异常: " & ex.Message
                MessageBox.Show("打开文件失败: " & ex.Message)
                ' 尝试诊断
                _sePreviewCtrl.Diagnose()
            End Try
        Else
            statusTxt.Text = "用户取消了文件选择。"
        End If
    End Sub
End Class

' --- 手动实现 AxHost 包装器 ---
'这允许我们在没有 AxInterop.SEPreviewLib.dll 的情况下使用控件
Public Class SEPreviewCtrl
    Inherits System.Windows.Forms.AxHost

    Public Function GetCLSID_Public() As String
        Return GetCLSID()
    End Function

    ' 尝试通过 ProgID 查找，如果失败则使用硬编码 GUID
    Private Shared Function GetCLSID() As String
        Try
            ' 尝试 1: 注册表中发现的正确 ProgID (Solid Edge 2022+)
            Dim t = Type.GetTypeFromProgID("SEPREVIEW.SEPreviewCtrl.1")
            If t IsNot Nothing Then Return t.GUID.ToString("B")
        Catch
        End Try

        ' 兜底: 使用注册表中查到的准确 CLSID (注意：这是控件的 CLSID，不是 TypeLib 的 GUID)
        ' 之前的错误是因为使用了 TypeLib GUID {7940...}
        Return "{7F0AA8A5-3928-4B4B-AE60-4E3C1E331103}"
    End Function

    Public Sub New()
        MyBase.New(GetCLSID())
    End Sub

    ' 必须实现的方法，用于挂载 ActiveX
    Protected Overrides Sub AttachInterfaces()
        MyBase.AttachInterfaces()
    End Sub

    ' 封装加载文件的逻辑
    Public Sub LoadFile(path As String)
        Dim ocx As Object = Me.GetOcx()
        If ocx Is Nothing Then Throw New Exception("ActiveX 内部对象仅为 Nothing，控件未能成功实例化。")

        ' 一些 ActiveX 控件需要先 Visible 才能渲染
        Me.Visible = True

        ' 尝试设置 File 属性 (Late Binding)
        Try
            ' 关键修正：Solid Edge 很多版本其实是 "Document" 属性，虽然文档说是 File
            ' 或者需要调用 ShowFile 方法？如果 File 失败
            ocx.GetType().InvokeMember("File", BindingFlags.SetProperty, Nothing, ocx, New Object() {path})

            ' 强制刷新
            Me.Refresh()
        Catch ex As Exception
            ' 尝试其他可能的属性名
            Try
                ocx.GetType().InvokeMember("FileName", BindingFlags.SetProperty, Nothing, ocx, New Object() {path})
            Catch
                Try
                    ocx.GetType().InvokeMember("Document", BindingFlags.SetProperty, Nothing, ocx, New Object() {path})
                Catch
                    Throw New Exception("无法设置文件路径。尝试了 File, FileName, Document 属性均失败。" & vbCrLf & "原始错误: " & ex.Message)
                End Try
            End Try
        End Try
    End Sub

    ' 诊断方法：列出所有属性
    Public Sub Diagnose()
        Try
            Dim ocx As Object = Me.GetOcx()
            If ocx Is Nothing Then Return
            
            Dim props = ocx.GetType().GetProperties(BindingFlags.Public Or BindingFlags.Instance).Select(Function(p) p.Name).ToArray() 
            ' 对于 COM 对象，GetProperties 可能不返回 IDispatch 成员，需要使用 TypeLib 信息，这里尽力而为
            MessageBox.Show("ActiveX 对象已加载。如果看不见图像，可能是属性设置失败。")
        Catch
        End Try
    End Sub
End Class
