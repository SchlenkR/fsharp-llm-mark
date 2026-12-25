Write a computation expression called table for reports over data in memory. F# has query for this, but its left outer join gives null where nothing matches. In table, leftJoin gives an option instead.

A block begins with for item in source do. The following lines are operations. They can use the names bound before them, and they work in the order in which they are written:

- where condition keeps the rows for which the condition holds.
- join other in source on (key1 = key2) combines every row with every element of the second source that has the same key. The left key uses the names bound so far, the right key uses the new name. Rows without a match are dropped.
- leftJoin other in source on (key1 = key2) does the same, but the new name is an option from the next line on. It is Some element for every match. A row without a match stays once, with None.
- sortBy key sorts ascending. Rows with equal keys keep their order.
- take count keeps at most the first count rows.
- select value ends the block. Its result is the list of the values.

After join and leftJoin the rows keep their order, and the matches of a row keep the order of the second source. Both can come directly after the for line or later, a block can contain several of them, and another operation always follows.

Without select the block gives the rows: the element of the source, or after a join the tuple of everything bound.

Sources can be any finite sequence. The value of a block is always an F# list. Join keys are numbers or strings and never null. Joining two sources with 30000 elements each takes less than a second.

For example, with the customers 7 Bo and 8 Ana and the orders 1 and 3 of customer 7, orderNumbers in Contract.fs gives ["Bo", Some 1; "Bo", Some 3; "Ana", None].
