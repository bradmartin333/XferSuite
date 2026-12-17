module XferHelper.Tests.JsonTests

open System
open Xunit
open XferHelper
open XferHelper.Json

[<Fact>]
let ``numbers are rounded to 6 decimals, integers have no decimal point, and NaN is null`` () =
    Assert.Equal("1.5", write (number 1.5))
    Assert.Equal("0.3", write (number (0.1 + 0.2)))
    Assert.Equal("-7.46433", write (number -7.4643298942364309))
    Assert.Equal("98", write (number 98.0))
    Assert.Equal("25600", write (int 25600))
    Assert.Equal("0.7", write (number (float 0.7f)))
    Assert.Equal("null", write (number nan))
    Assert.Equal("null", write (number infinity))
    Assert.Equal("1E-06", write (number 0.0000012))

[<Fact>]
let ``strings are escaped`` () =
    Assert.Equal("\"a\\\"b\\\\c\\n\\u0001µ\"", write (String "a\"b\\c\n\u0001µ"))

[<Fact>]
let ``objects and arrays are indented, and arrays of plain values stay on one line`` () =
    let v =
        Object [ "a", int 1
                 "b", Array [ int 1; int 2 ]
                 "c", Array [ Object [ "d", Bool true ] ]
                 "e", Object []
                 "f", Array [] ]

    let expected =
        String.Join(
            "\n",
            [ "{"
              "  \"a\": 1,"
              "  \"b\": [1, 2],"
              "  \"c\": ["
              "    {"
              "      \"d\": true"
              "    }"
              "  ],"
              "  \"e\": {},"
              "  \"f\": []"
              "}" ]
        )

    Assert.Equal(expected, write v)

[<Fact>]
let ``parse reads what write writes`` () =
    let v =
        Object [ "s", String "x \"y\" é \t"
                 "n", number -1.25
                 "i", int 3
                 "z", Null
                 "b", Bool false
                 "a", Array [ number 1e-6; Array []; Object [ "k", String "" ] ] ]

    Assert.Equal(v, parse (write v))

[<Fact>]
let ``parse reads JSON written by others`` () =
    let v = parse " {\"a\" : [1.5e2, -0, true, null], \"b\":\"\\u0041\\/\"}\r\n"
    Assert.Equal(Object [ "a", Array [ Number 150.0; Number 0.0; Bool true; Null ]; "b", String "A/" ], v)

[<Theory>]
[<InlineData("")>]
[<InlineData("{")>]
[<InlineData("{\"a\" 1}")>]
[<InlineData("[1,]")>]
[<InlineData("tru")>]
[<InlineData("\"abc")>]
[<InlineData("{} x")>]
[<InlineData("NaN")>]
let ``parse rejects text that isn't JSON`` (text: string) =
    Assert.Throws<FormatException>(fun () -> parse text |> ignore) |> ignore

[<Fact>]
let ``field and the typed readers find values in objects`` () =
    let v = parse "{\"a\": {\"b\": [1, 2]}, \"s\": \"x\", \"t\": true, \"n\": 2.5}"
    Assert.Equal(Some(Array [ Number 1.0; Number 2.0 ]), v |> field "a" |> Option.bind (field "b"))
    Assert.Equal(None, field "missing" v)
    Assert.Equal(Some "x", field "s" v |> Option.bind asString)
    Assert.Equal(Some true, field "t" v |> Option.bind asBool)
    Assert.Equal(Some 2.5, field "n" v |> Option.bind asNumber)
    Assert.Equal(None, field "s" v |> Option.bind asNumber)

[<Fact>]
let ``differences lists the paths where two values differ, as written`` () =
    let a = parse "{\"x\": 1, \"y\": [1, 2], \"z\": {\"w\": \"a\"}, \"only\": 1}"
    let b = parse "{\"x\": 1.0, \"y\": [1, 3], \"z\": {\"w\": \"b\"}, \"new\": 2}"

    Assert.Equal<(string * string * string) list>(
        [ "y[1]", "2", "3"
          "z.w", "\"a\"", "\"b\""
          "only", "1", "(none)"
          "new", "(none)", "2" ],
        differences a b
    )

    Assert.Empty(differences a a)

[<Fact>]
let ``compact writes a value on one line`` () =
    let v = parse "{\"a\": [1, {\"b\": \"x y\"}], \"c\": {}, \"d\": null}"
    Assert.Equal("{\"a\":[1,{\"b\":\"x y\"}],\"c\":{},\"d\":null}", compact v)
    Assert.Equal(v, parse (compact v))
