using Microsoft.Data.SqlClient;
using Admin_Dash.Models;

namespace Admin_Dash.Services
{
    public class MetadataService
    {
        private readonly IConfiguration _config;
        private string _conn = "";



        public MetadataService(IConfiguration config)
        {
            _config = config;
        }

       

    
    // Connexion dynamique depuis la session
    public void SetConnection(string connStr)
        {
            _conn = connStr;
        }
            public async Task<KpiViewModel> GetDashboardDataAsync(
                string factTable, List<string> dimensions)
            {
                var model = new KpiViewModel
                {
                    FactTable = factTable,
                    Dimensions = dimensions
                };

                using var conn = new SqlConnection(_conn);
                await conn.OpenAsync();

                // ───────── KPI 1 : Total changements ─────────
                using (var cmd = new SqlCommand(
                    "SELECT COUNT(*) FROM MetadataDB.dbo.SchemaChangeDiff", conn))
                    model.TotalChangesDetected =
                        Convert.ToInt32(await cmd.ExecuteScalarAsync());

                // ───────── KPI 2 : Aujourd’hui ─────────
                using (var cmd = new SqlCommand(
                    @"SELECT COUNT(*) FROM MetadataDB.dbo.SchemaChangeLog
                  WHERE CAST(EventDate AS DATE) = CAST(GETDATE() AS DATE)", conn))
                    model.TodayChanges =
                        Convert.ToInt32(await cmd.ExecuteScalarAsync());

                // ───────── KPI 3 : Packages ─────────
                using (var cmd = new SqlCommand(
                    "SELECT COUNT(*) FROM MetadataDB.dbo.ETLPackageMetadata", conn))
                    model.PackagesGenerated =
                        Convert.ToInt32(await cmd.ExecuteScalarAsync());



                // ───────── HISTOGRAMME : ChangeType ─────────
                using (var cmd = new SqlCommand(
                    @"SELECT ChangeType, COUNT(*) Total
                  FROM MetadataDB.dbo.SchemaChangeDiff
                  GROUP BY ChangeType", conn))
                using (var r = await cmd.ExecuteReaderAsync())
                {
                    while (await r.ReadAsync())
                        model.ChangesByType[r["ChangeType"]?.ToString() ?? ""] =
                            Convert.ToInt32(r["Total"]);
                }

                // ───────── HISTOGRAMME : RiskLevel ─────────
                using (var cmd = new SqlCommand(
                    @"SELECT RiskLevel, COUNT(*) Total
                  FROM MetadataDB.dbo.SchemaChangeDiff
                  GROUP BY RiskLevel", conn))
                using (var r = await cmd.ExecuteReaderAsync())
                {
                    while (await r.ReadAsync())
                        model.ChangesByRisk[r["RiskLevel"]?.ToString() ?? ""] =
                            Convert.ToInt32(r["Total"]);
                }

                // ───────── TREND : changements par jour ─────────
                using (var cmd = new SqlCommand(
                    @"SELECT CAST(ChangeDate AS DATE) Day, COUNT(*) Total
                  FROM MetadataDB.dbo.SchemaChangeDiff
                  GROUP BY CAST(ChangeDate AS DATE)
                  ORDER BY Day", conn))
                using (var r = await cmd.ExecuteReaderAsync())
                {
                    while (await r.ReadAsync())
                        model.ChangesByDay[
                            Convert.ToDateTime(r["Day"]).ToString("yyyy-MM-dd")
                        ] = Convert.ToInt32(r["Total"]);
                }

                // ───────── Liste changements récents ─────────
                using (var cmd = new SqlCommand(
                    @"SELECT TOP 10  TableName, ChangeType, RiskLevel,
                         ChangeDate
                  FROM MetadataDB.dbo.SchemaChangeDiff
                  ORDER BY ChangeDate DESC", conn))
                using (var r = await cmd.ExecuteReaderAsync())
                {
                    while (await r.ReadAsync())
                        model.RecentChanges.Add(new SchemaChangeItem
                        {
                            TableName = r["TableName"]?.ToString() ?? "",
                            ChangeType = r["ChangeType"]?.ToString() ?? "",
                            RiskLevel = r["RiskLevel"]?.ToString() ?? "",
                            Status = "",
                            DetectedAt = Convert.ToDateTime(r["ChangeDate"])
                        });
                }
            // Requête pour les versions des packages
            using (var cmd = new SqlCommand(@"
            SELECT PackageName, PackageVersion 
            FROM [MetadataDB].[dbo].[ETLPackageMetadata] 
            WHERE IsActive = 1", conn)) // On ne prend que les packages actifs
            {
                using (var r = await cmd.ExecuteReaderAsync())
                {
                    while (await r.ReadAsync())
                    {
                        var name = r["PackageName"]?.ToString();
                        var versionStr = r["PackageVersion"]?.ToString() ?? "v1";

                        if (!string.IsNullOrEmpty(name))
                        {
                            // Extraction du chiffre après le 'v'
                            int versionNum = 1;
                            int.TryParse(versionStr.Replace("v", ""), out versionNum);

                            model.PackageVersions[name] = versionNum;
                        }
                    }
                }
            }
            // ───────── NOUVEAU : ANALYSE DES IMPACTS (STACKED CHART) ─────────
            // Cette requête compte les types spécifiques par table
            using (var cmd = new SqlCommand(@"
                SELECT TargetTable,
                    SUM(CASE WHEN ChangeType = 'NewColumn' THEN 1 ELSE 0 END) as NewColumns,
                    SUM(CASE WHEN ChangeType = 'NewTable' THEN 1 ELSE 0 END) as NewTables,
                    SUM(CASE WHEN ChangeType = 'TypeChange' THEN 1 ELSE 0 END) as TypeChanges
                FROM MetadataDB.dbo.SchemaChangeDiff
                GROUP BY TargetTable", conn))
            using (var r = await cmd.ExecuteReaderAsync())
            {
                while (await r.ReadAsync())
                {
                    // On récupère la valeur et on utilise "" si c'est NULL dans la base
                    string tableName = r["TargetTable"]?.ToString() ?? "Table Inconnue";

                    model.TableImpacts.TableNames.Add(tableName);

                    // Pour les nombres, on s'assure qu'ils ne sont pas nuls (DBNull)
                    model.TableImpacts.NewColumns.Add(r["NewColumns"] == DBNull.Value ? 0 : Convert.ToInt32(r["NewColumns"]));
                    model.TableImpacts.NewTables.Add(r["NewTables"] == DBNull.Value ? 0 : Convert.ToInt32(r["NewTables"]));
                    model.TableImpacts.TypeChanges.Add(r["TypeChanges"] == DBNull.Value ? 0 : Convert.ToInt32(r["TypeChanges"]));
                }
            }



            return model;
            }

            // ── Lire les bases de données disponibles ──────────────
            public async Task<List<string>> GetDatabasesAsync(string server)
        {
            var list = new List<string>();
            var conn = $"Server={server};Integrated Security=True;TrustServerCertificate=True;";
            using var c = new SqlConnection(conn);
            await c.OpenAsync();
            using var cmd = new SqlCommand(
                "SELECT name FROM sys.databases WHERE name NOT IN ('master','tempdb','model','msdb') ORDER BY name", c);
            using var r = await cmd.ExecuteReaderAsync();
            while (await r.ReadAsync())
                list.Add(r[0]?.ToString() ?? "");
            return list;
        }

        // ── Lire les tables d'une base ─────────────────────────
        public async Task<List<string>> GetTablesAsync()
        {
            var list = new List<string>();
            using var c = new SqlConnection(_conn);
            await c.OpenAsync();
            using var cmd = new SqlCommand(
                @"SELECT TABLE_NAME FROM INFORMATION_SCHEMA.TABLES
                  WHERE TABLE_TYPE = 'BASE TABLE'
                  ORDER BY TABLE_NAME", c);
            using var r = await cmd.ExecuteReaderAsync();
            while (await r.ReadAsync())
                list.Add(r[0]?.ToString() ?? "");
            return list;
        }
        public async Task<List<string>> GetFilteredTablesAsync(List<string> selectedTables)
{
    var list = new List<string>();

    if (selectedTables == null || !selectedTables.Any())
        return list;

    using var c = new SqlConnection(_conn);
    await c.OpenAsync();

    // Construire les paramètres dynamiques
    var parameters = selectedTables
        .Select((t, i) => $"@p{i}")
        .ToList();

    var query = $@"
        SELECT TABLE_NAME
        FROM INFORMATION_SCHEMA.TABLES
        WHERE TABLE_TYPE = 'BASE TABLE'
        AND TABLE_NAME IN ({string.Join(",", parameters)})
    ";

    using var cmd = new SqlCommand(query, c);

    // Ajouter paramètres
    for (int i = 0; i < selectedTables.Count; i++)
    {
        cmd.Parameters.AddWithValue(parameters[i], selectedTables[i]);
    }

    using var r = await cmd.ExecuteReaderAsync();
    while (await r.ReadAsync())
        list.Add(r[0]?.ToString() ?? "");

    return list;
}
    }
}