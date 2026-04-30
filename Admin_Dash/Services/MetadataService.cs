using Microsoft.Data.SqlClient;
using Admin_Dash.Models;

namespace Admin_Dash.Services
{



    public class MetadataService
    {
        private readonly IConfiguration _config;
        // private string _conn = "";
        private string _conn = string.Empty;

        public MetadataService(IConfiguration config)
        {
            _config = config;
        }

        public void SetConnection(string connStr)
        {
            // _conn = connStr;
            _conn = connStr ?? string.Empty;
        }

        private static SqlCommand BuildCommand(string sql, SqlConnection conn,
            SqlParameter[]? extra = null)
        {
            var cmd = new SqlCommand(sql, conn);
            if (extra != null)
                foreach (var p in extra)
                    cmd.Parameters.Add(new SqlParameter(p.ParameterName, p.Value));
            return cmd;
        }

        // ─────────────────────────────────────────────────────────────────────
        // DASHBOARD COMPLET (sans filtre)
        // ─────────────────────────────────────────────────────────────────────
        public async Task<KpiViewModel> GetDashboardDataAsync()
        {
            var model = new KpiViewModel();

            using var conn = new SqlConnection(_conn);
            await conn.OpenAsync();

            // ── KPI 1 : Total changements ───────────────────────────
            using (var cmd = new SqlCommand("SELECT COUNT(*) FROM MetadataDB.dbo.SchemaChangeDiff", conn))
                model.TotalChangesDetected = Convert.ToInt32(await cmd.ExecuteScalarAsync());

            // ── KPI 2 : Aujourd'hui ─────────────────────────────────
            using (var cmd = new SqlCommand(
                $@"SELECT COUNT(*) FROM MetadataDB.dbo.SchemaChangeLog
                   WHERE CAST(EventDate AS DATE) = CAST(GETDATE() AS DATE)", conn))
                model.TodayChanges = Convert.ToInt32(await cmd.ExecuteScalarAsync());

            // ── KPI 3 : Packages ETL ────────────────────────────────
            using (var cmd = new SqlCommand("SELECT COUNT(*) FROM MetadataDB.dbo.ETLPackageMetadata", conn))
                model.PackagesGenerated = Convert.ToInt32(await cmd.ExecuteScalarAsync());

            // ── Histogramme : ChangeType ────────────────────────────
            using (var cmd = new SqlCommand(
                $@"SELECT ChangeType, COUNT(*) Total
                   FROM MetadataDB.dbo.SchemaChangeDiff
                   GROUP BY ChangeType", conn))
            using (var r = await cmd.ExecuteReaderAsync())
                while (await r.ReadAsync())
                    model.ChangesByType[r["ChangeType"]?.ToString() ?? ""] =
                        Convert.ToInt32(r["Total"]);

            // ── Histogramme : RiskLevel ─────────────────────────────
            using (var cmd = new SqlCommand(
                $@"SELECT RiskLevel, COUNT(*) Total
                   FROM MetadataDB.dbo.SchemaChangeDiff
                   GROUP BY RiskLevel", conn))
            using (var r = await cmd.ExecuteReaderAsync())
                while (await r.ReadAsync())
                    model.ChangesByRisk[r["RiskLevel"]?.ToString() ?? ""] =
                        Convert.ToInt32(r["Total"]);

            // ── Trend par jour ───────────────────────────────────────
            using (var cmd = new SqlCommand(
                $@"SELECT CAST(ChangeDate AS DATE) Day, COUNT(*) Total
                   FROM MetadataDB.dbo.SchemaChangeDiff
                   GROUP BY CAST(ChangeDate AS DATE)
                   ORDER BY Day", conn))
            using (var r = await cmd.ExecuteReaderAsync())
                while (await r.ReadAsync())
                    model.ChangesByDay[
                        Convert.ToDateTime(r["Day"]).ToString("yyyy-MM-dd")
                    ] = Convert.ToInt32(r["Total"]);

            // ── 10 derniers changements ─────────────────────────────
            using (var cmd = new SqlCommand(
                $@"SELECT TOP 10 TableName, ChangeType, RiskLevel, ChangeDate
                   FROM MetadataDB.dbo.SchemaChangeDiff
                   ORDER BY ChangeDate DESC", conn))
            using (var r = await cmd.ExecuteReaderAsync())
                while (await r.ReadAsync())
                    model.RecentChanges.Add(new SchemaChangeItem
                    {
                        TableName = r["TableName"]?.ToString() ?? "",
                        ChangeType = r["ChangeType"]?.ToString() ?? "",
                        RiskLevel = r["RiskLevel"]?.ToString() ?? "",
                        Status = "",
                        DetectedAt = Convert.ToDateTime(r["ChangeDate"])
                    });

            // ── Versions des packages ────────────────────────────────
            using (var cmd = new SqlCommand(
                "SELECT PackageName, PackageVersion FROM MetadataDB.dbo.ETLPackageMetadata WHERE IsActive = 1", conn))
            using (var r = await cmd.ExecuteReaderAsync())
                while (await r.ReadAsync())
                    AddPackageVersion(model, r);

            // ── Impacts par table ────────────────────────────────────
            using (var cmd = new SqlCommand(
                $@"SELECT TargetTable,
                       SUM(CASE WHEN ChangeType = 'NewColumn'  THEN 1 ELSE 0 END) AS NewColumns,
                       SUM(CASE WHEN ChangeType = 'NewTable'   THEN 1 ELSE 0 END) AS NewTables,
                       SUM(CASE WHEN ChangeType = 'TypeChange' THEN 1 ELSE 0 END) AS TypeChanges
                   FROM MetadataDB.dbo.SchemaChangeDiff
                   GROUP BY TargetTable", conn))
            using (var r = await cmd.ExecuteReaderAsync())
                while (await r.ReadAsync())
                {
                    model.TableImpacts.TableNames.Add(
                        r["TargetTable"]?.ToString() ?? "Table Inconnue");
                    model.TableImpacts.NewColumns.Add(
                        r["NewColumns"] == DBNull.Value ? 0 : Convert.ToInt32(r["NewColumns"]));
                    model.TableImpacts.NewTables.Add(
                        r["NewTables"] == DBNull.Value ? 0 : Convert.ToInt32(r["NewTables"]));
                    model.TableImpacts.TypeChanges.Add(
                        r["TypeChanges"] == DBNull.Value ? 0 : Convert.ToInt32(r["TypeChanges"]));
                }

            return model;
        }

        // ─────────────────────────────────────────────────────────────────────
        private static void AddPackageVersion(KpiViewModel model, SqlDataReader r)
        {
            var name = r["PackageName"]?.ToString();
            var versionStr = r["PackageVersion"]?.ToString() ?? "v1";
            if (string.IsNullOrEmpty(name)) return;
            int.TryParse(versionStr.Replace("v", ""), out int versionNum);
            model.PackageVersions[name] = versionNum == 0 ? 1 : versionNum;
        }

        // ─────────────────────────────────────────────────────────────────────
        // AUTRES MÉTHODES (inchangées)
        // ─────────────────────────────────────────────────────────────────────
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

        public async Task<List<string>> GetTablesAsync()
        {
            var list = new List<string>();
            using var c = new SqlConnection(_conn);
            await c.OpenAsync();
            using var cmd = new SqlCommand(
                @"SELECT TABLE_NAME FROM INFORMATION_SCHEMA.TABLES
                  WHERE TABLE_TYPE = 'BASE TABLE' ORDER BY TABLE_NAME", c);
            using var r = await cmd.ExecuteReaderAsync();
            while (await r.ReadAsync())
                list.Add(r[0]?.ToString() ?? "");
            return list;
        }

        public async Task<List<string>> GetFilteredTablesAsync(List<string> selectedTables)
        {
            var list = new List<string>();
            if (selectedTables == null || !selectedTables.Any()) return list;

            using var c = new SqlConnection(_conn);
            await c.OpenAsync();
            var parameters = selectedTables.Select((_, i) => $"@p{i}").ToList();
            var query = $@"SELECT TABLE_NAME FROM INFORMATION_SCHEMA.TABLES
                           WHERE TABLE_TYPE = 'BASE TABLE'
                           AND TABLE_NAME IN ({string.Join(",", parameters)})";
            using var cmd = new SqlCommand(query, c);
            for (int i = 0; i < selectedTables.Count; i++)
                cmd.Parameters.AddWithValue(parameters[i], selectedTables[i]);
            using var r = await cmd.ExecuteReaderAsync();
            while (await r.ReadAsync())
                list.Add(r[0]?.ToString() ?? "");
            return list;
        }

        public async Task<GenericTableViewModel> GetTableDataAsync(string tableName, int page, int pageSize = 10)
        {
            var model = new GenericTableViewModel
            {
                TableName = tableName,
                CurrentPage = page < 1 ? 1 : page,
                PageSize = pageSize
            };

            var validTables = new List<string> { "SchemaChangeLog", "ColumnMappings", "ETLPackageMetadata", "SchemaChangeDiff", "SchemaSnapshot" };
            if (!validTables.Contains(tableName)) return model;

            using var conn = new SqlConnection(_conn);
            await conn.OpenAsync();

            // Total count
            var countCmd = new SqlCommand($"SELECT COUNT(*) FROM MetadataDB.dbo.[{tableName}]", conn);
            model.TotalRecords = Convert.ToInt32(await countCmd.ExecuteScalarAsync());
            model.TotalPages = (int)Math.Ceiling((double)model.TotalRecords / pageSize);

            // Fetch columns and data
            int offset = (model.CurrentPage - 1) * pageSize;
            
            // Assuming each table has a primary key or unique column to order by, but since we don't know it upfront,
            // we will order by the first column dynamically.
            var colQuery = $"SELECT TOP 1 COLUMN_NAME FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = '{tableName}' ORDER BY ORDINAL_POSITION";
            var colCmd = new SqlCommand(colQuery, conn);
            var firstCol = (await colCmd.ExecuteScalarAsync())?.ToString() ?? "1";

            var dataQuery = $@"
                SELECT * FROM MetadataDB.dbo.[{tableName}]
                ORDER BY [{firstCol}]
                OFFSET {offset} ROWS FETCH NEXT {pageSize} ROWS ONLY";

            var cmd = new SqlCommand(dataQuery, conn);
            using var reader = await cmd.ExecuteReaderAsync();

            // Get columns
            for (int i = 0; i < reader.FieldCount; i++)
            {
                model.Columns.Add(reader.GetName(i));
            }

            // Get rows
            while (await reader.ReadAsync())
            {
                var row = new Dictionary<string, object?>();
                for (int i = 0; i < reader.FieldCount; i++)
                {
                    row[model.Columns[i]] = reader.IsDBNull(i) ? null : reader.GetValue(i);
                }
                model.Rows.Add(row);
            }

            return model;
        }
    }
}