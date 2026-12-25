module Solution

open System.Globalization

/// A repair that has been accepted, but not yet quoted.
type AcceptedState =
    private { Device: string }

/// A repair that has been quoted, but neither approved nor declined.
type QuotedState =
    private { Device: string
              Price: decimal }

/// A repair whose quote has been approved, but which is not finished yet.
type ApprovedState =
    private { Device: string
              Price: decimal }

/// A repair whose quote has been declined.
type DeclinedState =
    private { Device: string
              Price: decimal
              Reason: string }

/// A repair that has been finished.
type FinishedState =
    private { Device: string
              Price: decimal
              Note: string }

/// A bicycle repair in whichever of the five states it currently is.
type Repair =
    | Accepted of AcceptedState
    | Quoted of QuotedState
    | Approved of ApprovedState
    | Declined of DeclinedState
    | Finished of FinishedState

/// Functions that move a repair through the workshop workflow.
[<CompilationRepresentation(CompilationRepresentationFlags.ModuleSuffix)>]
module Repair =

    let private priceText (price: decimal) : string =
        price.ToString("F2", CultureInfo.InvariantCulture)

    /// Accepts a device for repair.
    let accept (device: string) : AcceptedState =
        { Device = device }

    /// Puts a price on an accepted repair.
    let quote (price: decimal) (accepted: AcceptedState) : QuotedState =
        { Device = accepted.Device
          Price = price }

    /// Approves the quote of a quoted repair.
    let approve (quoted: QuotedState) : ApprovedState =
        { Device = quoted.Device
          Price = quoted.Price }

    /// Declines the quote of a quoted repair, recording why.
    let decline (reason: string) (quoted: QuotedState) : DeclinedState =
        { Device = quoted.Device
          Price = quoted.Price
          Reason = reason }

    /// Finishes an approved repair, recording a note.
    let finish (note: string) (approved: ApprovedState) : FinishedState =
        { Device = approved.Device
          Price = approved.Price
          Note = note }

    /// The price to invoice for a finished repair.
    let invoice (finished: FinishedState) : decimal =
        finished.Price

    /// One line of text describing a repair.
    let describe (repair: Repair) : string =
        match repair with
        | Accepted accepted -> $"{accepted.Device}: accepted"
        | Quoted quoted -> $"{quoted.Device}: quoted {priceText quoted.Price}"
        | Approved approved -> $"{approved.Device}: approved {priceText approved.Price}"
        | Declined declined -> $"{declined.Device}: declined {priceText declined.Price}, {declined.Reason}"
        | Finished finished -> $"{finished.Device}: finished {priceText finished.Price}, {finished.Note}"
