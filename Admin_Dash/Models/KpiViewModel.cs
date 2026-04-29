namespace Admin_Dash.Models
{
    public class KpiViewModel
    {
        public int TotalChangesDetected { get; set; }
        public int TodayChanges { get; set; }
        public int PackagesGenerated { get; set; }
        public int ManualReviewPending { get; set; }
        // Ajoutez cette ligne :
        public List<string> AllTables { get; set; } = new List<string>();

        public Dictionary<string, int> ChangesByType { get; set; } = new();
        public Dictionary<string, int> ChangesByRisk { get; set; } = new();
        public Dictionary<string, int> ChangesByDay { get; set; } = new();

        public List<SchemaChangeItem> RecentChanges { get; set; } = new();

        public string FactTable { get; set; } = "";
        public List<string> Dimensions { get; set; } = new();
        public Dictionary<string, int> PackageVersions { get; set; } = new Dictionary<string, int>();
        public TableImpactData TableImpacts { get; set; } = new TableImpactData();
    }

    public class SchemaChangeItem
    {
        public string TableName { get; set; } = "";
        public string ChangeType { get; set; } = "";
        public string RiskLevel { get; set; } = "";
        public string Status { get; set; } = "";
        public DateTime DetectedAt { get; set; }
    }
    // Exemple de structure à envoyer à la vue
    public class TableImpactData
    {
        public List<string> TableNames { get; set; } = new List<string>();
        public List<int> NewColumns { get; set; } = new List<int>();
        public List<int> NewTables { get; set; } = new List<int>();
        public List<int> TypeChanges { get; set; } = new List<int>();
    }
}