namespace Admin_Dash.Services
{
    public class ConnectionStore
    {
        public string ConnectionString { get; set; } = "";
        public string FactTable { get; set; } = "";
        public List<string> Dimensions { get; set; } = new();
        public List<string> SelectedTables { get; set; } = new(); // ← AJOUT
    }
}
