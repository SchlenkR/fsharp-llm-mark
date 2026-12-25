Write a computation expression called validate and three small functions for checking forms with nested parts. A check gives either a value or a list of issues. An issue says what is wrong and where.

This file is compiled before yours. Open it and do not repeat its types:

```fsharp
module Given

type PathPart =
    | Field of name: string
    | Item of index: int

type Issue<'problem> = {
    Path: PathPart list
    Problem: 'problem
}

type Check<'value, 'problem> = Result<'value, Issue<'problem> list>
```

For example, an order form whose second line has no quantity gives this issue:

```fsharp
{ Path = [Field "lines"; Item 1; Field "quantity"]; Problem = TooSmall 1 }
```

The functions take their arguments curried, in the order given here:

- ensure takes a problem and a condition. If the condition is false, the check fails with this problem and an empty path. Otherwise it gives unit.
- field takes a name and a check. It puts Field name in front of the path of every issue in the check.
- each takes a function and a list and applies the function once to every item, in order, also after an item has failed. It gives the list of all values, or the issues of all items in the order of the items. Item index is put in front of the path of an item's issues. The first item has index 0.

Inside validate:

- let! ... and! ... joins independent checks. All of them run once, in the order in which they are written, also if an earlier one fails. If some fail, the result has the issues of all of them in this order. Any number of and! branches works, and their values can have different types.
- A let! or do! that follows another one depends on it. After a failure the rest of the block does not run.
- return gives a value, return! gives the result of a check.

A block contains only let, let!, and!, do!, return and return!, and it ends with return or return!. if without else and loops are not needed. A failed check always has at least one issue. Everything works for any type of value and any type of problem, including types without equality.
