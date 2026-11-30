
Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.utt
Imports osi.service.device

Public Class device_test
    Inherits [case]

    Private Shared Function attach_case(ByVal attach_by_function As Boolean) As Boolean
        mock_dev(Of device_test).reset()
        Dim d As idevice(Of mock_dev(Of device_test)) = mock_dev(Of device_test).create(True, attach_by_function)
        assertion.is_false(d.closed())
        assertion.is_true(d.is_valid())
        mock_dev(Of device_test).close(d.get())
        assertion.is_false(d.closed())
        assertion.is_false(d.is_valid())
        assertion.is_true(d.get().closed())
        assertion.equal(d.get().close_times(), uint32_1)
        d.close()
        assertion.is_true(d.closed())
        assertion.is_false(d.is_valid())
        assertion.is_true(d.get().closed())
        assertion.equal(d.get().close_times(), uint32_2)
        d.close()
        assertion.is_true(d.closed())
        assertion.is_false(d.is_valid())
        assertion.is_true(d.get().closed())
        assertion.equal(d.get().close_times(), uint32_2)
        Return True
    End Function

    Private Shared Function attach_case2(ByVal attach_by_function As Boolean) As Boolean
        mock_dev(Of device_test).reset()
        Dim d As idevice(Of mock_dev(Of device_test)) = mock_dev(Of device_test).create(True, attach_by_function)
        assertion.is_false(d.closed())
        assertion.is_true(d.is_valid())
        d.close()
        assertion.is_true(d.closed())
        assertion.is_false(d.is_valid())
        assertion.is_true(d.get().closed())
        assertion.equal(d.get().close_times(), uint32_1)
        mock_dev(Of device_test).close(d.get())
        assertion.is_true(d.closed())
        assertion.is_false(d.is_valid())
        assertion.is_true(d.get().closed())
        assertion.equal(d.get().close_times(), uint32_2)
        d.close()
        assertion.is_true(d.closed())
        assertion.is_false(d.is_valid())
        assertion.is_true(d.get().closed())
        assertion.equal(d.get().close_times(), uint32_2)
        Return True
    End Function

    Private Shared Function unattach_case() As Boolean
        mock_dev(Of device_test).reset()
        Dim d As idevice(Of mock_dev(Of device_test)) = mock_dev(Of device_test).create(False)
        assertion.is_false(d.closed())
        assertion.is_true(d.is_valid())
        mock_dev(Of device_test).close(d.get())
        assertion.is_false(d.closed())
        assertion.is_true(d.is_valid())
        assertion.is_true(d.get().closed())
        assertion.equal(d.get().close_times(), uint32_1)
        d.close()
        assertion.is_true(d.closed())
        assertion.is_false(d.is_valid())
        assertion.is_true(d.get().closed())
        assertion.equal(d.get().close_times(), uint32_1)
        d.close()
        assertion.is_true(d.closed())
        assertion.is_false(d.is_valid())
        assertion.is_true(d.get().closed())
        assertion.equal(d.get().close_times(), uint32_1)
        Return True
    End Function

    Private Shared Function unattach_case2() As Boolean
        mock_dev(Of device_test).reset()
        Dim d As idevice(Of mock_dev(Of device_test)) = mock_dev(Of device_test).create(False)
        assertion.is_false(d.closed())
        assertion.is_true(d.is_valid())
        d.close()
        assertion.is_true(d.closed())
        assertion.is_false(d.is_valid())
        assertion.is_false(d.get().closed())
        assertion.equal(d.get().close_times(), uint32_0)
        mock_dev(Of device_test).close(d.get())
        assertion.is_true(d.closed())
        assertion.is_false(d.is_valid())
        assertion.is_true(d.get().closed())
        assertion.equal(d.get().close_times(), uint32_1)
        d.close()
        assertion.is_true(d.closed())
        assertion.is_false(d.is_valid())
        assertion.is_true(d.get().closed())
        assertion.equal(d.get().close_times(), uint32_1)
        Return True
    End Function

    Public Overrides Function run() As Boolean
        Return attach_case(True) AndAlso
               attach_case(False) AndAlso
               attach_case2(True) AndAlso
               attach_case2(False) AndAlso
               unattach_case() AndAlso
               unattach_case2()
    End Function
End Class

<attributes.test>
Public NotInheritable Class device_manager_erase_test
    Private Class base_item
    End Class

    Private NotInheritable Class sub_a
        Inherits base_item
    End Class

    Private NotInheritable Class sub_b
        Inherits base_item
    End Class

    <attributes.test>
    Private Shared Sub typed_erase_keeps_entry_on_type_mismatch()
        Dim key As String = guid_str()
        Dim a As New sub_a()
        assertion.is_true(manager(Of base_item).register(key, a))
        Try
            Dim wrong As sub_b = Nothing
            assertion.is_false(manager(Of base_item).erase(Of sub_b)(key, wrong))
            assertion.is_null(wrong)

            Dim cur As base_item = Nothing
            assertion.is_true(manager(Of base_item).get(key, cur))
            assertion.reference_equal(cur, a)

            Dim matched As sub_a = Nothing
            assertion.is_true(manager(Of base_item).erase(Of sub_a)(key, matched))
            assertion.reference_equal(matched, a)
            assertion.is_false(manager(Of base_item).get(key, cur))
        Finally
            manager(Of base_item).erase(key)
        End Try
    End Sub

    Private Sub New()
    End Sub
End Class
