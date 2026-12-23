# XferSuite ![build](https://github.com/bradmartin333/XferSuite/actions/workflows/dotnet.yml/badge.svg) [![CodeFactor](https://www.codefactor.io/repository/github/bradmartin333/xfersuite/badge/master)](https://www.codefactor.io/repository/github/bradmartin333/xfersuite/overview/master)
# **[Download Here](https://bradmartin333.github.io/utility/XferSuite)** ![GitHub release (latest by date)](https://img.shields.io/github/v/release/bradmartin333/xfersuite)
# **[Read The Wiki](https://github.com/bradmartin333/XferSuite/wiki)**

## Command line

`xfersuite` analyzes Inlinepositions files without the app and writes Inline Positions' numbers as JSON, with the files' SHA-256 hashes, the parameters and any warnings. On Windows, choose *Install the xfersuite command line tool* in the installer. Each release also has it for Windows and Linux as a single file that needs nothing installed. You can also build it yourself on [Ubuntu](#building-it-on-ubuntu) or [macOS](#building-it-on-macos); on macOS that is the only way to get it.

```
xfersuite inline analyze Inlinepositions.txt --threshold-x-um 10 --filter "SR<=20" --out result.json
xfersuite inline validate Inlinepositions.txt
xfersuite inline verify result.json
xfersuite schema inline-result
xfersuite --help
```

Save Summary and Save Plot in Inline Positions write the same JSON beside the image, and `xfersuite inline verify` checks either against its files.

### Building it on Ubuntu

1. Install the .NET 10 SDK and git. On Ubuntu 24.04 and later:

   ```
   sudo apt-get update
   sudo apt-get install -y dotnet-sdk-10.0 git
   ```

   Ubuntu 22.04 gets .NET 10 from Ubuntu's .NET backports repository, so add that first and then run the two commands above:

   ```
   sudo apt-get update
   sudo apt-get install -y software-properties-common
   sudo add-apt-repository -y ppa:dotnet/backports
   ```

   `dotnet --version` should print 10.0 or later.

2. Get the source. `master` always holds the latest release.

   ```
   git clone --depth 1 https://github.com/bradmartin333/XferSuite.git
   cd XferSuite
   ```

3. Build `xfersuite` into `~/xfersuite`, as one file that runs without .NET. Use `linux-x64` on an Intel or AMD computer and `linux-arm64` on an ARM one. `uname -m` prints `x86_64` or `aarch64` if you aren't sure.

   ```
   dotnet publish XferSuite.Cli/XferSuite.Cli.fsproj -c Release -f net10.0 -r linux-x64 --self-contained -p:PublishSingleFile=true -o ~/xfersuite
   ```

4. Put it on your PATH and check it runs:

   ```
   echo 'export PATH="$HOME/xfersuite:$PATH"' >> ~/.bashrc
   source ~/.bashrc
   xfersuite version
   ```

To check it computes what the Windows app computes, run the tests from the `XferSuite` folder: `dotnet test XferHelper.Tests/XferHelper.Tests.fsproj -c Release -f net10.0`. To update, run `git pull` in the `XferSuite` folder and repeat step 3.

### Building it on macOS

1. Install [Homebrew](https://brew.sh) if you don't have it, then the .NET SDK and git:

   ```
   brew install --cask dotnet-sdk
   brew install git
   ```

   Open a new terminal afterwards, so `dotnet` is on your PATH. `dotnet --version` should print 10.0 or later.

2. Get the source. `master` always holds the latest release.

   ```
   git clone --depth 1 https://github.com/bradmartin333/XferSuite.git
   cd XferSuite
   ```

3. Build `xfersuite` into `~/xfersuite`, as one file that runs without .NET. Use `osx-arm64` on Apple silicon (M1 and later) and `osx-x64` on an Intel Mac. `uname -m` prints `arm64` or `x86_64` if you aren't sure.

   ```
   dotnet publish XferSuite.Cli/XferSuite.Cli.fsproj -c Release -f net10.0 -r osx-arm64 --self-contained -p:PublishSingleFile=true -o ~/xfersuite
   ```

4. Put it on your PATH and check it runs:

   ```
   echo 'export PATH="$HOME/xfersuite:$PATH"' >> ~/.zshrc
   source ~/.zshrc
   xfersuite version
   ```

To check it computes what the Windows app computes, run the tests from the `XferSuite` folder: `dotnet test XferHelper.Tests/XferHelper.Tests.fsproj -c Release -f net10.0`. If you only have a newer .NET than 10 (for example Homebrew's current one), the tests stop with "You must install or update .NET to run this application". Run them with `DOTNET_ROLL_FORWARD=Major` in front of the command to use the newer runtime. To update, run `git pull` in the `XferSuite` folder and repeat step 3.
