using Common.Interfaces.Models;
using Microsoft.ServiceFabric.Services.Remoting;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Common.Interfaces
{
    public interface ITransactionCoordinator : IService
    {

        Task<string> StartPurchase(BookPurchase purchase);
        Task<Dictionary<string, Book>> ReturnAllBooks();

        Task<List<BankClient>> ReturnAllClients();


    }
}
