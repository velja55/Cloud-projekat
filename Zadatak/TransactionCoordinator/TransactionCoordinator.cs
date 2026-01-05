using System;
using System.Collections.Generic;
using System.Fabric;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Common.Interfaces.Models;
using Common.Interfaces;
using Microsoft.ServiceFabric.Data.Collections;
using Microsoft.ServiceFabric.Services.Client;
using Microsoft.ServiceFabric.Services.Communication.Runtime;
using Microsoft.ServiceFabric.Services.Remoting.Client;
using Microsoft.ServiceFabric.Services.Runtime;
using Microsoft.ServiceFabric.Services.Remoting.Runtime;

namespace TransactionCoordinator
{
    /// <summary>
    /// An instance of this class is created for each service replica by the Service Fabric runtime.
    /// </summary>
    internal sealed class TransactionCoordinator : StatefulService, ITransactionCoordinator
    {
        private IBookstore _bookstore;
        private IBank _bank;

        public TransactionCoordinator(StatefulServiceContext context)
            : base(context)
        {
        }

        private void EnsureProxies()
        {
            if (_bookstore == null)
            {
                _bookstore = ServiceProxy.Create<IBookstore>(
                    new Uri("fabric:/Zadatak/Bookstore"),
                    new ServicePartitionKey(0));
            }

            if (_bank == null)
            {
                _bank = ServiceProxy.Create<IBank>(
                    new Uri("fabric:/Zadatak/Bank"),
                    new ServicePartitionKey(0));
            }
        }
        public async Task<string> StartPurchase(BookPurchase purchase)
        {
            EnsureProxies();

            try
            {
                // 1. Bookstore – enlist kupovine
                var bookEnlisted = await _bookstore.EnlistPurchase(purchase.BookName, (uint)purchase.Quantity);
                if (!bookEnlisted)
                {
                    return "Book does not exist or not enough quantity.";
                }

                // 2. Cena
                var price = await _bookstore.GetItemPrice(purchase.BookName);
                if (price < 0)
                {
                    await _bookstore.Rollback();
                    return "Book price not found.";
                }

                var total = price * purchase.Quantity;

                // 3. Bank – sada prosleđujemo i karticu i CVV
                var moneyEnlisted = await _bank.EnlistMoneyTransfer(
                    purchase.BuyerName,
                    total,
                    purchase.CardNumber,
                    purchase.Expiration,
                    purchase.CVV);

                if (!moneyEnlisted)
                {
                    // vrati lager knjiga, jer banka nije prihvatila korisnika/karticu
                    await _bookstore.Rollback();
                    return "User/card/CVV invalid or insufficient funds.";
                }

                // 4. PREPARE NE MORA OBA NEGO SAMO BANKU
                var bookOk = await _bookstore.Prepare();
                var bankOk = await _bank.Prepare();

                if (bookOk && bankOk)
                {
                    await _bookstore.Commit();
                    await _bank.Commit();
                    return "Transaction committed successfully.";
                }
                else
                {
                    await _bookstore.Rollback();
                    await _bank.Rollback();
                    return "Transaction rolled back (prepare failed).";
                }
            }
            catch (Exception ex)
            {
                try
                {
                    if (_bookstore != null) await _bookstore.Rollback();
                    if (_bank != null) await _bank.Rollback();
                }
                catch { }

                return "Error during transaction: " + ex.Message;
            }
        }

        // Remoting listener za ovaj stateful servis
        protected override IEnumerable<ServiceReplicaListener> CreateServiceReplicaListeners()
        {
            return this.CreateServiceRemotingReplicaListeners();
        }

        // Za sada ne koristimo sopstvene ReliableDictionary‑e ovde
        protected override Task RunAsync(System.Threading.CancellationToken cancellationToken)
        {
            return Task.CompletedTask;
        }

        public async Task<Dictionary<string, Book>> ReturnAllBooks() {
            EnsureProxies();
            return await _bookstore.ListAvailableItems();
        }

        public async Task<List<BankClient>> ReturnAllClients()
        {
            EnsureProxies();
            return await _bank.ListClients();
        }

    }
}
