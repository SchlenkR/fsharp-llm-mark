module Solution

open System
open System.Collections.Generic
open System.Threading

let traverseParallel limit (check: 'a -> Async<Result<'b, 'e>>) (items: 'a list) :
    Async<Result<'b list, 'e>> =
  async {
    let! outerToken = Async.CancellationToken
    let input = List.toArray items

    if input.Length = 0 then
      return Ok []
    else
      return!
        Async.FromContinuations(fun (successCont, exceptionCont, cancellationCont) ->
          let cancellationSource =
            CancellationTokenSource.CreateLinkedTokenSource(outerToken)

          let results = Array.zeroCreate<'b> input.Length
          let gate = obj ()
          let actions = Queue<unit -> unit>()

          let mutable nextIndex = 0
          let mutable running = 0
          let mutable finished = false
          let mutable draining = false
          let mutable registrationReady = false
          let mutable registrationDisposed = false
          let mutable outerRegistration = Unchecked.defaultof<CancellationTokenRegistration>
          let mutable cancellationSourceDisposed = false

          let disposeRegistration () =
            let registration, shouldDispose =
              lock gate (fun () ->
                if registrationReady && not registrationDisposed then
                  registrationDisposed <- true
                  outerRegistration, true
                else
                  Unchecked.defaultof<CancellationTokenRegistration>, false)

            if shouldDispose then
              registration.Dispose()

          let disposeCancellationSourceIfDone () =
            let shouldDispose =
              lock gate (fun () ->
                if finished && running = 0 && not cancellationSourceDisposed then
                  cancellationSourceDisposed <- true
                  true
                else
                  false)

            if shouldDispose then
              cancellationSource.Dispose()

          let cancelChildren () =
            try
              cancellationSource.Cancel()
            with _ ->
              ()

          let rec enqueue action =
            let shouldDrain =
              lock gate (fun () ->
                actions.Enqueue(action)

                if draining then
                  false
                else
                  draining <- true
                  true)

            if shouldDrain then
              try
                let mutable drain = true

                while drain do
                  let next =
                    lock gate (fun () ->
                      if actions.Count = 0 then
                        draining <- false
                        None
                      else
                        Some(actions.Dequeue()))

                  match next with
                  | None -> drain <- false
                  | Some action -> action ()
              with _ ->
                lock gate (fun () -> draining <- false)
                reraise()

          and deliver successResult errorResult cancellationResult cancelThem =
            if cancelThem then
              cancelChildren ()

            disposeRegistration ()
            disposeCancellationSourceIfDone ()

            match successResult with
            | Some result -> successCont result
            | None ->
              match errorResult with
              | Some ex -> exceptionCont ex
              | None ->
                match cancellationResult with
                | Some ex -> cancellationCont ex
                | None -> ()

          and completeSuccess index result =
            let mutable successResult = None
            let mutable cancellationResult = None
            let mutable pumpNeeded = false
            let mutable cancelThem = false

            lock gate (fun () ->
              running <- running - 1

              if not finished && outerToken.IsCancellationRequested then
                finished <- true
                cancellationResult <- Some(OperationCanceledException(outerToken))
              elif not finished then
                match result with
                | Ok value ->
                  results[index] <- value

                  if nextIndex = input.Length && running = 0 then
                    finished <- true
                    successResult <- Some(Ok(List.ofArray results))
                  else
                    pumpNeeded <- true
                | Error error ->
                  finished <- true
                  cancelThem <- true
                  successResult <- Some(Error error))

            match successResult with
            | Some _ -> deliver successResult None None cancelThem
            | None ->
              match cancellationResult with
              | Some ex -> deliver None None (Some ex) true
              | None ->
                disposeCancellationSourceIfDone ()
                if pumpNeeded then
                  enqueue pump

          and completeException ex =
            let mutable failed = false
            let mutable cancelled = false

            lock gate (fun () ->
              running <- running - 1

              if not finished && outerToken.IsCancellationRequested then
                finished <- true
                cancelled <- true
              elif not finished then
                finished <- true
                failed <- true)

            if failed then
              deliver None (Some ex) None true
            elif cancelled then
              deliver None None (Some(OperationCanceledException(outerToken))) true
            else
              disposeCancellationSourceIfDone ()

          and completeChildCancellation index (ex: OperationCanceledException) =
            let mutable cancelled = false

            lock gate (fun () ->
              running <- running - 1

              if not finished then
                finished <- true
                cancelled <- true)

            if cancelled then
              deliver None None (Some ex) true
            disposeCancellationSourceIfDone ()

          and completeCancellation (ex: OperationCanceledException) =
            let mutable cancelled = false

            lock gate (fun () ->
              if not finished then
                finished <- true
                cancelled <- true)

            if cancelled then
              deliver None None (Some ex) true
            disposeCancellationSourceIfDone ()

          and startChild index item =
            let shouldStart =
              lock gate (fun () ->
                not finished && not cancellationSource.IsCancellationRequested)

            if not shouldStart then
              completeChildCancellation index (OperationCanceledException())
            else
              try
                Async.StartWithContinuations(
                  async { return! check item },
                  (fun result -> completeSuccess index result),
                  completeException,
                  (fun ex -> completeChildCancellation index ex),
                  cancellationSource.Token)
              with ex ->
                completeException ex

          and pump () =
            let mutable continuePumping = true

            while continuePumping do
              let next =
                lock gate (fun () ->
                  if finished || nextIndex >= input.Length || running >= limit then
                    None
                  else
                    let index = nextIndex
                    nextIndex <- nextIndex + 1
                    running <- running + 1
                    Some(index, input[index]))

              match next with
              | None -> continuePumping <- false
              | Some(index, item) -> startChild index item

          let registration =
            outerToken.Register(fun () ->
              completeCancellation(OperationCanceledException(outerToken)))

          let disposeNow =
            lock gate (fun () ->
              outerRegistration <- registration
              registrationReady <- true
              finished)

          if disposeNow then
            disposeRegistration ()

          enqueue pump)
  }
