module Solution

open System.Globalization
open Microsoft.FSharp.Core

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

[<CompilationRepresentation(CompilationRepresentationFlags.ModuleSuffix)>]
module Repair =
    let accept (device: string) : AcceptedRepair = AcceptedRepair device

    let quote (price: decimal) (accepted: AcceptedRepair) : QuotedRepair =
        QuotedRepair (accepted, price)

    let approve (quoted: QuotedRepair) : ApprovedRepair = ApprovedRepair quoted

    let decline (reason: string) (quoted: QuotedRepair) : DeclinedRepair =
        DeclinedRepair (quoted, reason)

    let finish (note: string) (approved: ApprovedRepair) : FinishedRepair =
        FinishedRepair (approved, note)

    let private formatPrice (price: decimal) : string =
        price.ToString("0.00", CultureInfo.InvariantCulture)

    let invoice (finished: FinishedRepair) : decimal =
        match finished with
        | FinishedRepair (ApprovedRepair (QuotedRepair (_, price)), _) -> price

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
