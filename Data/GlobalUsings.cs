global using Dapper;

[assembly: DapperAot]
[module: CommandFactory<Data.BuiltQueryCommandFactory<object>>]
