
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.utt
Imports osi.root.utt.attributes

<test>
Public NotInheritable Class console_behavior_test
    <command_line_specified>
    <test>
    Private Shared Sub close_console_out()
        Console.Out().Close()
        Console.Error().Close()
        Console.Out().WriteLine("HERE WE GO")
    End Sub

    <test>
    Private Shared Sub closest_console_color_picks_minimum_distance()
        assertion.equal(closest_console_color(1, 1, 1), ConsoleColor.Black)
        assertion.equal(closest_console_color(250, 5, 5), ConsoleColor.Red)
        assertion.equal(closest_console_color(5, 5, 250), ConsoleColor.Blue)
        assertion.equal(closest_console_color(250, 250, 5), ConsoleColor.Yellow)
        assertion.equal(closest_console_color(250, 250, 250), ConsoleColor.White)
    End Sub
End Class
