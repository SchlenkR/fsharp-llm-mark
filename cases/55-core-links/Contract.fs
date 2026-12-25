module Contract

open Solution

type LinkProblem =
    | NotFound of url: string
    | TimedOut

let checkLinks (check: string -> Async<Result<int, LinkProblem>>) (urls: string list) : Async<Result<int list, LinkProblem>> =
    traverseParallel 3 check urls
