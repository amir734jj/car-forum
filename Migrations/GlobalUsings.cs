global using Data.Interfaces;
global using Data.Entities;
global using Data.Projections;
global using Migrations.Interfaces;
global using Dapper;

[assembly: DapperAot]
[module: CommandFactory<Data.BuiltQueryCommandFactory<object>>]
