using Common.Interfaces.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Common.Interfaces
{
    public interface IBookstore : ITransaction
    {

        Task<Dictionary<string, Book>> ListAvailableItems();

        Task<bool> EnlistPurchase(string bookId, uint count);

        Task<double> GetItemPrice(string bookId);

        Task AddBook(Book book); // Pomocna metoda za dodavanje knjiga
    }
}
