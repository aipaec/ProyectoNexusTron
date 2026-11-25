using System.Data;
using Microsoft.Data.SqlClient;

namespace NexusGUI.Database;

internal sealed record SavedGameRecord(int Id, string Nombre, string Mapa, int Integridad,
    float? PosicionX, float? PosicionY, DateTime FechaGuardado)
{
    public bool Cargable => PosicionX.HasValue && PosicionY.HasValue;
}

internal sealed class SaveRecordsRepository
{
    private static readonly string connectionString = new SqlConnectionStringBuilder
    {
        DataSource = Environment.GetEnvironmentVariable("NOCTRYX_LOCALDB_SERVER")
            ?? @"(localdb)\MSSQLLocalDB",
        InitialCatalog = "NOCTRYX_H4",
        IntegratedSecurity = true,
        Encrypt = true,
        TrustServerCertificate = true,
        ConnectTimeout = 4
    }.ConnectionString;

    public IReadOnlyList<SavedGameRecord> GetAll()
    {
        using var connection = new SqlConnection(connectionString);
        using var adapter = new SqlDataAdapter(
            "SELECT RegistroId, Nombre, Mapa, Integridad, PosicionX, PosicionY, FechaGuardado FROM dbo.RegistrosPartida ORDER BY FechaGuardado DESC;",
            connection);
        var datos = new DataTable();
        adapter.Fill(datos);

        var partidas = new List<SavedGameRecord>(datos.Rows.Count);
        foreach (DataRow fila in datos.Rows)
        {
            partidas.Add(new SavedGameRecord(
                Convert.ToInt32(fila["RegistroId"]),
                Convert.ToString(fila["Nombre"]) ?? "PARTIDA SIN NOMBRE",
                Convert.ToString(fila["Mapa"]) ?? "",
                Convert.ToInt32(fila["Integridad"]),
                fila["PosicionX"] == DBNull.Value ? null : Convert.ToSingle(fila["PosicionX"]),
                fila["PosicionY"] == DBNull.Value ? null : Convert.ToSingle(fila["PosicionY"]),
                Convert.ToDateTime(fila["FechaGuardado"])));
        }

        return partidas;
    }

    public int? Save(string nombre, GameProgressSnapshot snapshot, int? selectedId)
    {
        using var connection = new SqlConnection(connectionString);
        connection.Open();
        using SqlTransaction transaction = connection.BeginTransaction();
        try
        {
            using var command = connection.CreateCommand();
            command.Transaction = transaction;
            if (selectedId.HasValue)
            {
                command.CommandText = "UPDATE dbo.RegistrosPartida SET Nombre=@nombre, Mapa=@mapa, Integridad=@integridad, PosicionX=@x, PosicionY=@y, FechaGuardado=SYSUTCDATETIME() WHERE RegistroId=@id;";
                command.Parameters.Add("@id", SqlDbType.Int).Value = selectedId.Value;
            }
            else
            {
                command.CommandText = "INSERT INTO dbo.RegistrosPartida (Nombre, Mapa, Integridad, PosicionX, PosicionY) VALUES (@nombre, @mapa, @integridad, @x, @y); SELECT CONVERT(int, SCOPE_IDENTITY());";
            }
            command.Parameters.Add("@nombre", SqlDbType.NVarChar, 60).Value = nombre;
            command.Parameters.Add("@mapa", SqlDbType.NVarChar, 30).Value = snapshot.Map;
            command.Parameters.Add("@integridad", SqlDbType.Int).Value = snapshot.Integrity;
            command.Parameters.Add("@x", SqlDbType.Real).Value = snapshot.PositionX;
            command.Parameters.Add("@y", SqlDbType.Real).Value = snapshot.PositionY;
            object? result = command.ExecuteScalar();
            int? idGuardado = selectedId;
            if (!selectedId.HasValue && result is not null && result != DBNull.Value)
                idGuardado = Convert.ToInt32(result);
            transaction.Commit();
            return idGuardado;
        }
        catch
        {
            try { transaction.Rollback(); } catch (SqlException) { }
            throw;
        }
    }

    public void Delete(int id)
    {
        using var connection = new SqlConnection(connectionString);
        connection.Open();
        using SqlTransaction transaction = connection.BeginTransaction();
        try
        {
            using var command = new SqlCommand(
                "DELETE FROM dbo.RegistrosPartida WHERE RegistroId=@id;", connection, transaction);
            command.Parameters.Add("@id", SqlDbType.Int).Value = id;
            command.ExecuteNonQuery();
            transaction.Commit();
        }
        catch
        {
            try { transaction.Rollback(); } catch (SqlException) { }
            throw;
        }
    }
}
