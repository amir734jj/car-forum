global using Data.Interfaces;
global using Data.Entities;
global using Data.Projections;
global using Logic.Interfaces;
global using Dapper;

[assembly: DapperAot]
[module: CommandFactory<Data.BuiltQueryCommandFactory<object>>]
[module: TypeHandler(typeof(DateTimeOffset), typeof(Data.DateTimeOffsetHandler))]
