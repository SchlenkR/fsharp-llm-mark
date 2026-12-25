module Contract

open FsCheck
open Given
open Solution

let check (merge: Period list -> Period list) : unit =
    let config = Config.QuickThrowOnFailure.WithMaxTest(500).WithQuietOnSuccess(true).WithReplay(Some { Rnd = Rnd(20270114UL, 7UL); Size = None })
    Check.One(config, mergeProperty merge)
