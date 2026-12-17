# XferSuite ![build](https://github.com/bradmartin333/XferSuite/actions/workflows/dotnet.yml/badge.svg) [![CodeFactor](https://www.codefactor.io/repository/github/bradmartin333/xfersuite/badge/master)](https://www.codefactor.io/repository/github/bradmartin333/xfersuite/overview/master)
# **[Download Here](https://bradmartin333.github.io/utility/XferSuite)** ![GitHub release (latest by date)](https://img.shields.io/github/v/release/bradmartin333/xfersuite)
# **[Read The Wiki](https://github.com/bradmartin333/XferSuite/wiki)**

## Command line

`xfersuite` analyzes Inlinepositions files without the app and writes Inline Positions' numbers as JSON, with the files' SHA-256 hashes, the parameters and any warnings. On Windows, choose *Install the xfersuite command line tool* in the installer. Each release also has it for Windows, Linux and macOS as a single file that needs nothing installed.

```
xfersuite inline analyze Inlinepositions.txt --threshold-x-um 10 --filter "SR<=20" --out result.json
xfersuite inline validate Inlinepositions.txt
xfersuite inline verify result.json
xfersuite schema inline-result
xfersuite --help
```

Save Summary and Save Plot in Inline Positions write the same JSON beside the image, and `xfersuite inline verify` checks either against its files. On macOS, allow the downloaded file to run with `xattr -d com.apple.quarantine xfersuite`.
