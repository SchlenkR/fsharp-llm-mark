Write a loader that keeps what it has loaded and never loads the same key twice at the same time: a type Loader and a module Loader with two functions.

- Loader.create takes a function load of type 'key -> Async<'value> and returns a Loader<'key, 'value>. Keys support equality. Values can have any type, null included.
- Loader.get takes a key and a loader as curried arguments and returns an Async<'value>.

The rules:

- The first get for a key starts load. All further calls for this key, whether load is still running or has finished, get the same value without another load.
- Loads for different keys run at the same time and do not wait for each other.
- If a load throws, every call waiting for it gets the exception that was thrown, with its own type. The failure is not kept: the next get starts load again.
- If a waiting call is cancelled, it ends at once, even though load is still running. The load itself goes on, and the other calls and later ones get its value.
- Nothing is loaded before the Async from get is started. Starting it again asks the loader again.
- All of this also holds for calls from many threads. No thread is blocked: no Async.RunSynchronously, Wait or Result on a running task.
