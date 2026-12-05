
Option Explicit On
Option Infer Off
Option Strict On

Imports System.Runtime.CompilerServices
Imports osi.root.constants
Imports osi.root.connector
Imports osi.root.formation
Imports osi.root.procedure
Imports osi.root.utils

Public Interface text_receiver
    Inherits text_pump, sensor
End Interface

Public Interface text_sender
    Inherits text_injector
End Interface

Public Interface stream_sender
    Inherits stream_injector
End Interface

Public Interface text
    Inherits text_sender, text_receiver
End Interface

Public Interface stream_text
    Inherits stream_sender, text_receiver
End Interface

Public Module _text
    <Extension()> Public Function transmit_mode(ByVal this As text) As trait.mode_t
        Return _transmitter.transmit_mode(this)
    End Function

    <Extension()> Public Function wait_and_receive(Of T As {text_pump, sensor}) _
                                                  (ByVal this As T,
                                                   ByVal timeout_ms As Int64,
                                                   ByVal r As ref(Of String)) As event_comb
        assert(Not this Is Nothing)
        Dim ec As event_comb = Nothing
        Dim local_r As ref(Of String) = Nothing
        Return New event_comb(Function() As Boolean
                                  ec = sense(this, timeout_ms)
                                  Return waitfor(ec) AndAlso
                                         goto_next()
                              End Function,
                              Function() As Boolean
                                  If ec.end_result() Then
                                      local_r = New ref(Of String)()
                                      ec = this.receive(local_r)
                                      Return waitfor(ec) AndAlso
                                             goto_next()
                                  Else
                                      Return False
                                  End If
                              End Function,
                              Function() As Boolean
                                  Return ec.end_result() AndAlso
                                         eva(r, +local_r) AndAlso
                                         goto_end()
                              End Function)
    End Function

    <Extension()> Public Function wait_and_receive(Of T As {text_pump, sensor}) _
                                                  (ByVal this As T,
                                                   ByVal r As ref(Of String)) As event_comb
        Return wait_and_receive(this, npos, r)
    End Function
End Module
