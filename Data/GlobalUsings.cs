global using Dapper;
global using Data.Entities;
global using Data.Projections;

[assembly: DapperAot]
[module: CommandFactory<Data.BuiltQueryCommandFactory<object>>]
