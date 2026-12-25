module Given

type PathPart =
    | Field of name: string
    | Item of index: int

type Issue<'problem> = {
    Path: PathPart list
    Problem: 'problem
}

type Check<'value, 'problem> = Result<'value, Issue<'problem> list>
