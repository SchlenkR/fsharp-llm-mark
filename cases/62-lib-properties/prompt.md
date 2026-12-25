Write property-based tests with FsCheck 3.6.0 for a function you do not have. The function is called merge and has the type Period list -> Period list. A Period is a range of whole days, both ends included. merge joins periods:

1. The result covers exactly the days that the input covers, no more and no fewer.
2. The result is sorted by First, ascending.
3. Two periods of the result neither overlap nor follow each other without a gap. 1 to 3 and 4 to 6 become 1 to 6.
4. In every period of the result First is not greater than Last.

Write mergeProperty. It takes merge as its argument and returns a Property that Check.One can run.

- The property holds for every correct merge.
- It runs with 500 generated inputs against several faulty versions. Each of them breaks one of the four rules for some lists with up to 6 periods within the days 1 to 20. The property must fail for each of them.
- merge accepts only periods whose First is not greater than Last and may throw for others. Give it valid input only, and give it lists with zero, one and more periods in any order.
- A failure names the rule that is broken.
- Check the rules on the result. Do not write merge a second time to compare with it.

This file is compiled before yours. Open it and do not repeat its types:

```fsharp
module Given

type Period = {
    First: int
    Last: int
}
```
