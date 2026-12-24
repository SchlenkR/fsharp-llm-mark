module Solution

open System.Globalization

/// A device that has been taken in by the workshop.
type Acceptance = { Device: string }

/// An accepted repair with a price attached to it.
type Quotation = { Acceptance: Acceptance; Price: decimal }

/// A quoted repair that the customer has agreed to.
type Approval = { Quotation: Quotation }

/// A quoted repair that the customer has turned down.
type Refusal = { Quotation: Quotation; Reason: string }

/// An approved repair that the work has been carried out on.
type Completion = { Approval: Approval; Note: string }

/// Every repair on the board, whatever state it is in.
type Repair =
    | Accepted of Acceptance
    | Quoted of Quotation
    | Approved of Approval
    | Declined of Refusal
    | Finished of Completion

module Repair =

    let private money (price: decimal) = price.ToString("0.00", CultureInfo.InvariantCulture)

    let private device (acceptance: Acceptance) = acceptance.Device

    /// Take a device in.
    let accept (name: string) : Acceptance = { Device = name }

    /// Put a price on an accepted repair.
    let quote (price: decimal) (accepted: Acceptance) : Quotation =
        { Acceptance = accepted; Price = price }

    /// Agree to a quoted repair.
    let approve (quoted: Quotation) : Approval = { Quotation = quoted }

    /// Turn down a quoted repair.
    let decline (reason: string) (quoted: Quotation) : Refusal =
        { Quotation = quoted; Reason = reason }

    /// Record the work done on an approved repair.
    let finish (note: string) (approved: Approval) : Completion =
        { Approval = approved; Note = note }

    /// The price charged for a finished repair.
    let invoice (finished: Completion) : decimal = finished.Approval.Quotation.Price

    /// One line for the board.
    let describe (repair: Repair) : string =
        match repair with
        | Accepted acceptance -> sprintf "%s: accepted" (device acceptance)
        | Quoted quoted ->
            sprintf "%s: quoted %s" (device quoted.Acceptance) (money quoted.Price)
        | Approved approved ->
            sprintf "%s: approved %s"
                (device approved.Quotation.Acceptance)
                (money approved.Quotation.Price)
        | Declined declined ->
            sprintf "%s: declined %s, %s"
                (device declined.Quotation.Acceptance)
                (money declined.Quotation.Price)
                declined.Reason
        | Finished finished ->
            sprintf "%s: finished %s, %s"
                (device finished.Approval.Quotation.Acceptance)
                (money finished.Approval.Quotation.Price)
                finished.Note
