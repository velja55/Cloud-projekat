using System;
using System.Collections.Generic;
using System.Fabric;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Common.Interfaces;
using Common.Interfaces.Models;
using Microsoft.ServiceFabric.Data.Collections;
using Microsoft.ServiceFabric.Services.Communication.Runtime;
using Microsoft.ServiceFabric.Services.Remoting.Runtime;
using Microsoft.ServiceFabric.Services.Runtime;

namespace Bookstore
{
    /// <summary>
    /// An instance of this class is created for each service replica by the Service Fabric runtime.
    /// </summary>
    internal sealed class Bookstore : StatefulService, IBookstore
    {
        private const string BooksDictionaryName = "books";

        private const string EnlistedPurchaseDictionaryName = "enlistedPurchase";

        public Bookstore(StatefulServiceContext context)
            : base(context)
        { }


        public async Task AddBook(Book book)
        {
            var books = await this.StateManager.GetOrAddAsync<IReliableDictionary<string, Book>>(BooksDictionaryName);
            using (var tx = this.StateManager.CreateTransaction())
            {
                await books.AddOrUpdateAsync(tx, book.Id, book, (id, value) => book);
                await tx.CommitAsync();
            }
        }

        public async Task<bool> EnlistPurchase(string bookId, uint count)
        {
            var books = await this.StateManager.GetOrAddAsync<IReliableDictionary<string, Book>>(BooksDictionaryName);
            var enlistedPurchase = await this.StateManager.GetOrAddAsync<IReliableDictionary<string, BookPurchase>>(EnlistedPurchaseDictionaryName);

            using (var tx = this.StateManager.CreateTransaction())
            {
                var book = await books.TryGetValueAsync(tx, bookId);

                if (!book.HasValue || book.Value.Quantity < count)
                {
                    return false;
                }

                var updatedBook = book.Value;                 
                updatedBook.Quantity -= (int)count;
                await books.SetAsync(tx, bookId, updatedBook);
                var purchase = new BookPurchase { BookId = bookId, Quantity = (int)count };
                await enlistedPurchase.SetAsync(tx, "current_purchase", purchase);

                await tx.CommitAsync();
            }
            return true;
        }

        public async Task<double> GetItemPrice(string bookId)
        {
            var books = await this.StateManager.GetOrAddAsync<IReliableDictionary<string, Book>>(BooksDictionaryName);
            using (var tx = this.StateManager.CreateTransaction())
            {
                var book = await books.TryGetValueAsync(tx, bookId);
                return book.HasValue ? book.Value.Price : -1;
            }
        }

        public async Task<Dictionary<string, Book>> ListAvailableItems()
        {
            var books = await this.StateManager.GetOrAddAsync<IReliableDictionary<string, Book>>(BooksDictionaryName);
            var result = new Dictionary<string, Book>();

            using (var tx = this.StateManager.CreateTransaction())
            {
                var enumerator = (await books.CreateEnumerableAsync(tx)).GetAsyncEnumerator();
                while (await enumerator.MoveNextAsync(CancellationToken.None))
                {
                    result.Add(enumerator.Current.Value.Name, enumerator.Current.Value);
                }
            }
            return result;
        }


        public Task<bool> Prepare()
        {
            return Task.FromResult(true);
        }

        public async Task Commit()
        {
            var enlistedPurchase = await this.StateManager.GetOrAddAsync<IReliableDictionary<string, BookPurchase>>(EnlistedPurchaseDictionaryName);
            using (var tx = this.StateManager.CreateTransaction())
            {
                await enlistedPurchase.TryRemoveAsync(tx, "current_purchase");
                await tx.CommitAsync();
            }
        }

        public async Task Rollback()
        {
            var books = await this.StateManager.GetOrAddAsync<IReliableDictionary<string, Book>>(BooksDictionaryName);
            var enlistedPurchase = await this.StateManager.GetOrAddAsync<IReliableDictionary<string, BookPurchase>>(EnlistedPurchaseDictionaryName);

            using (var tx = this.StateManager.CreateTransaction())
            {
                var purchaseValue = await enlistedPurchase.TryGetValueAsync(tx, "current_purchase");
                if (purchaseValue.HasValue)
                {
                    var purchase = purchaseValue.Value;
                    var bookValue = await books.TryGetValueAsync(tx, purchase.BookId);

                    if (bookValue.HasValue)
                    {
                        var book = bookValue.Value;
                        book.Quantity += (int)purchase.Quantity;
                        await books.SetAsync(tx, book.Id, book);
                    }
                    await enlistedPurchase.TryRemoveAsync(tx, "current_purchase");
                }
                await tx.CommitAsync();
            }
        }

        protected override IEnumerable<ServiceReplicaListener> CreateServiceReplicaListeners()
        {
            return this.CreateServiceRemotingReplicaListeners();
        }

        protected override async Task RunAsync(CancellationToken cancellationToken)
        {
            var books = await this.StateManager.GetOrAddAsync<IReliableDictionary<string, Book>>(BooksDictionaryName);

            // Dodajemo knjigu samo ako vec ne postoji
            using (var tx = this.StateManager.CreateTransaction())
            {
                var bookExists = await books.ContainsKeyAsync(tx, "The Hitchhiker's Guide to the Galaxy");
                if (!bookExists)
                {
                    var book1 = new Book("The Hitchhiker's Guide to the Galaxy", "The Hitchhiker's Guide to the Galaxy", 12.5, 5);
                    await books.AddAsync(tx, book1.Id, book1);
                }
                await tx.CommitAsync();
            }
        }

    }
}
