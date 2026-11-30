
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.procedure
Imports osi.root.utt
Imports osi.root.utt.attributes
Imports osi.service.commander

<test>
Public NotInheritable Class dispatcher_test
    <test>
    Private Shared Sub register_copies_action_key()
        Dim d As New dispatcher()
        Dim key() As Byte = {1, 2, 3}
        Dim calls1 As Int32 = 0
        Dim calls2 As Int32 = 0
        assertion.is_true(d.register(key,
                                     Function(i As command, o As command) As event_comb
                                         calls1 += 1
                                         Return event_comb.succeeded()
                                     End Function))
        key(0) = 9
        key(1) = 9
        key(2) = 9

        Dim req_ok As command = command.[New]().attach(New Byte() {1, 2, 3})
        Dim req_mutated As command = command.[New]().attach(New Byte() {9, 9, 9})
        assertion.is_true(async_sync(d.execute(req_ok, command.[New]())))
        assertion.equal(calls1, 1)
        assertion.is_false(async_sync(d.execute(req_mutated, command.[New]())))
        assertion.equal(calls1, 1)

        Dim replace_key() As Byte = {1, 2, 3}
        assertion.is_true(d.register(replace_key,
                                     Function(i As command, o As command) As event_comb
                                         calls2 += 1
                                         Return event_comb.succeeded()
                                     End Function,
                                     replace:=True))
        replace_key(0) = 8
        replace_key(1) = 8
        replace_key(2) = 8

        assertion.is_true(async_sync(d.execute(req_ok, command.[New]())))
        assertion.equal(calls1, 1)
        assertion.equal(calls2, 1)
        assertion.is_false(async_sync(d.execute(command.[New]().attach(New Byte() {8, 8, 8}), command.[New]())))

        assertion.is_true(d.erase(New Byte() {1, 2, 3}))
        assertion.is_false(async_sync(d.execute(req_ok, command.[New]())))
    End Sub

    Private Sub New()
    End Sub
End Class
