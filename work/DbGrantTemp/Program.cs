using Npgsql;

static void ExecuteCommands(string connectionString, params string[] commands)
{
    using var connection = new NpgsqlConnection(connectionString);
    connection.Open();
    foreach (var sql in commands)
    {
        using var cmd = new NpgsqlCommand(sql, connection);
        cmd.ExecuteNonQuery();
    }
}

var adminConnection = "Host=localhost;Port=5432;Database=postgres;Username=postgres;Password=walid123;Include Error Detail=true;";
var dbConnection = "Host=localhost;Port=5432;Database=dzcrm;Username=postgres;Password=walid123;Include Error Detail=true;";

ExecuteCommands(
    adminConnection,
    "ALTER DATABASE dzcrm OWNER TO walid;",
    "GRANT ALL PRIVILEGES ON DATABASE dzcrm TO walid;"
);

ExecuteCommands(
    dbConnection,
    "GRANT ALL PRIVILEGES ON ALL TABLES IN SCHEMA public TO walid;",
    "GRANT ALL PRIVILEGES ON ALL SEQUENCES IN SCHEMA public TO walid;",
    "GRANT ALL PRIVILEGES ON ALL FUNCTIONS IN SCHEMA public TO walid;"
);

Console.WriteLine("Grants applied.");
