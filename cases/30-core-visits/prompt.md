Group the events of a website into visits. Write visits, which takes a gap and a sequence of events as curried arguments and returns a sequence of visits. The events are sorted by At, a time in seconds, but the users are mixed. Several events can have the same time.

- A visit holds the events of one user as long as no more than gap seconds lie between two successive events of this user. After a longer break the next event begins a new visit.
- Pages lists the pages in the order of the events, repetitions included. First and Last are the times of the first and the last event.
- A visit has ended as soon as an event of any user shows that more than gap seconds have passed since its last event. The result gives out a visit when it has ended, before any later event is read. At the end of the input all open visits end.
- If several visits end at once, they are sorted by First, then by User, ordinally.

The input may be infinite, so the result has to be lazy. It reads no event before the caller asks for a visit and none beyond the event that ends this visit. Each enumeration of the result reads the input once from the start and is independent of the others. If the caller stops early, the enumerator of the input is disposed. The number of open visits is small compared to the number of events, so a finished visit must not be kept.

This file is compiled before yours. Open it and do not repeat its types:

```fsharp
module Given

type Event = {
    User: string
    At: int
    Page: string
}

type Visit = {
    User: string
    First: int
    Last: int
    Pages: string list
}
```
