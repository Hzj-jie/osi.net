
Option Explicit On
Option Infer Off
Option Strict On

#Const bypass_empty_token = False
Imports osi.root.constants
Imports osi.root.connector
Imports osi.root.formation
Imports osi.root.lock
Imports osi.root.procedure
Imports osi.root.utils

Public Interface itoken_challenger
    Default ReadOnly Property challenge(ByVal accepted As ref(Of Boolean)) As event_comb
End Interface

Public MustInherit Class itoken_challenger(Of COLLECTION, CONNECTION)
    Implements itoken_challenger

    Protected ReadOnly info As token_info(Of COLLECTION, CONNECTION)
    Protected ReadOnly p As COLLECTION
    Protected ReadOnly c As CONNECTION

    Protected Sub New(ByVal info As token_info(Of COLLECTION, CONNECTION), ByVal p As COLLECTION, ByVal c As CONNECTION)
        assert(Not info Is Nothing)
        assert(Not p Is Nothing)
        assert(Not c Is Nothing)
        Me.info = info
        Me.p = p
        Me.c = c
    End Sub

    Protected MustOverride Function question(ByVal h As herald, ByVal accepted As ref(Of Boolean)) As event_comb

    Private Shared Function bypass_empty_token() As Boolean
#If bypass_empty_token Then
        Return True
#Else
        Return False
#End If
    End Function

    Private NotInheritable Class challenge_event_comb
        Inherits event_comb

        Public Sub New(ByVal steps() As Func(Of Boolean),
                       ByVal on_suspend As Action)
            MyBase.New(steps)
            assert(Not on_suspend Is Nothing)
            attach_suspending(Sub() on_suspend())
        End Sub
    End Class

    Default Public ReadOnly Property challenge(ByVal accepted As ref(Of Boolean)) As event_comb _
                                              Implements itoken_challenger.challenge
        Get
            Dim ec As event_comb = Nothing
            Dim local_accepted As ref(Of Boolean) = Nothing
            Dim shutdown_once As New ref(Of singleentry)()
            Dim shutdown_c As Action = Sub()
                                           If shutdown_once.p.mark_in_use() Then
                                               info.shutdown(c)
                                           End If
                                       End Sub
            Return New challenge_event_comb(
                New Func(Of Boolean)() {
                    Function() As Boolean
                        If bypass_empty_token() AndAlso isemptyarray(info.token(p)) Then
                            Return eva(accepted, True) AndAlso
                                   goto_end()
                        End If
                        Dim h As herald = Nothing
                        If info.create_questioner_herald(p, c, h) Then
                            local_accepted = New ref(Of Boolean)()
                            Try
                                ec = question(h, local_accepted)
                            Catch
                                shutdown_c()
                                Throw
                            End Try
                            If Not waitfor(ec) Then
                                shutdown_c()
                                Return False
                            End If
                            Return goto_next()
                        End If
                        shutdown_c()
                        Return False
                    End Function,
                    Function() As Boolean
                        If ec.end_result() Then
                            If Not +local_accepted Then
                                If info.trace(p) Then
                                    raise_error("Connection ",
                                                info.identity(c),
                                                " has been actively rejected by defender.")
                                End If
                                shutdown_c()
                            End If
                            Return eva(accepted, +local_accepted) AndAlso
                                   goto_end()
                        End If
                        shutdown_c()
                        Return False
                    End Function},
                Sub()
                    If Not ec Is Nothing Then
                        ec.cancel()
                    End If
                    shutdown_c()
                End Sub)
        End Get
    End Property
End Class
