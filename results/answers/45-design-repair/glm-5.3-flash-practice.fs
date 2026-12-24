module Solution

open System.Globalization

type AcceptedRepair = private AcceptedRepair of device: string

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

[<RequireQualifiedAccess>]
module Repair =

    let accept device = AcceptedRepair device

    let quote price (AcceptedRepair device) = QuotedRepair(device, price)

    let approve (QuotedRepair (device, price)) = ApprovedRepair(device, price)

    let decline reason (QuotedRepair (device, price)) = DeclinedRepair(device, price, reason)

    let finish note (ApprovedRepair (device, price)) = FinishedRepair(device, price, note)

    let invoice (FinishedRepair (_, price, _)) = price

    let describe (repair: Repair) =
        let format (price: decimal) = price.ToString("0.00", CultureInfo.InvariantCulture)

        match repair with
        | Accepted (AcceptedRepair device) -> $"{device}: accepted"
        | Quoted (QuotedRepair (device, p)) -> $"{device}: quoted {format p}"
        | Approved (ApprovedRepair (device, p)) -> $"{device}: approved {format p}"
        | Declined (DeclinedRepair (device, p, reason)) -> $"{device}: declined {format p}, {reason}"
        | Finished (FinishedRepair (device, p, note)) -> $"{device}: finished {format p}, {note}"
