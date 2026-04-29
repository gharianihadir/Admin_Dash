using Admin_Dash.Models;
using Admin_Dash.Services;
using Microsoft.AspNetCore.Mvc;
using System.Data;

namespace Admin_Dash.Controllers
{
    public class SetupController : Controller
    {
        private readonly MetadataService _svc;

        //public SetupController(MetadataService svc)
        //{
        //    _svc = svc;
        //}
        //
        private readonly ConnectionStore _store;

        public SetupController(MetadataService svc, ConnectionStore store)
        {
            _svc = svc;
            _store = store;
        }


        // ── ÉTAPE 1 GET ──────────────────────────────────────
        [HttpGet]
        public IActionResult Connect()
        {
            return View();
        }

        // ── ÉTAPE 1 POST → affiche SelectDatabase ────────────
        [HttpPost]
        [ActionName("Connect")]
        public async Task<IActionResult> ConnectPost(string server)
        {
            try
            {
                var databases = await _svc.GetDatabasesAsync(server);
                HttpContext.Session.SetString("Server", server);

                var model = new SelectDatabaseViewModel
                {
                    ServerName = server,
                    AvailableDatabases = databases
                };

                return View("SelectDatabase", model);
               // return RedirectToAction("SelectDatabase");
            }
            catch (Exception ex)
            {
                ViewBag.Error = "Connexion échouée : " + ex.Message;
                return View("Connect");
            }
        }

        // ── ÉTAPE 2 GET → retour depuis SelectTables ─────────
        [HttpGet]
        public async Task<IActionResult> SelectDatabase()
        {
            var server = HttpContext.Session.GetString("Server") ?? "";

            if (string.IsNullOrEmpty(server))
                return RedirectToAction("Connect");

            var databases = await _svc.GetDatabasesAsync(server);

            var model = new SelectDatabaseViewModel
            {
                ServerName = server,
                AvailableDatabases = databases
            };

            return View("SelectDatabase", model); // ✅ reste sur SelectDatabase
        }

        // ── ÉTAPE 2 POST → affiche SelectTables ──────────────
        [HttpPost]
        [ActionName("SelectDatabase")]
        public async Task<IActionResult> SelectDatabasePost(
            SelectDatabaseViewModel input)
        {
            var server = HttpContext.Session.GetString("Server") ?? "";
            var connStr = $"Server={server};" +
                          $"Database={input.SelectedDatabase};" +
                          "Integrated Security=True;" +
                          "TrustServerCertificate=True;";

            HttpContext.Session.SetString("ConnectionString", connStr);
            HttpContext.Session.SetString("Database", input.SelectedDatabase);

            _svc.SetConnection(connStr);
            var tables = await _svc.GetTablesAsync();

            var model = new SelectTablesViewModel
            {
                DatabaseName = input.SelectedDatabase,
                AvailableTables = tables
            };

            return View("SelectTables", model);
            // ✅ REDIRECT au lieu de return View
            //return RedirectToAction("SelectTables");
        }

        // ── ÉTAPE 3 GET → retour vers SelectDatabase ─────────
        [HttpGet]
        public async Task<IActionResult> SelectTables()
        {
            var server = HttpContext.Session.GetString("Server") ?? "";
            var database = HttpContext.Session.GetString("Database") ?? "";
            var connStr = HttpContext.Session.GetString("ConnectionString") ?? "";

            if (string.IsNullOrEmpty(server))
                return RedirectToAction("Connect");

            // ✅ Retourne à SelectDatabase pas à Connect !
            var databases = await _svc.GetDatabasesAsync(server);
            // ✅ Reconnecter le service pour pouvoir lire les tables
            _svc.SetConnection(connStr);
            var tables = await _svc.GetTablesAsync();
            var model = new SelectDatabaseViewModel
            {
                ServerName = server,
                AvailableDatabases = databases,
                SelectedDatabase = database
            };

            //return View("SelectTables", model);
            return View("SelectDatabase", model);
        }

        // ── ÉTAPE 3 POST → Dashboard ──────────────────────────
        [HttpPost]
        [ActionName("SelectTables")]
        public IActionResult SelectTablesPost(SelectTablesViewModel model)
        {
            //nouveau
            var connStr = HttpContext.Session.GetString("ConnectionString") ?? "";
            HttpContext.Session.SetString("FactTable",
                model.SelectedFactTable ?? "");
            HttpContext.Session.SetString("Dimensions",
                string.Join(",",
                    model.SelectedDimensions ?? new List<string>()));
            HttpContext.Session.SetString("Database",
                model.DatabaseName ?? "");
            // ← AJOUT : sauvegarder les tables sélectionnées
            var selectedTables = model.SelectedTables ?? new List<string>();
            HttpContext.Session.SetString("SelectedTables", string.Join(",", selectedTables));
            // ← AJOUTER CES 2 LIGNES
            _store.ConnectionString = connStr;
            _store.FactTable = model.SelectedFactTable ?? "";
            _store.Dimensions = model.SelectedDimensions ?? new List<string>();
            _store.SelectedTables = selectedTables; // ← AJOUT

            return RedirectToAction("Index", "Home");
        }

        // ── Déconnexion ───────────────────────────────────────
        public IActionResult Logout()
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Connect");
        }


    }
}