You work on an F# 10 library for .NET 10. The project compiles Given.fs if the task has one, then your file Solution.fs, then Contract.fs, then Tests.fs. You write Solution.fs, a complete file with module Solution on its first line. The other files are fixed.

Work like a developer: write the file, build it, run the tests, read the messages and improve the code. You can do this as often as you like. The tests use equal expected found. They show typical cases only. After you finish, a larger set of checks runs that you cannot see. It covers everything the task asks for, so check your code against the task as well.

Use the tools for all of this. Call finish once Solution.fs is ready. Only the file at that moment counts.

No entry point, scripts or package directives. Use only FSharp.Core, the standard .NET libraries and the packages named in the task. The code must not access files, the network, processes, reflection or external tools.
