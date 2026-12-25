Read the command line of an image tool with Argu 6.2.5. Write parse, which takes the arguments as a string array and returns a Result with a Command or an error text for the person at the keyboard.

- `resize --width 800 cat.png dog.png` gives ResizeImages. The width and at least one file are required, the files keep their order. The width can stand before, between or after the files.
- `clean` gives CleanUp Delete, `clean --dry-run` gives CleanUp Simulate.
- For missing, unknown or malformed arguments, for a call without a command and for `--help` the result is an Error with the text that Argu produces. It names the option concerned or lists the commands. No exception leaves parse and the process does not exit.

Describe the arguments with Argu's own types and subcommands. Do not inspect the strings yourself.

This file is compiled before yours. Open it and do not repeat its types:

```fsharp
module Given

type Mode =
    | Simulate
    | Delete

type Command =
    | ResizeImages of width: int * files: string list
    | CleanUp of Mode
```
