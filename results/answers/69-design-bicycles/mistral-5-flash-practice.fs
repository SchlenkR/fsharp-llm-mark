module Solution

open System.Globalization

type AcceptedRepair = private AcceptedRepair of device: string

type QuotedRepair = private QuotedRepair of accepted: AcceptedRepair * price: decimal

type ApprovedRepair = private ApprovedRepair of quoted: QuotedRepair

type DeclinedRepair = private DeclinedRepair of quoted: QuotedRepair * reason: string

type FinishedRepair = private FinishedRepair of approved: ApprovedRepair * note: string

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
        QuotedRepair(repair, price)

    let approve (repair: QuotedRepair) : ApprovedRepair =
        ApprovedRepair repair

    let decline (reason: string) (repair: QuotedRepair) : DeclinedRepair =
        DeclinedRepair(repair, reason)

    let finish (note: string) (repair: ApprovedRepair) : FinishedRepair =
        FinishedRepair(repair, note)

    let invoice (repair: FinishedRepair) : decimal =
        let (FinishedRepair (ApprovedRepair (QuotedRepair (_, price)), _)) = repair
        price

    let private formatPrice (price: decimal) : string =
        price.ToString("F2", CultureInfo.InvariantCulture)

    let private deviceOfAccepted (AcceptedRepair device) = device

    let private quotedParts (QuotedRepair (accepted, price)) =
        deviceOfAccepted accepted, price

    let describe (repair: Repair) : string =
        match repair with
        | Accepted accepted ->
            let device = deviceOfAccepted accepted
            $"{device}: accepted"
        | Quoted quoted ->
            let device, price = quotedParts quoted
            $"{device}: quoted {formatPrice price}"
        | Approved (ApprovedRepair quoted) ->
            let device, price = quotedParts quoted
            $"{device}: approved {formatPrice price}"
        | Declined (DeclinedRepair (quoted, reason)) ->
            let device, price = quotedParts quoted
            $"{device}: declined {formatPrice price}, {reason}"
        | Finished (FinishedRepair (ApprovedRepair quoted, note)) ->
            let device, price = quotedParts quoted
            $"{device}: finished {formatPrice price}, {note}"
