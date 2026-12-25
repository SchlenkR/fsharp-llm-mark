module Contract

open System
open Solution

type DatabaseId = DatabaseId of int
type InvitationId = InvitationId of int

type SetupError =
    | NoDatabaseLeft
    | UnknownTemplate of template: string
    | HostTaken of host: string
    | NoSeatLeft of mail: string

/// A region that does not answer throws a TimeoutException.
type Hosting = {
    CreateDatabase: string -> Async<Result<DatabaseId, SetupError>>
    DropDatabase: DatabaseId -> Async<unit>
    LoadTemplate: string -> DatabaseId -> Async<Result<unit, SetupError>>
    AddHost: string -> Async<Result<unit, SetupError>>
    RemoveHost: string -> Async<unit>
    Invite: string -> Async<Result<InvitationId, SetupError>>
    Revoke: InvitationId -> Async<unit>
}

type Workspace = {
    Template: string
    Host: string option
    Members: string list
}

let createDatabase (hosting: Hosting) template region =
    saga {
        let! id = step (hosting.CreateDatabase region) hosting.DropDatabase
        do! step (hosting.LoadTemplate template id) (fun () -> async.Return ())
        return id
    }

let createDatabaseInAnyRegion (hosting: Hosting) template =
    saga {
        try
            return! createDatabase hosting template "west"
        with :? TimeoutException ->
            return! createDatabase hosting template "north"
    }

/// Sets up everything or leaves nothing behind.
let setUp (hosting: Hosting) (workspace: Workspace) : Async<Result<DatabaseId, SetupError>> =
    saga {
        let! id = createDatabaseInAnyRegion hosting workspace.Template

        match workspace.Host with
        | Some host -> do! step (hosting.AddHost host) (fun () -> hosting.RemoveHost host)
        | None -> ()

        for mail in workspace.Members do
            let! _ = step (hosting.Invite mail) hosting.Revoke
            ()

        return id
    }
    |> Saga.run
