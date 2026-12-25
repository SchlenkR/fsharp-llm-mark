module Contract

open System.Net.Http
open FsHttp
open Given
open Solution

let message (server: string) (token: string) (receipt: Receipt) : HttpRequestMessage =
    uploadRequest server token receipt |> Request.toHttpRequestMessage
