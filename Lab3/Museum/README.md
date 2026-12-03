# Museum

The C# museum project uses .NET 8. The default demo runs Labs 0–2 before the integrated Lab 3 booking demo.

```sh
dotnet build Museum.csproj
dotnet run --project Museum.csproj
dotnet run --project Museum.csproj -- --interactive
dotnet run --project Tests/Museum.Tests.csproj
```

The last command runs the unit tests and the integration test. The runner prints each result and exits with code 1 if any assertion fails. There are no third-party package dependencies.

To demonstrate Lab 3 interactively, enter these lines in order.

```text
sell Alina
audit off
sell Victor
undo
audit on
sell Maria
quit
```

The gate display updates on each successful action. The sales audit signs off and rejoins while the program runs. Each sale uses the Lab 2 discount decorator and is subject to the daily capacity proxy. Enter four sales without an undo to demonstrate a refusal, then undo to release one place.
