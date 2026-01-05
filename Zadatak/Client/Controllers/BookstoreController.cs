using Client.Models;
using Common.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.ServiceFabric.Services.Client;
using Microsoft.ServiceFabric.Services.Remoting.Client;

namespace Client.Controllers
{
    public class BookstoreController : Controller
    {
        private readonly IBookValidatorService _validator;
        private readonly ITransactionCoordinator _transactionCoordinator;

        public BookstoreController()
        {
            // Client -> Validation
            _validator = ServiceProxy.Create<IBookValidatorService>(
                new Uri("fabric:/Zadatak/Validator"));

            // Client -> TransactionCoordinator
            _transactionCoordinator = ServiceProxy.Create<ITransactionCoordinator>(
                new Uri("fabric:/Zadatak/TransactionCoordinator"),
                new ServicePartitionKey(0));
        }

        // GET: Buy
        public async Task<ActionResult> Buy()
        {
            var books = await _transactionCoordinator.ReturnAllBooks();
            var clients =await _transactionCoordinator.ReturnAllClients();
            // Može i iz TC ako su tamo proksirane, ali direktno je brže

            ViewBag.AllBooks = books;      // Dictionary<string, int>
            ViewBag.AllClients = clients;
            return View();
        }

        // POST: Buy
        [HttpPost]
        public async Task<ActionResult> Buy(BookPurchase purchase)
        {
            // 1) Client -> Validation
            var result = await _validator.ValidateBookPurchaseAsync(purchase);

            if (!result.IsValid)
            {
                foreach (var error in result.Errors)
                    ModelState.AddModelError("", error);

                ViewBag.AllBooks = await _transactionCoordinator.ReturnAllBooks();
                ViewBag.AllClients = await _transactionCoordinator.ReturnAllClients();

                return View(purchase);
            }

            var message = await _transactionCoordinator.StartPurchase(purchase);

            // poruku iz TC prikaži u view‑u
            ViewBag.Message = message;

            // Ako transakcija nije commitovana, vrati formu sa greškom
            if (!message.StartsWith("Transaction committed"))
            {
                ViewBag.AllBooks = await _transactionCoordinator.ReturnAllBooks();
                ViewBag.AllClients = await _transactionCoordinator.ReturnAllClients();
                ModelState.AddModelError("", message);
                return View(purchase);
            }

            ViewBag.AllBooks = await _transactionCoordinator.ReturnAllBooks();
            ViewBag.AllClients = await _transactionCoordinator.ReturnAllClients();

            // Ako je sve ok – Success view
            return View("Success");
        }

        public async Task<ActionResult> AllBooks()
        {
            var books = await _transactionCoordinator.ReturnAllBooks();
            // books je Dictionary<string, int>: Naziv knjige -> Broj komada
            return View(books);
        }
    }
}
