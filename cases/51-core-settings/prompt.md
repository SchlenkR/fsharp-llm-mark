Two people have changed the same settings independently. Write merge, which joins both versions with the help of the original. It takes the original, my version and their version as curried arguments, each a Map<string, Node>, and returns a Result with the merged map or the list of all conflicts.

A node is a value or a group with further nodes. An entry can be added, changed or removed on each side. For every name:

- If both sides agree, that is the result. This also holds if both have removed the entry.
- If only one side differs from the original, its version counts, removals included.
- If both sides differ from the original and from each other, and both have a group there, the groups are merged by the same rules. If the original has no group there, it counts as an empty group.
- Everything else is a conflict.

A conflict has the full path of names from the outermost group to the entry, and the node of each side, None if it has been removed. The conflicts are sorted: within a group by name, ordinally, and the conflicts inside a group stand where the group stands. An empty group is not the same as a missing one.

This file is compiled before yours. Open it and do not repeat its types:

```fsharp
module Given

type Node =
    | Value of string
    | Group of Map<string, Node>

type Conflict = {
    Path: string list
    Mine: Node option
    Theirs: Node option
}
```
