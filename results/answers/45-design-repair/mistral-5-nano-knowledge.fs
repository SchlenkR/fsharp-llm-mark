module Solution

type AcceptedRepair = private AcceptedRepair of string

type QuotedRepair = private QuotedRepair of AcceptedRepair * decimal

type ApprovedRepair = private ApprovedRepair of QuotedRepair

type DeclinedRepair = private DeclinedRepair of QuotedRepair * string

type FinishedRepair = private FinishedRepair of ApprovedRepair * string

module Repair =
    let accept device =
        AcceptedRepair device

    let quote price (repair: AcceptedRepair) =
        QuotedRepair (repair, price)

    let approve (repair: QuotedRepair) =
        ApprovedRepair repair

    let decline reason (repair: QuotedRepair) =
        DeclinedRepair (repair, reason)

    let finish note (repair: ApprovedRepair) =
        FinishedRepair (repair, note)

    let invoice (repair: FinishedRepair) =
        let (FinishedRepair (ApprovedRepair (QuotedRepair (_, price)))) = repair
        price

type Repair =
    | Accepted of AcceptedRepair
    | Quoted of QuotedRepair
    | Approved of ApprovedRepair
    | Declined of DeclinedRepair
    | Finished of FinishedRepair

module Repair =
    let private formatPrice (price: decimal) =
        price.ToString("F2", System.Globalization.CultureInfo.InvariantCulture)

    let describe repair =
        match repair with
        | Accepted (AcceptedRepair device) ->
            sprintf "%s: accepted" device
        | Quoted (QuotedRepair (AcceptedRepair device, price)) ->
            sprintf "%s: quoted %s" device (formatPrice price)
        | Approved (ApprovedRepair (QuotedRepair (AcceptedRepair device, price))) ->
            sprintf "%s: approved %s" device (formatPrice price)
        | Declined (DeclinedRepair (QuotedRepair (AcceptedRepair device, price), reason)) ->
            sprintf "%s: declined %s, %s" device (formatPrice price) reason
        | Finished (FinishedRepair (ApprovedRepair (QuotedRepair (AcceptedRepair device, price)), note)) ->
            sprintf "%s: finished %s, %s" device (formatPrice price) note
