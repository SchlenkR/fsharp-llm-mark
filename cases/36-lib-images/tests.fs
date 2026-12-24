open Given

let words (line: string) = line.Split(' ', StringSplitOptions.RemoveEmptyEntries)

equal (Ok (ResizeImages (800, ["cat.png"; "dog.png"]))) Contract.sample
equal (Ok (ResizeImages (64, ["b.png"]))) (parse (words "resize b.png --width 64"))
equal (Ok (CleanUp Delete)) (parse (words "clean"))
equal (Ok (CleanUp Simulate)) (parse (words "clean --dry-run"))

// The LLM does not see the checks from here on.

let rejected = [
    "resize cat.png", "--width"
    "resize --width 800", "resize"
    "resize --width wide cat.png", "wide"
    "clean --force", "--force"
    "crop cat.png", "crop"
    "", "resize"
    "--help", "resize"
]

for line, part in rejected do
    match parse (words line) with
    | Error text when text.Contains(part, StringComparison.OrdinalIgnoreCase) -> ()
    | other -> failwithf "Expected an error naming %s for \"%s\", got %A" part line other
