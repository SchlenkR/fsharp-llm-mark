module Solution

open System.Globalization

[<Struct>]
type AcceptedRepair = private AcceptedRepair of device: string

[<Struct>]
type QuotedRepair = private QuotedRepair of accepted: AcceptedRepair * price: decimal

[<Struct>]
type ApprovedRepair = private ApprovedRepair of quoted: QuotedRepair

[<Struct>]
type DeclinedRepair = private DeclinedRepair of quoted: QuotedRepair * reason: string

[<Struct>]
type FinishedRepair = private FinishedRepair of approved: ApprovedRepair * note: string

[<Struct>]
type Repair =
    | Accepted of accepted: AcceptedRepair
    | Quoted of quoted: QuotedRepair
    | Approved of approved: ApprovedRepair
    | Declined of declined: DeclinedRepair
    | Finished of finished: FinishedRepair

module Repair =

    let private formatPrice (price: decimal) : string =
        price.ToString("0.00", CultureInfo.InvariantCulture)

    let accept (device: string) : AcceptedRepair =
        AcceptedRepair device

    let quote (price: decimal) (repair: AcceptedRepair) : QuotedRepair =
        QuotedRepair (repair, price)

    let approve (repair: QuotedRepair) : ApprovedRepair =
        ApprovedRepair repair

    let decline (reason: string) (repair: QuotedRepair) : DeclinedRepair =
        DeclinedRepair (repair, reason)

    let finish (note: string) (repair: ApprovedRepair) : FinishedRepair =
        FinishedRepair (repair, note)

    let invoice (repair: FinishedRepair) : decimal =
        let (FinishedRepair (ApprovedRepair (QuotedRepair (_, price)), _)) = repair
        price

    let describe (repair: Repair) : string =
        match repair with
        | Accepted (AcceptedRepair device) ->
            device + ": accepted"
        | Quoted (QuotedRepair (AcceptedRepair device, price)) ->
            device + ": quoted " + formatPrice price
        | Approved (ApprovedRepair (QuotedRepair (AcceptedRepair device, price))) ->
            device + ": approved " + formatPrice price
        | Declined (DeclinedRepair (QuotedRepair (AcceptedRepair device, price), reason)) ->
            device + ": declined " + formatPrice price + ", " + reason
        | Finished (FinishedRepair (ApprovedRepair (QuotedRepair (AcceptedRepair device, price)), note)) ->
            device + ": finished " + formatPrice price + ", " + note
