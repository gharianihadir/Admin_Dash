namespace Admin_Dash.Models
{

    public class SelectTablesViewModel
    {
        public string DatabaseName { get; set; } = "";
        public List<string> AvailableTables { get; set; } = new();
        public string SelectedFactTable { get; set; } = "";
        public List<string> SelectedDimensions { get; set; } = new();
        public List<string> SelectedTables { get; set; } = new();
    }

    public class SelectDatabaseViewModel
    {
        public string ServerName { get; set; } = "";
        public List<string> AvailableDatabases { get; set; } = new();
        public string SelectedDatabase { get; set; } = "";
    }
}