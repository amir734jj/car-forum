global using Dapper;
global using Data.Entities;

[assembly: DapperAot]
[module: CommandFactory<Data.BuiltQueryCommandFactory<object>>]
