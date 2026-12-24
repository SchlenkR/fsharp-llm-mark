module Solution

// A flow carries its state explicitly. The state is erased to obj so that
// different let! lines (and different nested flows) can have different state
// types. Init is called once for a run; Step is called once per input.
type private PreviousState<'a> =
    { Seen: bool
      Value: 'a }

type private ScanState<'s> =
    { Value: 's }

type private BindState =
    { Source: obj
      Rest: obj option }

type private DelayState =
    { Inner: obj option }

type Flow<'i, 'o> =
    { Init: unit -> obj
      Step: 'i -> obj -> 'o * obj }

let private emptyState : obj = Unchecked.defaultof<obj>

let input : Flow<'i, 'i> =
    { Init = fun () -> emptyState
      Step = fun value _ -> value, emptyState }

let previous (start: 'a) (value: 'a) : Flow<'i, 'a> =
    { Init = fun () -> box { Seen = false; Value = start }
      Step = fun _ state ->
          let old = state :?> PreviousState<'a>
          let result = if old.Seen then old.Value else start
          result, box { Seen = true; Value = value } }

let scan (folder: 's -> 'a -> 's) (start: 's) (value: 'a) : Flow<'i, 's> =
    { Init = fun () -> box { Value = start }
      Step = fun _ state ->
          let old = state :?> ScanState<'s>
          let newValue = folder old.Value value
          newValue, box { Value = newValue } }

type FlowBuilder() =
    member _.Return(value: 'o) : Flow<'i, 'o> =
        { Init = fun () -> emptyState
          Step = fun _ _ -> value, emptyState }

    member _.ReturnFrom(flow: Flow<'i, 'o>) : Flow<'i, 'o> = flow

    member _.Bind(source: Flow<'i, 'a>, next: 'a -> Flow<'i, 'b>) : Flow<'i, 'b> =
        { Init = fun () ->
            box { Source = source.Init ()
                  Rest = None }
          Step = fun inputValue state ->
            let bindState = state :?> BindState
            let value, sourceState = source.Step inputValue bindState.Source
            let restFlow = next value
            match bindState.Rest with
            | None ->
                let restState = restFlow.Init ()
                let result, nextRestState = restFlow.Step inputValue restState
                result, box { Source = sourceState; Rest = Some nextRestState }
            | Some restState ->
                let result, nextRestState = restFlow.Step inputValue restState
                result, box { Source = sourceState; Rest = Some nextRestState } }

    member _.Delay(body: unit -> Flow<'i, 'o>) : Flow<'i, 'o> =
        { Init = fun () -> box { Inner = None }
          Step = fun inputValue state ->
            let delayState = state :?> DelayState
            let current = body ()
            match delayState.Inner with
            | None ->
                let innerState = current.Init ()
                let result, nextInnerState = current.Step inputValue innerState
                result, box { Inner = Some nextInnerState }
            | Some innerState ->
                let result, nextInnerState = current.Step inputValue innerState
                result, box { Inner = Some nextInnerState } }

let flow = FlowBuilder()

let run (flow: Flow<'i, 'o>) (inputs: 'i list) : 'o list =
    let mutable state = flow.Init ()
    inputs
    |> List.map (fun inputValue ->
        let output, nextState = flow.Step inputValue state
        state <- nextState
        output)
