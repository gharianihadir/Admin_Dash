using System.Collections.Generic;

namespace Admin_Dash.Models
{
    public class GenericTableViewModel
    {
        public string TableName { get; set; } = "";
        public List<string> Columns { get; set; } = new List<string>();
        public List<Dictionary<string, object?>> Rows { get; set; } = new List<Dictionary<string, object?>>();
        public int CurrentPage { get; set; } = 1;
        public int TotalPages { get; set; } = 1;
        public int TotalRecords { get; set; } = 0;
        public int PageSize { get; set; } = 10;
    }
}
