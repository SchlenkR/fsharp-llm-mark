module Contract

open Solution

type Problem =
    | SoldOut of item: string
    | CardDeclined

type Shop = {
    Reserve: string -> Async<Result<int, Problem>>
    Release: int -> Async<unit>
    Pay: decimal -> Async<Result<string, Problem>>
    Refund: string -> Async<unit>
}

let order (shop: Shop) (items: string list) (amount: decimal) : Async<Result<string, Problem>> =
    let reserveAll =
        saga {
            for item in items do
                let! _ = step (shop.Reserve item) shop.Release
                ()
        }

    saga {
        do! reserveAll

        if amount > 0m then
            let! _ = step (shop.Pay amount) shop.Refund
            ()

        return! step (shop.Reserve "gift") shop.Release
    }
    |> fun work -> saga { let! gift = work in return $"gift {gift}" }
    |> Saga.run
