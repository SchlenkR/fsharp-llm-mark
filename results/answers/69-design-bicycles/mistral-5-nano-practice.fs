module Solution

open System.Globalization

type AcceptedRepair = private AcceptedRepair of string

type QuotedRepair = private QuotedRepair of device: string * price: decimal

type ApprovedRepair = private ApprovedRepair of device: string * price: decimal

type DeclinedRepair = private DeclinedRepair of device: string * price: decimal * reason: string

type FinishedRepair = private FinishedRepair of device: string * price: decimal * note: string

type Repair =
    | Accepted of AcceptedRepair
    | Quoted of QuotedRepair
    | Approved of ApprovedRepair
    | Declined of DeclinedRepair
    | Finished of FinishedRepair

module Repair =
    let accept (device: string) : AcceptedRepair =
        AcceptedRepair device

    let quote (price: decimal) (repair: AcceptedRepair) : QuotedRepair =
        let (AcceptedRepair device) = repair
        QuotedRepair (device, price)

    let approve (repair: QuotedRepair) : ApprovedRepair =
        let (QuotedRepair (device, price)) = repair
        ApprovedRepair (device, price)

    let decline (reason: string) (repair: QuotedRepair) : DeclinedRepair =
        let (QuotedRepair (device, price)) = repair
        DeclinedRepair (device, price, reason)

    let finish (note: string) (repair: ApprovedRepair) : FinishedRepair =
        let (ApprovedRepair (device, price)) = repair
        FinishedRepair (device, price, note)

    let invoice (repair: FinishedRepair) : decimal =
        let (FinishedRepair (_, price, _)) = repair
        price

    let private formatPrice (price: decimal) : string =
        price.ToString("F2", CultureInfo.InvariantCulture)

    let describe (repair: Repair) : string =
        match repair with
        | Accepted (AcceptedRepair device) ->
            $"{device}: accepted"
        | Quoted (QuotedRepair (device, price)) ->
            $"{device}: quoted {formatPrice price}"
        | Approved (ApprovedRepair (device, price)) ->
            $"{device}: approved {formatPrice price}"
        | Declined (DeclinedRepair (device, price, reason)) ->
            $"{device}: declined {formatPrice price}, {reason}"
        | Finished (FinishedRepair (device, price, note)) ->
            $"{device}: finished {formatPrice price}, {note}"
