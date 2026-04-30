using Admin_Dash.Services;
using Microsoft.AspNetCore.Mvc;

namespace Admin_Dash.Controllers
{
    public class HomeController : Controller
    {
        private readonly MetadataService _svc;

        public HomeController(MetadataService svc) { _svc = svc; }

        // ── Charge la page initiale (sans filtre = toutes les tables) ────────
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public async Task<IActionResult> Index()
        {
            var connStr = HttpContext.Session.GetString("ConnectionString");
            if (string.IsNullOrEmpty(connStr))
                return RedirectToAction("Connect", "Setup");

            var server = HttpContext.Session.GetString("Server");

            Response.Headers["Cache-Control"] = "no-cache, no-store, must-revalidate";
            Response.Headers["Pragma"] = "no-cache";
            Response.Headers["Expires"] = "0";

            var metaConnStr = $"Server={server};Database=MetadataDB;" +
                              "Integrated Security=True;TrustServerCertificate=True;";

            var store = HttpContext.RequestServices.GetRequiredService<ConnectionStore>();
            store.ConnectionString = metaConnStr;
            store.FactTable = "";
            store.Dimensions = new List<string>();
            store.SelectedTables = new List<string>();

            _svc.SetConnection(metaConnStr);

            try
            {
                // Chargement complet du Dashboard sans aucun filtre de table
                var model = await _svc.GetDashboardDataAsync();
                model.AllTables = new List<string>();
                model.FactTable = "";
                return View(model);
            }
            catch (Exception ex)
            {
                ViewBag.Error = "Erreur de chargement : " + ex.Message;
                return View("Error");
            }
        }

        public IActionResult Privacy() => View();

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error() =>
            View(new Admin_Dash.Models.ErrorViewModel
            {
                RequestId = System.Diagnostics.Activity.Current?.Id
                            ?? HttpContext.TraceIdentifier
            });
    }
}