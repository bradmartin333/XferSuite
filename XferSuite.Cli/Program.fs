module XferSuite.Cli.Program

open System

[<EntryPoint>]
let main argv =
    // File names and messages aren't all ASCII. Fails harmlessly without a console.
    try
        Console.OutputEncoding <- Text.UTF8Encoding(false)
    with
    | _ -> ()

    Cli.run argv Console.Out Console.Error DateTimeOffset.UtcNow
