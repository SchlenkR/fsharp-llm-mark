module Solution

type AcceptedRepair = private AcceptedRepair of string
type QuotedRepair = private QuotedRepair of string * decimal
type ApprovedRepair = private ApprovedRepair of string * decimal
type DeclinedRepair = private DeclinedRepair of string * decimal * string
type FinishedRepair = private FinishedRepair of string * decimal * string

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
        match repair with
        | AcceptedRepair device -> QuotedRepair(device, price)

    let approve (repair: QuotedRepair) : ApprovedRepair =
        match repair with
        | QuotedRepair(device, price) -> ApprovedRepair(device, price)

    let decline (reason: string) (repair: QuotedRepair) : DeclinedRepair =
        match repair with
        | QuotedRepair(device, price) -> DeclinedRepair(device, price, reason)

    let finish (note: string) (repair: ApprovedRepair) : FinishedRepair =
        match repair with
        | ApprovedRepair(device, price) -> FinishedRepair(device, price, note)

    let invoice (repair: FinishedRepair) : decimal =
        match repair with
        | FinishedRepair(_, price, _) -> price

    let private formatPrice (price: decimal) : string =
        price.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture)

    let describe (repair: Repair) : string =
        match repair with
        | Accepted (AcceptedRepair device) ->
            device + ": accepted"
        | Quoted (QuotedRepair(device, price)) ->
            device + ": quoted " + formatPrice price
        | Approved (ApprovedRepair(device, price)) ->
            device + ": approved " + formatPrice price
        | Declined (DeclinedRepair(device, price, reason)) ->
            device + ": declined " + formatPrice price + ", " + reason
        | Finished (FinishedRepair(device, price, note)) ->
            device + ": finished " + formatPrice price + ", " + note
