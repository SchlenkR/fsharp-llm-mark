Write a computation expression called table that queries lists the way SQL does. A block begins with for item in source do, where source can be any sequence. The following lines are operations. They can use the names bound before them, and they work in the order in which they are written:

- where condition keeps the rows for which the condition holds.
- join other in source on (key1 = key2) combines every row with every element of the second source that has the same key. The left key uses the names bound so far, the right one the new name. From here on all names can be used. The rows keep their order, and for each row the matches keep the order of the second source. Rows without a match are dropped. There can be several joins in one block.
- sortBy key sorts ascending by the key. Rows with equal keys keep their order.
- take count keeps at most the first count rows.
- groupBy key ends the use of the names. Its result is a list of pairs, each with a key and the rows with this key. The keys have the order of their first appearance. A row is the element of the source, or a tuple if the block has joined.
- select value ends the use of the names too. Its result is the list of the values.

Without groupBy or select the block gives the rows. The value of a block is always an F# list. Conditions, keys and values are written directly after the operation, without fun. Keys can be of any type that supports the comparison needed. The second source of a join must be read only once, and joining two lists with 20000 elements each takes less than a second.
