module Solution

open System.Globalization

type AcceptedState = interface end
type QuotedState = interface end
type ApprovedState = interface end
type DeclinedState = interface end
type FinishedState = interface end

type Job<'state> = private {
    Device: string
    Price: decimal
    Text: string
}

type Repair =
    | Accepted of Job<AcceptedState>
    | Quoted of Job<QuotedState>
    | Approved of Job<ApprovedState>
    | Declined of Job<DeclinedState>
    | Finished of Job<FinishedState>

module Repair =
    let accept device : Job<AcceptedState> = { Device = device; Price = 0m; Text = "" }
    let quote price (job: Job<AcceptedState>) : Job<QuotedState> = { Device = job.Device; Price = price; Text = "" }
    let approve (job: Job<'any>) : Job<ApprovedState> = { Device = job.Device; Price = job.Price; Text = "" }
    let decline reason (job: Job<QuotedState>) : Job<DeclinedState> = { Device = job.Device; Price = job.Price; Text = reason }
    let finish note (job: Job<ApprovedState>) : Job<FinishedState> = { Device = job.Device; Price = job.Price; Text = note }
    let invoice (job: Job<FinishedState>) = job.Price

    let private line state (job: Job<'state>) =
        let price = job.Price.ToString("0.00", CultureInfo.InvariantCulture)
        $"{job.Device}: {state} {price}"

    let describe repair =
        match repair with
        | Accepted it -> $"{it.Device}: accepted"
        | Quoted it -> line "quoted" it
        | Approved it -> line "approved" it
        | Declined it -> $"""{line "declined" it}, {it.Text}"""
        | Finished it -> $"""{line "finished" it}, {it.Text}"""
