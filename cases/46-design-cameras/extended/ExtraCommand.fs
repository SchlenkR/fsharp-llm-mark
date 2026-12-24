module Given

type Camera = Camera of string
type Person = Person of string

type Command =
    | Register of Camera
    | Lend of Camera * Person
    | Return of Camera * Person
    | HandOver of Camera * from: Person * recipient: Person
    | ExtraCommand of Camera

type Event =
    | Registered of Camera
    | Lent of Camera * Person
    | Returned of Camera

type Rejection =
    | AlreadyRegistered
    | UnknownCamera
    | NotLent
    | LentTo of Person
