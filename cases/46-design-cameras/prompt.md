Write the core of a desk that lends cameras: a type Desk and a module Desk with empty, decide and evolve. Commands ask for something, events are facts.

- Desk.decide takes a command and a desk and returns the events that follow, or a Rejection. It changes nothing.
- Desk.evolve takes a desk and an event and returns the new desk. It gets only events that decide has produced, in their order, and never fails.
- Desk.empty knows no camera.

The rules for decide:

- Register: AlreadyRegistered if the desk knows the camera. Otherwise it is registered and available.
- Lend: UnknownCamera, or LentTo with the present borrower if it is not available. Otherwise it is lent.
- Return: UnknownCamera, NotLent if it is available, LentTo with the present borrower if somebody else has it. Otherwise it is returned.
- HandOver passes a camera from one person directly to another. It is checked like a return by the first person. The events are a return and a new loan. Handing over to oneself is allowed.

Other files get a Desk only from Desk.empty and Desk.evolve. They can neither build nor change one in another way. More cases will be added to Command and Event. decide and evolve must then cause a compiler warning for the missing case. The representation of Desk is up to you. Choose one in which a camera cannot be available and lent at the same time.

This file is compiled before yours. Open it and do not repeat its types:

```fsharp
module Given

type Camera = Camera of string
type Person = Person of string

type Command =
    | Register of Camera
    | Lend of Camera * Person
    | Return of Camera * Person
    | HandOver of Camera * from: Person * recipient: Person

type Event =
    | Registered of Camera
    | Lent of Camera * Person
    | Returned of Camera

type Rejection =
    | AlreadyRegistered
    | UnknownCamera
    | NotLent
    | LentTo of Person
```
