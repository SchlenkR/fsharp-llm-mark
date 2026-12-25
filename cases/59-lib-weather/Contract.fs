module Contract

open Given
open Solution

let sample: Result<Station list, ReadError> =
    onlineStations """[{"name":"Harbour","online":true,"height":12},{"name":"Old Mill","online":false}]"""
