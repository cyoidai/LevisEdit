# LevisEdit
A cross-platform structured text editor.

## Requirements

- [.NET SDK 10.0](https://dotnet.microsoft.com/download/dotnet) or newer.
- Git (if cloning the repository).

The project targets both .NET 10 and .NET 11.

## Building

From the repository root, restore NuGet dependencies:

```bash
dotnet restore LevisEdit.slnx
```

Build all projects:

```bash
dotnet build LevisEdit.slnx -c Release
```

Alternatively, build individual projects:

```bash
dotnet build src/LevisEdit.Document/LevisEdit.Document.csproj
dotnet build src/LevisEdit.UI/LevisEdit.UI.csproj
dotnet build src/LevisEdit.Shell/LevisEdit.Shell.csproj
```

## Running

LevisEdit can be launched using the Shell project:

```bash
dotnet run --project src/LevisEdit.Shell/LevisEdit.Shell.csproj --framework net10.0
```

To run a Release build:

```bash
dotnet run -c Release --project src/LevisEdit.Shell/LevisEdit.Shell.csproj --framework net10.0
```

## Project Structure

- **LevisEdit.Document** – Document model, word management, styles, and serialization.
- **LevisEdit.UI** – Reusable UI controls and document editing components.
- **LevisEdit.Shell** – Application entry point and main application window.

## Testing

Run the document unit tests:

```bash
dotnet test test/LevisEdit.Document.Tests/LevisEdit.Document.Tests.csproj
```

## Dependencies

Main dependencies are managed through NuGet:

- Avalonia UI
- CommunityToolkit.Mvvm
- DynamicData
- MessagePack

