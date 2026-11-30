
Option Explicit On
Option Infer Off
Option Strict On

Imports System.Reflection
Imports osi.root.connector
Imports osi.root.lock
Imports osi.root.utt
Imports osi.root.utt.attributes

<test>
Public NotInheritable Class type_info_test
    Private Class finalizer_class
        Public Shared ReadOnly finalizer_called As atomic_int

        Shared Sub New()
            finalizer_called = New atomic_int()
        End Sub

        Protected Overrides Sub Finalize()
            finalizer_called.increment()
            MyBase.Finalize()
        End Sub
    End Class

    Private Class no_finalizer_class
    End Class

    <test>
    Private Shared Sub finalizer_case()
        assertion.is_true(type_info(Of finalizer_class).has_finalizer())
        assertion.is_false(type_info(Of no_finalizer_class).has_finalizer())
        finalizer_class.finalizer_called.set(0)
        Dim f As New finalizer_class()
        assertion.is_not_null(type_info(Of finalizer_class).finalizer())
        type_info(Of finalizer_class).finalizer()(f)
        assertion.equal(+finalizer_class.finalizer_called, 1)
        type_info(Of finalizer_class).finalizer()(f)
        assertion.equal(+finalizer_class.finalizer_called, 2)
    End Sub

    Private Class annotated_constructor_test_attribute
        Inherits Attribute
    End Class

    Private Class annotated_constructor_test_class
        <annotated_constructor_test_attribute>
        Public Sub New(ByVal i As UInt32,
                       ByVal j As Int32,
                       Optional ByVal k As String = "abc",
                       Optional ByVal l As Object = Nothing)
        End Sub
    End Class

    <test>
    Private Shared Sub annotated_constructor_case()
        Dim info As ConstructorInfo = type_info(Of annotated_constructor_test_class) _
                       .annotated_constructor_info(Of annotated_constructor_test_attribute)()
        assertion.is_not_null(info)
        assertion.equal(array_size_i(info.GetParameters()), 4)
        assertion.equal(info.GetParameters()(0).ParameterType(), GetType(UInt32))
        assertion.equal(info.GetParameters()(1).ParameterType(), GetType(Int32))
        assertion.equal(info.GetParameters()(2).ParameterType(), GetType(String))
        assertion.equal(info.GetParameters()(3).ParameterType(), GetType(Object))
        assertion.equal(info.GetParameters()(0).Name(), "i")
        assertion.equal(info.GetParameters()(1).Name(), "j")
        assertion.equal(info.GetParameters()(2).Name(), "k")
        assertion.equal(info.GetParameters()(3).Name(), "l")
        assertion.equal(info.GetParameters()(0).RawDefaultValue(), direct_cast(Of Object)(DBNull.Value))
        assertion.equal(info.GetParameters()(1).RawDefaultValue(), direct_cast(Of Object)(DBNull.Value))
        assertion.equal(info.GetParameters()(2).RawDefaultValue(), direct_cast(Of Object)("abc"))
        assertion.equal(info.GetParameters()(3).RawDefaultValue(), direct_cast(Of Object)(Nothing))
    End Sub

    Private Enum e1 As Int32
        a
    End Enum

    Private Enum e2 As SByte
        a
    End Enum

    <test>
    Private Shared Sub enum_case()
        assertion.is_true(type_info(Of e1).is_enum)
        assertion.is_false(type_info(Of Integer).is_enum)
        assertion.is_true(enum_def(Of e1).underlying_type() Is GetType(Int32))
        assertion.is_true(enum_def(Of e2).underlying_type() Is GetType(SByte))
    End Sub

    <test>
    Private Shared Sub is_number_case()
        assertion.is_true(type_info(Of SByte).is_integral)
        assertion.is_true(type_info(Of Byte).is_integral)
        assertion.is_true(type_info(Of Int16).is_integral)
        assertion.is_true(type_info(Of UInt16).is_integral)
        assertion.is_true(type_info(Of Int32).is_integral)
        assertion.is_true(type_info(Of UInt32).is_integral)
        assertion.is_true(type_info(Of Int64).is_integral)
        assertion.is_true(type_info(Of UInt64).is_integral)
        assertion.is_false(type_info(Of Single).is_integral)
        assertion.is_false(type_info(Of Double).is_integral)
        assertion.is_false(type_info(Of Decimal).is_integral)
        assertion.is_false(type_info(Of Char).is_integral)
        assertion.is_false(type_info(Of Boolean).is_integral)
        assertion.is_false(type_info(Of String).is_integral)

        assertion.is_true(type_info(Of SByte).is_number)
        assertion.is_true(type_info(Of Byte).is_number)
        assertion.is_true(type_info(Of Int16).is_number)
        assertion.is_true(type_info(Of UInt16).is_number)
        assertion.is_true(type_info(Of Int32).is_number)
        assertion.is_true(type_info(Of UInt32).is_number)
        assertion.is_true(type_info(Of Int64).is_number)
        assertion.is_true(type_info(Of UInt64).is_number)
        assertion.is_true(type_info(Of Single).is_number)
        assertion.is_true(type_info(Of Double).is_number)
        assertion.is_true(type_info(Of Decimal).is_number)

        assertion.is_false(type_info(Of Char).is_number)
        assertion.is_false(type_info(Of Boolean).is_number)
        assertion.is_false(type_info(Of String).is_number)
        assertion.is_false(type_info(Of Object).is_number)
        assertion.is_false(type_info(Of e1).is_number)
        assertion.is_false(type_info(Of IntPtr).is_number)
        assertion.is_false(type_info(Of DateTime).is_number)
    End Sub

    Private NotInheritable Class cloneable_box
        Implements ICloneable

        Public ReadOnly v As Int32

        Public Sub New(ByVal v As Int32)
            Me.v = v
        End Sub

        Public Function Clone() As Object Implements ICloneable.Clone
            Return New cloneable_box(v)
        End Function
    End Class

    Private Interface icloneable_self
        Inherits ICloneable(Of icloneable_self)

        Function value() As Int32
    End Interface

    Private NotInheritable Class cloneable_self_box
        Implements icloneable_self

        Private ReadOnly v As Int32

        Public Sub New(ByVal v As Int32)
            Me.v = v
        End Sub

        Public Function value() As Int32 Implements icloneable_self.value
            Return v
        End Function

        Public Function Clone() As icloneable_self Implements ICloneable(Of icloneable_self).Clone
            Return New cloneable_self_box(v)
        End Function
    End Class

    <test>
    Private Shared Sub icloneable_interface_is_cloneable_and_copies_by_clone()
        assertion.is_true(type_info(Of ICloneable).is_cloneable)
        assertion.is_not_null(type_info(Of ICloneable).new_object_clone())

        Dim src As ICloneable = New cloneable_box(42)
        Dim dst As ICloneable = Nothing
        assertion.is_true(copy(dst, src))
        assertion.is_not_null(dst)
        assertion.not_reference_equal(dst, src)
        assertion.equal(direct_cast(Of cloneable_box)(dst).v, 42)

        assertion.is_true(type_info(Of icloneable_self).is_cloneable_T)
        Dim src2 As icloneable_self = New cloneable_self_box(99)
        Dim dst2 As icloneable_self = Nothing
        assertion.is_true(copy(dst2, src2))
        assertion.is_not_null(dst2)
        assertion.not_reference_equal(dst2, src2)
        assertion.equal(dst2.value(), 99)
    End Sub
End Class
