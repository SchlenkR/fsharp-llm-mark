module Solution

type AcceptedRepair = private { AcceptedDevice: string }
type QuotedRepair = private { QuotedDevice: string; QuotedPrice: decimal }
type ApprovedRepair = private { ApprovedDevice: string; ApprovedPrice: decimal }
type DeclinedRepair = private { DeclinedDevice: string; DeclinedPrice: decimal; DeclinedReason: string }
type FinishedRepair = private { FinishedDevice: string; FinishedPrice: decimal; FinishedNote: string }

type Repair =
    | Accepted of AcceptedRepair
    | Quoted of QuotedRepair
    | Approved of ApprovedRepair
    | Declined of DeclinedRepair
    | Finished of FinishedRepair

[<CompilationRepresentation(CompilationRepresentationFlags.ModuleSuffix)>]
module Repair =
    let private formatPrice (price: decimal) =
        price.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture)

    let accept (device: string) : AcceptedRepair =
        { AcceptedDevice = device }

    let quote (price: decimal) (accepted: AcceptedRepair) : QuotedRepair =
        { QuotedDevice = accepted.AcceptedDevice
          QuotedPrice = price }

    let approve (quoted: QuotedRepair) : ApprovedRepair =
        { ApprovedDevice = quoted.QuotedDevice
          ApprovedPrice = quoted.QuotedPrice }

    let decline (reason: string) (quoted: QuotedRepair) : DeclinedRepair =
        { DeclinedDevice = quoted.QuotedDevice
          DeclinedPrice = quoted.QuotedPrice
          DeclinedReason = reason }

    let finish (note: string) (approved: ApprovedRepair) : FinishedRepair =
        { FinishedDevice = approved.ApprovedDevice
          FinishedPrice = approved.ApprovedPrice
          FinishedNote = note }

    let invoice (finished: FinishedRepair) : decimal =
        finished.FinishedPrice

    let describe (repair: Repair) : string =
        match repair with
        | Accepted accepted -> $"{accepted.AcceptedDevice}: accepted"
        | Quoted quoted -> $"{quoted.QuotedDevice}: quoted {formatPrice quoted.QuotedPrice}"
        | Approved approved -> $"{approved.ApprovedDevice}: approved {formatPrice approved.ApprovedPrice}"
        | Declined declined ->
            $"{declined.DeclinedDevice}: declined {formatPrice declined.DeclinedPrice}, {declined.DeclinedReason}"
        | Finished finished ->
            $"{finished.FinishedDevice}: finished {formatPrice finished.FinishedPrice}, {finished.FinishedNote}"
