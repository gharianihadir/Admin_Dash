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

        // ── ÉTAPE 2 POST → Redirige vers Dashboard ──────────────
        [HttpPost]
        [ActionName("SelectDatabase")]
        public IActionResult SelectDatabasePost(SelectDatabaseViewModel input)
        {
            var server = HttpContext.Session.GetString("Server") ?? "";
            var connStr = $"Server={server};" +
                          $"Database={input.SelectedDatabase};" +
                          "Integrated Security=True;" +
                          "TrustServerCertificate=True;";

            HttpContext.Session.SetString("ConnectionString", connStr);
            HttpContext.Session.SetString("Database", input.SelectedDatabase ?? "");

            _store.ConnectionString = connStr;
            _store.FactTable = "";
            _store.Dimensions = new List<string>();
            _store.SelectedTables = new List<string>();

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