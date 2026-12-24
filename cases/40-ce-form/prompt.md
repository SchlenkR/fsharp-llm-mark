Write a computation expression called validate and three small functions for checking forms with nested parts. A check has the type Result<'a, Issue<'problem> list>. An Issue says what is wrong and where.

- ensure takes a problem and a condition as curried arguments. If the condition is false, the check fails with this problem and an empty path. Otherwise it gives unit.
- field takes a name and a check and puts the name in front of the path of every issue in it.
- each takes a function and a list, applies the function to every item and returns a check with the list of all values. The issues of an item get its position in front of their path, "0" for the first item. All items are checked, and all issues are kept in the order of the items.
- let! ... and! ... joins independent checks. All of them are evaluated, also if an earlier one fails, and all their issues are collected in the order in which the checks are written. Any number of and! branches works, with different value types and with patterns such as () or _ on the left.
- Several let! or do! one after the other depend on each other. After a failure the later ones are not evaluated.
- return, return! with a check and if without else are supported.

Any type of problem must work. All functions are curried.

This file is compiled before yours. Open it and do not repeat its types:

```fsharp
module Given

type Issue<'problem> = {
    Path: string list
    Problem: 'problem
}
```
