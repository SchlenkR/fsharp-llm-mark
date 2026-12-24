module Solution

type AcceptedRepair = private | AcceptedRepair of string

type QuotedRepair = private | QuotedRepair of string * decimal

type ApprovedRepair = private | ApprovedRepair of string * decimal

type DeclinedRepair = private | DeclinedRepair of string * decimal * string

type FinishedRepair = private | FinishedRepair of string * decimal * string

type Repair =
    | Accepted of AcceptedRepair
    | Quoted of QuotedRepair
    | Approved of ApprovedRepair
    | Declined of DeclinedRepair
    | Finished of FinishedRepair

module Repair =
    let accept device = AcceptedRepair device

    let quote price (AcceptedRepair device) = QuotedRepair (device, price)

    let approve (QuotedRepair (device, price)) = ApprovedRepair (device, price)

    let decline reason (QuotedRepair (device, price)) =
        DeclinedRepair (device, price, reason)

    let finish note (ApprovedRepair (device, price)) =
        FinishedRepair (device, price, note)

    let invoice (FinishedRepair (_, price, _)) = price

    let describe =
        function
        | Accepted (AcceptedRepair device) -> sprintf "%s: accepted" device
        | Quoted (QuotedRepair (device, price)) ->
            sprintf "%s: quoted %.2f" device price
        | Approved (ApprovedRepair (device, price)) ->
            sprintf "%s: approved %.2f" device price
        | Declined (DeclinedRepair (device, price, reason)) ->
            sprintf "%s: declined %.2f, %s" device price reason
        | Finished (FinishedRepair (device, price, note)) ->
            sprintf "%s: finished %.2f, %s" device price note
