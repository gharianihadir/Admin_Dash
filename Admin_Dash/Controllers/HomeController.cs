using Admin_Dash.Services;
using Microsoft.AspNetCore.Mvc;
using System.Reflection;

namespace Admin_Dash.Controllers
{
    public class HomeController : Controller
    {
        private readonly MetadataService _svc;
        public HomeController(MetadataService svc) { _svc = svc; }

        // CETTE LIGNE EST LA CLÉ : Elle force le rafraîchissement à chaque F5
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public async Task<IActionResult> Index()
        {
           
            var connStr = HttpContext.Session.GetString("ConnectionString");
            if (string.IsNullOrEmpty(connStr))
                return RedirectToAction("Connect", "Setup");

            var server = HttpContext.Session.GetString("Server");

            // ?? 2. Forcer les headers no-cache sur la réponse ??
            //    Empêche F5 de servir une version mise en cache
            Response.Headers["Cache-Control"] = "no-cache, no-store, must-revalidate";
            Response.Headers["Pragma"] = "no-cache";
            Response.Headers["Expires"] = "0";

            // On s'assure que la chaîne pointe toujours vers MetadataDB pour les KPIs
            var metaConnStr = $"Server={server};Database=MetadataDB;Integrated Security=True;TrustServerCertificate=True;";
           
            var factTable = HttpContext.Session.GetString("FactTable") ?? "";
            var dimStr = HttpContext.Session.GetString("Dimensions") ?? "";
            var dimensions = dimStr.Split(',', StringSplitOptions.RemoveEmptyEntries).ToList();
            //
            // --- SYNCHRONISATION AVEC LE STORE (POUR LE BACKGROUND SERVICE) ---
            var store = HttpContext.RequestServices.GetRequiredService<ConnectionStore>();
            store.ConnectionString = metaConnStr;
            store.FactTable = factTable;
            store.Dimensions = dimensions;

          
            // On réinitialise la connexion à chaque appel pour éviter les données fantômes
            _svc.SetConnection(metaConnStr);

            // ... (votre code existant pour récupérer la session et le store) ...

            try
            {
                // Récupération des données du dashboard
                var model = await _svc.GetDashboardDataAsync(factTable, dimensions);

                // --- AJOUT DU FILTRE ---
                // On crée la liste de toutes les tables suivies (Fact + Dimensions)
                var allTrackedTables = new List<string> { factTable };
                allTrackedTables.AddRange(dimensions);

                // On peuple la propriété AllTables pour le Dropdown
                model.AllTables = allTrackedTables.Where(t => !string.IsNullOrEmpty(t)).Distinct().ToList();
                model.FactTable = factTable; // S'assurer que c'est bien transmis

                return View(model);
            }
            catch (Exception ex)
            {
                ViewBag.Error = "Erreur de chargement : " + ex.Message;
                return View("Error");
            }
            //try
            //{
            //    // On demande les données fraîches
            //    var model = await _svc.GetDashboardDataAsync(factTable, dimensions);
            //    // ?? AJOUT IMPORTANT
            //    model.AllTables = store.Dimensions;
            //    return View(model);
            //}
            //catch (Exception ex)
            //{
            //    ViewBag.Error = "Erreur de chargement : " + ex.Message;
            //    return View("Error");
            //}
        }
    }
}