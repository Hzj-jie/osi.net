
Option Explicit On
Option Infer Off
Option Strict On

Imports System.Threading
Imports osi.root.connector
Imports osi.root.envs
Imports osi.root.lock
Imports osi.root.utils
Imports osi.root.utt

Public NotInheritable Class domain_unhandled_exception_test
    Inherits commandline_specified_case_wrapper

    Public Sub New()
        MyBase.New(New domain_unhandled_exception_case())
    End Sub

    Private NotInheritable Class domain_unhandled_exception_case
        Inherits [case]

        <Serializable>
        Private NotInheritable Class an_exception
            Inherits Exception
        End Class

        Public Overrides Function run() As Boolean
            Dim prev_suspend As Boolean = suspend_unhandled_exception
            Dim before_count As Int64 = suspended_threads_count()
            enable_domain_unhandled_exception_handler(True)
            Dim thrown As New atomic_bool()
            Dim called As New atomic_bool()
            Dim throw_id As New atomic_int()
            Dim h As _domain_unhandled_exception.domain_unhandled_exceptionEventHandler =
                Sub(ex As Exception)
                    assertion.is_true(TypeOf ex Is an_exception)
                    assertion.equal(+throw_id, current_thread_id())
                    called.set(True)
                End Sub
            AddHandler domain_unhandled_exception, h
            Try
                'make sure the following logic is running in another not delegate wrapped thread
                Dim th As Thread = New Thread(Sub()
                                                  throw_id.set(current_thread_id())
                                                  thrown.set(True)
                                                  Throw New an_exception()
                                              End Sub)
                th.Start()
                assertion.is_true(timeslice_sleep_wait_until(Function() +thrown, seconds_to_milliseconds(1)))
                assertion.is_true(timeslice_sleep_wait_until(Function() +called, seconds_to_milliseconds(1)))
                assertion.is_true(timeslice_sleep_wait_until(Function() is_suspended_thread(th), seconds_to_milliseconds(1)))
                assertion.more(suspended_threads_count(), before_count)
            Finally
                RemoveHandler domain_unhandled_exception, h
                enable_domain_unhandled_exception_handler(prev_suspend)
            End Try
            Return True
        End Function
    End Class
End Class
