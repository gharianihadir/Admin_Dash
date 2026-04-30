using Admin_Dash.Services;
using Microsoft.AspNetCore.Mvc;

namespace Admin_Dash.Controllers
{
    public class TablesController : Controller
    {
        private readonly MetadataService _svc;

        public TablesController(MetadataService svc)
        {
            _svc = svc;
        }

        [HttpGet]
        public async Task<IActionResult> ViewTable(string tableName, int page = 1)
        {
            var server = HttpContext.Session.GetString("Server");
            var connStr = HttpContext.Session.GetString("ConnectionString");

            if (string.IsNullOrEmpty(server) || string.IsNullOrEmpty(connStr))
                return RedirectToAction("Connect", "Setup");

            // Define allowed tables to prevent SQL injection or viewing sensitive tables
            var validTables = new List<string> { "SchemaChangeLog", "ColumnMappings", "ETLPackageMetadata", "SchemaChangeDiff", "SchemaSnapshot" };

            if (!validTables.Contains(tableName))
            {
                ViewBag.Error = "Table invalide ou non autorisée.";
                return View("Error");
            }

            var metaConnStr = $"Server={server};Database=MetadataDB;Integrated Security=True;TrustServerCertificate=True;";
            _svc.SetConnection(metaConnStr);

            try
            {
                var model = await _svc.GetTableDataAsync(tableName, page, 10);
                return View(model);
            }
            catch (Exception ex)
            {
                ViewBag.Error = "Erreur lors de la récupération des données : " + ex.Message;
                return View("Error");
            }
        }
    }
}
